using System;
using System.Collections.Generic;
using Soroka.Core;
using Soroka.Quest;
using TMPro;
using UnityEngine;

/// <summary>
/// Shows a layout in the room and lets the clinician build it with the controllers. Used by Manual and Preset mode.
/// The layout itself is in ManualBuilder. This script reads the buttons and shows the objects and the preview.
/// </summary>
public class LayoutEditor : MonoBehaviour
{
    private const float ThumbstickPushed = 0.7f;
    private const float ThumbstickBack = 0.2f;

    // The help stands to the left of where the clinician looks, so it does not cover the preview.
    private const float HelpDistance = 1.2f;
    private const float HelpDegreesRight = -22f;
    private const float HelpAboveEyes = -0.05f;
    private const float HelpMayLag = 0.3f;
    private const float NameAboveObject = 0.06f;

    private const string Help =
        "<b>Building, with the right controller</b>\n" +
        "<b>Stick left/right:</b> choose an object\n" +
        "<b>A:</b> place it\n" +
        "<b>B:</b> finish building\n\n" +
        "Touch a placed object, then:\n" +
        "<b>Side button (hold):</b> move it\n" +
        "<b>Trigger:</b> delete it";

    [SerializeField] private RoundFlow flow;
    [SerializeField] private ObjectSpawner spawner;
    [SerializeField] private QuestPlayer player;
    [SerializeField] private Transform roomAnchor;
    [SerializeField] private Material seeThrough;
    [SerializeField] private TextMeshPro helpText;
    [SerializeField] private TextMeshPro nameText;
    [Tooltip("The small menu at the left hand. While it is open, the trigger presses its buttons and deletes nothing.")]
    [SerializeField] private GameObject handMenu;

    private readonly Dictionary<EnvironmentObject, BuildCopy> copies = new Dictionary<EnvironmentObject, BuildCopy>();
    private BuildCopy preview;
    private TextInView help;
    private Action whenFinished;
    private int kind;
    private bool thumbstickIsBack;
    private bool buttonsWereReleased;

    // The object that is being moved, its place before that, and where it is relative to the controller.
    private EnvironmentObject moving;
    private Vector3 movingOffset;
    private Quaternion movingTurn;

    private static PlaceableKind KindAt(int index) => ManualRules.Kinds[index];

    /// <summary>The open layout. Null when none is open.</summary>
    public ManualBuilder Builder { get; private set; }

    public bool IsBuilding { get; private set; }

    /// <summary>True when objects were placed, moved or deleted since the layout was opened or saved.</summary>
    public bool HasChanges { get; private set; }

    private void Awake()
    {
        help = new TextInView(helpText.transform, player, HelpDistance, HelpDegreesRight, HelpAboveEyes, HelpMayLag);
        helpText.text = Help;
        ShowTexts(false);
    }

    /// <param name="start">A saved layout. Null: an empty room.</param>
    public void Open(RoomShape room, EnvironmentData start)
    {
        Close();
        Builder = new ManualBuilder(room, spawner.FootprintOf, spawner.ObstacleLine, start);
        foreach (EnvironmentObject o in Builder.Objects) AddCopy(o);
        kind = 0;
    }

    /// <summary>Removes the layout from the room. Does nothing when none is open.</summary>
    public void Close()
    {
        StopBuilding();
        whenFinished = null;
        Builder = null;
        HasChanges = false;
        foreach (BuildCopy copy in copies.Values) copy.Destroy();
        copies.Clear();
    }

    public void MarkSaved() => HasChanges = false;

    /// <summary>The room was read again: checks which objects fit now.</summary>
    public void UpdateRoom(RoomShape room)
    {
        Builder.UpdateRoom(room);
        foreach (KeyValuePair<EnvironmentObject, BuildCopy> placed in copies) placed.Value.ShowNotAllowed(!Builder.FitsInRoom(placed.Key));
    }

    public void ShowAll(bool visible)
    {
        foreach (BuildCopy copy in copies.Values) copy.Show(visible);
    }

    /// <summary>Shows these objects and hides all others.</summary>
    public void ShowOnly(ICollection<EnvironmentObject> objects)
    {
        foreach (KeyValuePair<EnvironmentObject, BuildCopy> placed in copies) placed.Value.Show(objects.Contains(placed.Key));
    }

    // After Update, so the controllers already have this frame's positions.
    private void LateUpdate()
    {
        if (IsBuilding) BuildStep();
    }

    // ---------- Building ----------

    /// <summary>Lets the clinician build until B is pressed. Then calls finished.</summary>
    public void StartBuilding(Action finished)
    {
        whenFinished = finished;
        IsBuilding = true;
        moving = null;
        buttonsWereReleased = false;
        thumbstickIsBack = false;
        ShowAll(true);
        MakePreview();
        helpText.gameObject.SetActive(true);
        help.Place();
    }

    private void BuildStep()
    {
        bool hasRight = player.TryGetController(true, out Vector3 right, out Vector3 pointing);
        bool hasLeft = player.TryGetController(false, out Vector3 left, out _);
        help.Follow();

        if (!hasRight)
        {
            if (moving != null) PutDown(false);
            preview.Show(false);
            nameText.gameObject.SetActive(false);
            return;
        }

        // The button that was pressed in the menu must not also place or finish something.
        if (!buttonsWereReleased)
        {
            buttonsWereReleased = !OVRInput.Get(OVRInput.Button.One, OVRInput.Controller.RTouch) &&
                                  !OVRInput.Get(OVRInput.Button.Two, OVRInput.Controller.RTouch) &&
                                  !OVRInput.Get(OVRInput.Button.PrimaryHandTrigger, OVRInput.Controller.RTouch);
        }

        // The objects moved in this frame, and the project does not do this by itself.
        Physics.SyncTransforms();

        if (moving != null)
        {
            MoveStep(right, pointing);
            return;
        }

        if (hasLeft && IsTriggerPressed(OVRInput.Controller.LTouch) && TryFindNear(left, out EnvironmentObject atLeft)) Delete(atLeft);

        // At a placed object the right controller moves or deletes it. Everywhere else it places a new one.
        if (TryFindNear(right, out EnvironmentObject touched)) TouchStep(touched, right, pointing);
        else
        {
            ChooseKind();
            bool allowed = PlacePreview(right, pointing);
            if (allowed && buttonsWereReleased && OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch)) Place();
        }

        if (moving == null && buttonsWereReleased && OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch)) FinishBuilding();
    }

    private void TouchStep(EnvironmentObject touched, Vector3 controller, Vector3 pointing)
    {
        preview.Show(false);
        ShowName("Side button: move\nTrigger: delete", copies[touched]);
        if (IsTriggerPressed(OVRInput.Controller.RTouch)) Delete(touched);
        else if (buttonsWereReleased && OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger, OVRInput.Controller.RTouch)) PickUp(touched, controller, pointing);
    }

    private bool IsTriggerPressed(OVRInput.Controller controller)
        => !handMenu.activeInHierarchy && OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, controller);

    private void ChooseKind()
    {
        float push = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch).x;
        if (Mathf.Abs(push) < ThumbstickBack) thumbstickIsBack = true;
        else if (Mathf.Abs(push) > ThumbstickPushed && thumbstickIsBack)
        {
            thumbstickIsBack = false;
            int count = ManualRules.Kinds.Count;
            kind = (kind + (push > 0f ? 1 : count - 1)) % count;
            MakePreview();
        }
    }

    /// <summary>Puts the preview in front of the right controller. Returns true when the object may be placed there.</summary>
    private bool PlacePreview(Vector3 controller, Vector3 pointing)
    {
        PlaceableKind k = KindAt(kind);
        Vector3 place = controller + pointing * (ManualRules.PreviewGap + spawner.FootprintOf(k.Type, k.Size));
        preview.SetPlace(ToRoom(place, preview), TurnToRoom(pointing));
        preview.Show(true);
        ShowName(k.Name, preview);

        bool allowed = IsAllowed(preview, k.Type, k.Size, null);
        preview.ShowNotAllowed(!allowed);
        return allowed;
    }

    private void Place()
    {
        PlaceableKind k = KindAt(kind);
        AddCopy(Builder.Place(k, preview.Position, preview.Rotation));
        HasChanges = true;
    }

    private void AddCopy(EnvironmentObject placed)
    {
        var copy = new BuildCopy(spawner, placed.type, placed.size, roomAnchor, seeThrough, false);
        copy.SetPlace(placed.position, placed.rotation);
        copy.ShowNotAllowed(!Builder.FitsInRoom(placed));
        copies.Add(placed, copy);
    }

    private void Delete(EnvironmentObject o)
    {
        copies[o].Destroy();
        copies.Remove(o);
        Builder.Delete(o);
        HasChanges = true;
    }

    private void PickUp(EnvironmentObject o, Vector3 controller, Vector3 pointing)
    {
        moving = o;
        preview.Show(false);
        Quaternion toController = Quaternion.Inverse(TurnToRoom(pointing));
        movingOffset = toController * (o.position - roomAnchor.InverseTransformPoint(controller));
        movingTurn = toController * o.rotation;
    }

    private void MoveStep(Vector3 controller, Vector3 pointing)
    {
        BuildCopy copy = copies[moving];
        Quaternion turn = TurnToRoom(pointing);
        Vector3 place = roomAnchor.InverseTransformPoint(controller) + turn * movingOffset;
        copy.SetPlace(AtAllowedHeight(place, copy), turn * movingTurn);
        ShowName("Moving", copy);

        bool allowed = IsAllowed(copy, moving.type, moving.size, moving);
        copy.ShowNotAllowed(!allowed);
        if (!OVRInput.Get(OVRInput.Button.PrimaryHandTrigger, OVRInput.Controller.RTouch)) PutDown(allowed);
    }

    /// <param name="keep">False puts the object back where it was before it was picked up.</param>
    private void PutDown(bool keep)
    {
        BuildCopy copy = copies[moving];
        if (keep)
        {
            moving.position = copy.Position;
            moving.rotation = copy.Rotation;
            HasChanges = true;
        }
        else
        {
            copy.SetPlace(moving.position, moving.rotation);
        }
        // An object of a loaded layout that did not fit is still red when it goes back.
        copy.ShowNotAllowed(!Builder.FitsInRoom(moving));
        moving = null;
    }

    /// <param name="itself">Skipped: the placed object that is being moved.</param>
    private bool IsAllowed(BuildCopy copy, RehabObjectType type, ObjectSize size, EnvironmentObject itself)
    {
        if (!Builder.FitsInRoom(type, size, copy.Position, copy.Rotation)) return false;
        foreach (KeyValuePair<EnvironmentObject, BuildCopy> other in copies)
        {
            if (other.Key != itself && copy.Overlaps(other.Value, Builder)) return false;
        }
        return true;
    }

    private bool TryFindNear(Vector3 controller, out EnvironmentObject nearest)
    {
        nearest = null;
        float smallest = ManualRules.ControllerReach;
        foreach (KeyValuePair<EnvironmentObject, BuildCopy> placed in copies)
        {
            float distance = placed.Value.DistanceTo(controller);
            if (distance > smallest) continue;
            smallest = distance;
            nearest = placed.Key;
        }
        return nearest != null;
    }

    private void FinishBuilding()
    {
        if (!Builder.HasCoin)
        {
            flow.ShowNotice("Place at least 1 coin first.");
            return;
        }

        StopBuilding();
        Action finished = whenFinished;
        whenFinished = null;
        finished();
    }

    private void StopBuilding()
    {
        IsBuilding = false;
        moving = null;
        RemovePreview();
        ShowTexts(false);
    }

    // ---------- Showing things ----------

    /// <summary>From a world position to a place in the room, at a height where this object can be.</summary>
    private Vector3 ToRoom(Vector3 world, BuildCopy copy) => AtAllowedHeight(roomAnchor.InverseTransformPoint(world), copy);

    // Chairs stand on the floor. Everything else stays where it is held, but never goes through the floor.
    private static Vector3 AtAllowedHeight(Vector3 place, BuildCopy copy)
    {
        place.y = copy.Type == RehabObjectType.Chair ? 0f : Mathf.Max(place.y, copy.Below);
        return place;
    }

    private Quaternion TurnToRoom(Vector3 pointing)
        => Quaternion.LookRotation(roomAnchor.InverseTransformDirection(pointing), Vector3.up);

    private void MakePreview()
    {
        RemovePreview();
        PlaceableKind k = KindAt(kind);
        preview = new BuildCopy(spawner, k.Type, k.Size, roomAnchor, seeThrough, true);
        preview.Show(false); // Until it has a place.
    }

    private void RemovePreview()
    {
        preview?.Destroy();
        preview = null;
    }

    private void ShowName(string label, BuildCopy copy)
    {
        nameText.text = label;
        ShowFacingHead(nameText, roomAnchor.TransformPoint(copy.Position) + Vector3.up * (copy.Above + NameAboveObject));
    }

    private void ShowFacingHead(TextMeshPro label, Vector3 place)
    {
        label.gameObject.SetActive(true);
        label.transform.position = place;
        if (!player.TryGetHead(out Vector3 head, out _)) return;
        Vector3 away = place - head;
        if (away.sqrMagnitude > 0.0001f) label.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
    }

    private void ShowTexts(bool visible)
    {
        helpText.gameObject.SetActive(visible);
        nameText.gameObject.SetActive(visible);
    }
}

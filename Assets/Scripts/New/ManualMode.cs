using System.Collections.Generic;
using Soroka.Core;
using Soroka.Quest;
using TMPro;
using UnityEngine;

/// <summary>
/// Manual mode on the new core: the clinician builds the layout with the controllers, then RoundFlow runs the round.
/// The layout itself is in ManualBuilder. This script reads the buttons and shows the preview.
/// It is in this folder, not in Core, because it uses the old menu scripts.
/// </summary>
public class ManualMode : MonoBehaviour, IRoundMode
{
    private enum Stage { Closed, Building, HandedOver }

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int OldColor = Shader.PropertyToID("_Color");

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

    [Header("New core")]
    [SerializeField] private RoundFlow flow;
    [SerializeField] private ObjectSpawner spawner;
    [SerializeField] private QuestPlayer player;
    [SerializeField] private QuestRoom room;
    [SerializeField] private Transform roomAnchor;
    [SerializeField] private Material seeThrough;
    [SerializeField] private TextMeshPro helpText;
    [SerializeField] private TextMeshPro nameText;

    [Header("Current menus")]
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject manualMenu;
    [Tooltip("The small menu at the left hand. While it is open, the trigger presses its buttons and deletes nothing.")]
    [SerializeField] private GameObject handMenu;

    [Header("Coin order in the menu")]
    [Tooltip("The two buttons next to each other, and their texts.")]
    [SerializeField] private Renderer anyOrderButton;
    [SerializeField] private Renderer inOrderButton;
    [SerializeField] private TextMeshPro anyOrderText;
    [SerializeField] private TextMeshPro inOrderText;
    [SerializeField] private GameObject orderList;
    [SerializeField] private TextMeshPro[] orderRows;

    private readonly Dictionary<EnvironmentObject, BuildCopy> copies = new Dictionary<EnvironmentObject, BuildCopy>();
    private Stage stage = Stage.Closed;
    private ManualBuilder builder;
    private string roomId;
    private BuildCopy preview;
    private TextInView help;
    private int kind;
    private bool thumbstickIsBack;
    private bool buttonsWereReleased;
    private bool wasTooClose;

    // Kept until the app closes, so the clinician sets it once for several rounds.
    private bool orderMatters;
    private CoinOrder chosenOrder = CoinOrder.BiggerFirst;

    // The object that is being moved, its place before that, and where it is relative to the controller.
    private EnvironmentObject moving;
    private Vector3 movingOffset;
    private Quaternion movingTurn;

    private CoinOrder Order => orderMatters ? chosenOrder : CoinOrder.Any;
    private static PlaceableKind KindAt(int index) => ManualRules.Kinds[index];

    public string PatientNote { get; private set; } = "";
    public string ClinicianNote => "To change the layout: press A before the countdown starts.";
    public bool HasSafeArea { get; private set; }

    private void Awake()
    {
        help = new TextInView(helpText.transform, player, HelpDistance, HelpDegreesRight, HelpAboveEyes, HelpMayLag);
        helpText.text = Help;
        ShowTexts(false);
        ShowOrder();
    }

    /// <summary>The Play button of the Manual menu.</summary>
    public void PressPlay()
    {
        if (stage != Stage.Closed || flow.IsBusy) return;
        if (!room.TryRead(out RoomShape shape))
        {
            flow.ShowNotice("No room scan was found.\nScan the room in the headset settings, then open the app again.");
            return;
        }

        HasSafeArea = shape.HasSafeArea;
        roomId = room.RoomId;
        builder = new ManualBuilder(shape, spawner.FootprintOf, spawner.ObstacleLine);
        mainMenu.SetActive(false);
        manualMenu.SetActive(false);
        kind = 0;
        StartBuilding();
        if (!HasSafeArea) flow.ShowNotice("No safety boundary was found.\nOnly the room scan limits where objects can be.");
    }

    /// <summary>The two coin order buttons of the Manual menu. "In order" opens the list.</summary>
    public void PressAnyOrder() => SetOrderMatters(false);
    public void PressInOrder() => SetOrderMatters(true);

    /// <summary>The "up" buttons in the coin order list.</summary>
    public void MoveSecondUp() => MoveUp(1);
    public void MoveThirdUp() => MoveUp(2);

    /// <summary>Called by MenuController whenever someone goes back to a menu. The layout is deleted.</summary>
    public void Stop()
    {
        if (stage == Stage.Closed) return;
        stage = Stage.Closed;
        moving = null;
        builder = null;
        foreach (BuildCopy copy in copies.Values) copy.Destroy();
        copies.Clear();
        RemovePreview();
        ShowTexts(false);
    }

    // After Update, so the controllers already have this frame's positions.
    private void LateUpdate()
    {
        if (stage == Stage.Building) BuildStep();
        else if (stage == Stage.HandedOver && flow.IsWaitingForPatient && !flow.IsCountingDown &&
                 OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch))
        {
            flow.CancelHandOver();
        }
    }

    // ---------- Building ----------

    private void StartBuilding()
    {
        stage = Stage.Building;
        moving = null;
        buttonsWereReleased = false;
        thumbstickIsBack = false;
        foreach (BuildCopy copy in copies.Values) copy.Show(true);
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
        EnvironmentObject placed = builder.Place(k, preview.Position, preview.Rotation);
        var copy = new BuildCopy(spawner, k.Type, k.Size, roomAnchor, seeThrough, false);
        copy.SetPlace(placed.position, placed.rotation);
        copies.Add(placed, copy);
    }

    private void Delete(EnvironmentObject o)
    {
        copies[o].Destroy();
        copies.Remove(o);
        builder.Delete(o);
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
        }
        else
        {
            copy.SetPlace(moving.position, moving.rotation);
        }
        copy.ShowNotAllowed(false);
        moving = null;
    }

    /// <param name="itself">Skipped: the placed object that is being moved.</param>
    private bool IsAllowed(BuildCopy copy, RehabObjectType type, ObjectSize size, EnvironmentObject itself)
    {
        if (!builder.FitsInRoom(type, size, copy.Position, copy.Rotation)) return false;
        foreach (KeyValuePair<EnvironmentObject, BuildCopy> other in copies)
        {
            if (other.Key != itself && copy.Overlaps(other.Value, builder)) return false;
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
        if (!builder.HasCoin)
        {
            flow.ShowNotice("Place at least 1 coin first.");
            return;
        }

        stage = Stage.HandedOver;
        wasTooClose = false;
        RemovePreview();
        ShowTexts(false);
        foreach (BuildCopy copy in copies.Values) copy.Show(false);

        string order = Order.Describe(builder.Finish(Order, roomId));
        PatientNote = order.Contains(",") ? $"Collect the coins in this order: {order}." : "";
        flow.HandOver(this);
    }

    // ---------- The round ----------

    public bool IsPatientTooClose(StartPlace start)
    {
        List<EnvironmentObject> close = builder.TooCloseTo(start.Head, wasTooClose ? ManualRules.StepAwayExtra : 0f);
        foreach (KeyValuePair<EnvironmentObject, BuildCopy> placed in copies) placed.Value.Show(close.Contains(placed.Key));
        wasTooClose = close.Count > 0;
        return wasTooClose;
    }

    public bool TryPrepare(RoomShape shape, StartPlace start, out SessionConfig config, out EnvironmentData environment,
        out string note, out string problem)
    {
        config = new SessionConfig { mode = SessionMode.Manual, coinOrder = Order };
        environment = builder.Finish(Order, roomId);
        note = "";
        problem = "";
        if (room.RoomId == roomId) return true;

        problem = "This is not the room where the layout was built.\nGo back to that room, or build a new layout.";
        return false;
    }

    public void ReturnFromHandOver() => StartBuilding();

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

    private void SetOrderMatters(bool matters)
    {
        orderMatters = matters;
        ShowOrder();
    }

    private void MoveUp(int row)
    {
        chosenOrder = chosenOrder.MoveUp(row);
        ShowOrder();
    }

    private void ShowOrder()
    {
        ShowChosen(anyOrderButton, anyOrderText, !orderMatters);
        ShowChosen(inOrderButton, inOrderText, orderMatters);
        orderList.SetActive(orderMatters);
        for (int i = 0; i < orderRows.Length; i++)
        {
            string size = EventDescriptions.SizeText(chosenOrder.Sizes[i]);
            orderRows[i].text = $"{i + 1}. {char.ToUpperInvariant(size[0])}{size.Substring(1)}";
        }
    }

    // The chosen button is yellow, as in the Auto menu.
    private static void ShowChosen(Renderer button, TextMeshPro label, bool chosen)
    {
        MaterialPropertyBlock yellow = null;
        if (chosen)
        {
            yellow = new MaterialPropertyBlock();
            yellow.SetColor(BaseColor, Color.yellow);
            yellow.SetColor(OldColor, Color.yellow);
        }
        button.SetPropertyBlock(yellow);
        label.color = chosen ? Color.black : Color.white;
    }
}

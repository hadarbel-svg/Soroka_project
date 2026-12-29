using System;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using Soroka.Quest;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A panel with texts and buttons. All menus use the same one, so two menus can never be open together.
/// The score during a round has its own, smaller one. A panel opens in front of the person, with its
/// front to them, and stays still until they walk or turn away. Buttons work by pointing and by touching,
/// with hands and with controllers. It is made when the app starts, so there is nothing to see in the scene.
/// </summary>
public class MenuPanel : MonoBehaviour
{
    // In metres. The person can never walk all the way into a panel, because it moves before that.
    private const float MayLag = 0.8f;
    // As a part of the distance, about a quarter turn: gliding from behind would go through the person.
    private const float JumpBeyond = 1.4f;

    // One press must not also press the button that appears at the same place on the next screen.
    private const float PressPause = 0.4f;

    [SerializeField] private QuestPlayer player;
    [Tooltip("In front of the person, in metres.")]
    [SerializeField] private float distance = 1f;
    [Tooltip("In metres. Negative: below the eyes.")]
    [SerializeField] private float aboveEyes = -0.1f;
    [Tooltip("The size of everything on the panel. With 0.0008, 1000 units are 80 cm.")]
    [SerializeField] private float metresPerUnit = 0.0008f;

    private RectTransform canvas;
    private RectTransform content;
    private BoundsClipper touchArea;
    private TextInView place;
    private string screenName;
    private bool isPlaced;
    private bool wasWorn;
    private float pressAllowedAt;

    public bool IsOpen { get; private set; }

    public bool IsShowing(string name) => IsOpen && screenName == name;

    private void Awake()
    {
        var panel = new GameObject("Menu", typeof(RectTransform));
        // Off while it is put together, because the Meta parts check their connections when they are switched on.
        panel.SetActive(false);
        canvas = (RectTransform)panel.transform;
        canvas.SetParent(transform, false);
        canvas.localScale = Vector3.one * metresPerUnit;

        var unityCanvas = panel.AddComponent<Canvas>();
        unityCanvas.renderMode = RenderMode.WorldSpace;
        panel.AddComponent<GraphicRaycaster>();
        var background = panel.AddComponent<Image>();
        background.sprite = MenuLook.Rounded();
        background.type = Image.Type.Sliced;
        background.color = MenuLook.Background;

        MakePressable(panel, unityCanvas);
        place = new TextInView(canvas, player, distance, 0f, aboveEyes, MayLag, JumpBeyond * distance);
    }

    /// <summary>Connects the canvas to the rays and fingers of the Meta Interaction SDK.</summary>
    private void MakePressable(GameObject panel, Canvas unityCanvas)
    {
        var pointable = panel.AddComponent<PointableCanvas>();
        pointable.InjectAllPointableCanvas(unityCanvas);

        var surface = new GameObject("Touch surface");
        surface.transform.SetParent(panel.transform, false);
        var plane = surface.AddComponent<PlaneSurface>();
        plane.InjectAllPlaneSurface(PlaneSurface.NormalFacing.Backward, false);
        touchArea = surface.AddComponent<BoundsClipper>();
        var area = surface.AddComponent<ClippedPlaneSurface>();
        area.InjectAllClippedPlaneSurface(plane, new IBoundsClipper[] { touchArea });

        var ray = surface.AddComponent<RayInteractable>();
        ray.InjectAllRayInteractable(area);
        ray.InjectOptionalPointableElement(pointable);

        var poke = surface.AddComponent<PokeInteractable>();
        poke.InjectAllPokeInteractable(area);
        poke.InjectOptionalPointableElement(pointable);
    }

    /// <summary>Shows a screen, in place of the one that was open.</summary>
    /// <param name="newScreen">The same name again means the same screen with other values, so its buttons work at once.
    /// Null is always a new screen.</param>
    /// <param name="pause">How long the buttons of a new screen do nothing, in seconds.</param>
    public void Show(string newScreen, float width, float height, Action<MenuPage> build, float pause = PressPause)
    {
        if (newScreen == null || newScreen != screenName || !IsOpen) pressAllowedAt = Time.time + pause;
        screenName = newScreen;

        // Destroy waits until the end of the frame, and the old buttons must be gone now.
        if (content != null)
        {
            content.gameObject.SetActive(false);
            Destroy(content.gameObject);
        }

        canvas.sizeDelta = new Vector2(width, height);
        touchArea.Size = new Vector3(width, height, 10f);

        content = (RectTransform)new GameObject("Screen", typeof(RectTransform)).transform;
        content.SetParent(canvas, false);
        content.anchorMin = Vector2.zero;
        content.anchorMax = Vector2.one;
        content.offsetMin = content.offsetMax = Vector2.zero;
        build(new MenuPage(content, Press));

        if (IsOpen) return;
        IsOpen = true;
        isPlaced = false;
        TryPlace();
    }

    public void Hide()
    {
        IsOpen = false;
        canvas.gameObject.SetActive(false);
    }

    private void Press(Action action)
    {
        if (IsOpen && Time.time >= pressAllowedAt) action();
    }

    /// <summary>The menu stays hidden until the headset knows where the head is. So it never opens at a wrong place.</summary>
    private void TryPlace()
    {
        isPlaced = place.Place();
        canvas.gameObject.SetActive(isPlaced);
    }

    private void OnApplicationPause(bool isPaused)
    {
        // Taking the headset off pauses the app, so LateUpdate may never see that it was off.
        if (isPaused) wasWorn = false;
    }

    // After Update, so the head already has this frame's position.
    private void LateUpdate()
    {
        bool isWorn = player.IsHeadsetWorn;
        // Someone put the headset on, perhaps another person or facing another way.
        if (isWorn && !wasWorn) isPlaced = false;
        wasWorn = isWorn;

        if (!IsOpen) return;
        if (isPlaced) place.Follow();
        else TryPlace();
    }
}

using Soroka.Core;
using Soroka.Quest;
using TMPro;
using UnityEngine;

/// <summary>
/// The Manual menu: the coin order, and the Play button that opens an empty layout to build.
/// LayoutMenus does the rest. It is in this folder, not in Core, because it uses the old menu scripts.
/// </summary>
public class ManualMode : MonoBehaviour
{
    [Header("New core")]
    [SerializeField] private RoundFlow flow;
    [SerializeField] private QuestRoom room;
    [SerializeField] private LayoutMenus layouts;

    [Header("Current menus")]
    [SerializeField] private MenuController menu;
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject manualMenu;

    [Header("Coin order in the menu")]
    [Tooltip("The two buttons next to each other, and their texts.")]
    [SerializeField] private Renderer anyOrderButton;
    [SerializeField] private Renderer inOrderButton;
    [SerializeField] private TextMeshPro anyOrderText;
    [SerializeField] private TextMeshPro inOrderText;
    [SerializeField] private GameObject orderList;
    [SerializeField] private TextMeshPro[] orderRows;

    // Kept until the app closes, so the clinician sets it once for several rounds.
    private bool orderMatters;
    private CoinOrder chosenOrder = CoinOrder.BiggerFirst;

    private void Awake() => ShowOrder();

    /// <summary>The Play button of the Manual menu.</summary>
    public void PressPlay()
    {
        if (layouts.IsOpen || flow.IsBusy) return;
        if (!room.TryRead(out RoomShape shape))
        {
            flow.ShowNotice(QuestRoom.NoScanMessage);
            return;
        }

        mainMenu.SetActive(false);
        manualMenu.SetActive(false);
        layouts.OpenNew(shape, orderMatters ? chosenOrder : CoinOrder.Any, notice => menu.ResetAndGoToMainMenu());
        if (!shape.HasSafeArea) flow.ShowNotice("No safety boundary was found.\nOnly the room scan limits where objects can be.");
    }

    /// <summary>The two coin order buttons of the Manual menu. "In order" opens the list.</summary>
    public void PressAnyOrder() => SetOrderMatters(false);
    public void PressInOrder() => SetOrderMatters(true);

    /// <summary>The "up" buttons in the coin order list.</summary>
    public void MoveSecondUp() => MoveUp(1);
    public void MoveThirdUp() => MoveUp(2);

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
        PanelButton.ShowChosen(anyOrderButton, anyOrderText, !orderMatters);
        PanelButton.ShowChosen(inOrderButton, inOrderText, orderMatters);
        orderList.SetActive(orderMatters);
        for (int i = 0; i < orderRows.Length; i++)
        {
            string size = EventDescriptions.SizeText(chosenOrder.Sizes[i]);
            orderRows[i].text = $"{i + 1}. {char.ToUpperInvariant(size[0])}{size.Substring(1)}";
        }
    }
}

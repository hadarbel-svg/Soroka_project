using Soroka.Core;
using Soroka.Quest;
using UnityEngine;

/// <summary>Manual mode ("Build it yourself"): opens an empty layout to build. LayoutMenus does the rest.</summary>
public class ManualMode : MonoBehaviour
{
    [SerializeField] private RoundFlow flow;
    [SerializeField] private QuestRoom room;
    [SerializeField] private LayoutMenus layouts;
    [SerializeField] private GameMenus menus;

    /// <summary>The "Start building" button.</summary>
    public void PressPlay()
    {
        if (layouts.IsOpen || flow.IsBusy) return;
        if (!room.TryRead(out RoomShape shape))
        {
            menus.GoToManual(QuestRoom.NoScanMessage);
            return;
        }

        menus.Hide();
        layouts.OpenNew(shape, menus.Choices.CoinOrder, notice => menus.GoToMain(notice));
        if (!shape.HasSafeArea) flow.ShowNotice("No safety boundary was found", "Only the room scan limits where objects can be.");
    }
}

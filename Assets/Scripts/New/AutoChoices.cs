using Soroka.Core;
using UnityEngine;

/// <summary>
/// The side and difficulty chosen in the Auto menu. The buttons call the methods below,
/// and the yellow buttons always show what the game will really use.
/// </summary>
public class AutoChoices : MonoBehaviour
{
    private static readonly Color Chosen = new Color(1f, 0.92f, 0.016f);
    private static readonly Color NotChosen = Color.blue;

    [Header("Side buttons")]
    [SerializeField] private Renderer bothButton;
    [SerializeField] private Renderer leftButton;
    [SerializeField] private Renderer rightButton;

    [Header("Difficulty buttons")]
    [SerializeField] private Renderer easyButton;
    [SerializeField] private Renderer mediumButton;
    [SerializeField] private Renderer hardButton;

    [Header("Bottom buttons, their colors never change")]
    [SerializeField] private Renderer startButton;
    [SerializeField] private Renderer menuButton;

    public PlaySide Side { get; private set; } = PlaySide.Both;
    public Difficulty Difficulty { get; private set; } = Difficulty.Medium;

    public void ChooseBoth() => Choose(PlaySide.Both);
    public void ChooseLeft() => Choose(PlaySide.Left);
    public void ChooseRight() => Choose(PlaySide.Right);

    public void ChooseEasy() => Choose(Difficulty.Easy);
    public void ChooseMedium() => Choose(Difficulty.Medium);
    public void ChooseHard() => Choose(Difficulty.Hard);

    private void Start()
    {
        Paint(startButton, true);
        Paint(menuButton, false);
        ShowChoices();
    }

    private void Choose(PlaySide side)
    {
        Side = side;
        ShowChoices();
    }

    private void Choose(Difficulty difficulty)
    {
        Difficulty = difficulty;
        ShowChoices();
    }

    private void ShowChoices()
    {
        Paint(bothButton, Side == PlaySide.Both);
        Paint(leftButton, Side == PlaySide.Left);
        Paint(rightButton, Side == PlaySide.Right);
        Paint(easyButton, Difficulty == Difficulty.Easy);
        Paint(mediumButton, Difficulty == Difficulty.Medium);
        Paint(hardButton, Difficulty == Difficulty.Hard);
    }

    private static void Paint(Renderer button, bool chosen) => button.material.color = chosen ? Chosen : NotChosen;
}

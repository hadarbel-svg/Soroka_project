using System;
using TMPro;
using UnityEngine;

/// <summary>
/// One button of a ChoicePanel. Its text and what it does change with every screen.
/// The Meta button component calls Press, for a hand and for a controller.
/// </summary>
public class PanelButton : MonoBehaviour
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int OldColor = Shader.PropertyToID("_Color");

    [SerializeField] private Renderer visible;
    [SerializeField] private TextMeshPro label;

    private Action onPress;

    /// <param name="choice">Null hides the button.</param>
    public void Set(Choice choice, Action<Action> press)
    {
        gameObject.SetActive(choice != null);
        if (choice == null) return;
        label.text = choice.Label;
        ShowChosen(visible, label, choice.IsChosen);
        onPress = () => press(choice.OnPress);
    }

    public void Press() => onPress?.Invoke();

    /// <summary>The chosen one of several buttons is yellow, as in the Auto menu.</summary>
    public static void ShowChosen(Renderer button, TextMeshPro text, bool chosen)
    {
        MaterialPropertyBlock yellow = null;
        if (chosen)
        {
            yellow = new MaterialPropertyBlock();
            yellow.SetColor(BaseColor, Color.yellow);
            yellow.SetColor(OldColor, Color.yellow);
        }
        button.SetPropertyBlock(yellow);
        text.color = chosen ? Color.black : Color.white;
    }
}

/// <summary>What one button says and does.</summary>
public sealed class Choice
{
    public readonly string Label;
    public readonly Action OnPress;
    public readonly bool IsChosen;

    public Choice(string label, Action onPress, bool isChosen = false)
    {
        Label = label;
        OnPress = onPress;
        IsChosen = isChosen;
    }
}

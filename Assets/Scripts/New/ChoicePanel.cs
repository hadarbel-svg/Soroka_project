using System;
using System.Collections.Generic;
using Soroka.Quest;
using TMPro;
using UnityEngine;

/// <summary>
/// A simple menu in front of the person: a text, up to five wide buttons, and a row of three small ones.
/// Used for the screens around a layout until the designed menus of migration step 7.
/// </summary>
public class ChoicePanel : MonoBehaviour
{
    public const int MaxRows = 5;

    private const float Distance = 1.1f;
    private const float AboveEyes = -0.1f;

    // Large, so the buttons stay still while someone aims at them, and only follow when the person walks or turns away.
    private const float MayLag = 0.8f;

    // One press must not also press the button that appears at the same place on the next screen.
    private const float PressPause = 0.4f;

    [SerializeField] private QuestPlayer player;
    [SerializeField] private Transform panel;
    [SerializeField] private TextMeshPro title;
    [Tooltip("The wide buttons, from top to bottom.")]
    [SerializeField] private PanelButton[] rows;
    [Tooltip("The small buttons: left, middle, right.")]
    [SerializeField] private PanelButton[] bottom;
    [SerializeField] private Transform bottomRow;

    private TextInView place;
    private float firstRowHeight;
    private float rowSpacing;
    private float pressAllowedAt;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        place = new TextInView(panel, player, Distance, 0f, AboveEyes, MayLag);
        firstRowHeight = rows[0].transform.localPosition.y;
        rowSpacing = firstRowHeight - rows[1].transform.localPosition.y;
        Hide();
    }

    /// <summary>Shows a screen, in place of the one that was open.</summary>
    /// <param name="choices">At most MaxRows. Null entries are skipped.</param>
    public void Show(string text, IEnumerable<Choice> choices, Choice left = null, Choice middle = null, Choice right = null)
    {
        title.text = text;

        int used = 0;
        foreach (Choice choice in choices)
        {
            if (choice != null) rows[used++].Set(choice, Press);
        }
        for (int i = used; i < rows.Length; i++) rows[i].Set(null, null);

        bottom[0].Set(left, Press);
        bottom[1].Set(middle, Press);
        bottom[2].Set(right, Press);
        bottomRow.localPosition = Vector3.up * (firstRowHeight - rowSpacing * used);

        pressAllowedAt = Time.time + PressPause;
        if (IsOpen) return;
        IsOpen = true;
        panel.gameObject.SetActive(true);
        place.Place();
    }

    public void Hide()
    {
        IsOpen = false;
        panel.gameObject.SetActive(false);
    }

    private void Press(Action action)
    {
        if (IsOpen && Time.time >= pressAllowedAt) action();
    }

    // After Update, so the head already has this frame's position.
    private void LateUpdate()
    {
        if (IsOpen) place.Follow();
    }
}

using System;
using Soroka.Core;
using UnityEngine;

/// <summary>
/// The screens about the patient: the first screen of the app, typing the code, and "New patient".
/// The code itself is in GameChoices. It can change until the first round, so that every round keeps the right code.
/// </summary>
public class PatientMenu : MonoBehaviour
{
    [SerializeField] private MenuPanel panel;
    [SerializeField] private Keyboard keyboard;
    [SerializeField] private SessionManager sessionManager;
    [SerializeField] private GameMenus menus;

    /// <summary>False after the first round of a patient. Then only "New patient" gives another code.</summary>
    public bool CanChangeCode => sessionManager.Session == null;

    /// <summary>The first screen, for every patient.</summary>
    public void Open(Action whenDone)
    {
        const float width = 1000f, height = 520f;
        panel.Show("patient", width, height, page =>
        {
            page.Header(width, GameMenus.Above, "Who is playing?", "The code goes into the logs, so you can find this patient's rounds again.");
            page.BigButton(40f, 190f, width - 80f, 134f, "Type code", "A code or a name, for example P014.",
                () => TypeCode(whenDone, () => Open(whenDone)));
            page.BigButton(40f, 340f, width - 80f, 134f, "Continue without code", "The logs are named by date and time.", () =>
            {
                menus.Choices.PatientCode = "";
                whenDone();
            });
        });
    }

    public void TypeCode(Action whenDone, Action back)
        => keyboard.Show(new Keyboard.Request
        {
            Title = "Patient code",
            Explanation = "You can change it until the first round. Leave it empty to play without a code.",
            Text = menus.Choices.PatientCode,
            Shadow = "Code or name",
            MaxLength = GameChoices.MaxCodeLength,
            AllCapitals = true,
            Hint = code => LogPaths.HasLogs(LogPaths.DefaultRoot(), code) ? "Used before: there are already logs with this code on this headset." : "",
            Done = code =>
            {
                menus.Choices.PatientCode = code;
                whenDone();
            },
            Back = back
        });

    /// <summary>Asks first, and then closes the log folder and forgets the code and the settings.</summary>
    public void AskNew(Action whenDone, Action back)
    {
        const float width = 1000f, height = 400f, button = 74f;
        panel.Show("new patient", width, height, page =>
        {
            page.Header(width, GameMenus.Above, "Start with a new patient?", "The next rounds get their own log folder.");
            page.Text(40f, 186f, width - 80f, 80f,
                "The code is cleared and all settings go back to their start values.\nLogs and saved layouts stay.", 23f, MenuLook.Ink);
            page.Button(40f, height - button - 36f, 300f, button, "<  Back", back);
            page.Button(width - 340f, height - button - 36f, 300f, button, "New patient", () =>
            {
                sessionManager.EndSession();
                menus.Choices.Reset();
                Open(whenDone);
            }, ButtonLook.Main);
        });
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using Soroka.Core;
using UnityEngine;

/// <summary>
/// The screens about the patient: "Who is playing?" (the first screen of the app), the list of earlier patients,
/// typing a code, and "New patient". The code itself is in GameChoices. It can change until the first round,
/// so that every round keeps the right code.
/// </summary>
public class PatientMenu : MonoBehaviour
{
    [SerializeField] private MenuPanel panel;
    [SerializeField] private ChoicePanel list;
    [SerializeField] private Keyboard keyboard;
    [SerializeField] private SessionManager sessionManager;
    [SerializeField] private GameMenus menus;

    /// <summary>False after the first round of a patient. Then only "New patient" gives another code.</summary>
    public bool CanChangeCode => sessionManager.Session == null;

    /// <summary>"Who is playing?"</summary>
    /// <param name="back">Null: there is nothing to go back to.</param>
    public void Open(Action whenDone, Action back = null)
    {
        const float width = 1000f, first = 184f, row = 124f, gap = 12f, small = 68f;
        List<EarlierPatient> earlier = EarlierPatients.Load(LogPaths.DefaultRoot());
        int rows = earlier.Count > 0 ? 3 : 2;
        float bottom = first + rows * (row + gap) + 10f;

        panel.Show(null, width, back != null ? bottom + small + 34f : bottom + 18f, page =>
        {
            int next = 0;
            page.Header(width, GameMenus.Above, "Who is playing?", "The code goes into the logs, so you can find this patient's rounds again.");
            if (earlier.Count > 0) Row("Choose an earlier patient", "Everyone with logs on this headset.", () => ShowList(earlier, 0, whenDone, back));
            Row("Type a new code", "A code or a name, for example P014.", () => TypeCode(whenDone, back));
            Row("Continue without code", "The logs are named by date and time.", () => Use("", whenDone));
            if (back != null) page.Button(40f, bottom, 240f, small, "<  Back", back);

            void Row(string title, string explanation, Action onPress)
                => page.BigButton(40f, first + next++ * (row + gap), width - 80f, row, title, explanation, onPress);
        });
    }

    private void ShowList(List<EarlierPatient> patients, int pageNumber, Action whenDone, Action back)
    {
        const int perPage = ChoicePanel.MaxRows;
        int pages = (patients.Count + perPage - 1) / perPage;

        var choices = new List<Choice>();
        for (int i = pageNumber * perPage; i < patients.Count && choices.Count < perPage; i++)
        {
            EarlierPatient patient = patients[i];
            string times = patient.Sessions == 1 ? "1 session" : patient.Sessions + " sessions";
            string last = patient.LastSession.ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);
            choices.Add(new Choice(patient.Code, () => Use(patient.Code, whenDone), ButtonLook.Normal, $"{times}, last on {last}"));
        }

        list.Show("Earlier patients", "The latest one comes first." + (pages > 1 ? $" Page {pageNumber + 1} of {pages}." : ""), "", choices,
            left: new Choice("<  Back", () => Open(whenDone, back)),
            middle: pageNumber > 0 ? new Choice("Previous page", () => ShowList(patients, pageNumber - 1, whenDone, back)) : null,
            right: pageNumber < pages - 1 ? new Choice("Next page", () => ShowList(patients, pageNumber + 1, whenDone, back)) : null);
    }

    private void TypeCode(Action whenDone, Action back)
        => keyboard.Show(new Keyboard.Request
        {
            Title = "Patient code",
            Explanation = "You can change it until the first round. Leave it empty to play without a code.",
            Text = menus.Choices.PatientCode,
            Shadow = "Code or name",
            MaxLength = GameChoices.MaxCodeLength,
            AllCapitals = true,
            Hint = code => LogPaths.HasLogs(LogPaths.DefaultRoot(), code) ? "Used before: there are already logs with this code on this headset." : "",
            Done = code => Use(code, whenDone),
            Back = () => Open(whenDone, back)
        });

    private void Use(string code, Action whenDone)
    {
        menus.Choices.PatientCode = code;
        whenDone();
    }

    /// <summary>Asks first, and then closes the log folder and forgets the code and the settings.</summary>
    public void AskNew(Action whenDone, Action back)
    {
        const float width = 1000f, height = 400f, button = 74f;
        panel.Show("new patient", width, height, page =>
        {
            page.Header(width, GameMenus.Above, "Change to another patient?", "Next, you choose an earlier patient or type a new code.");
            page.Text(40f, 186f, width - 80f, 80f,
                "The code is cleared and all settings go back to their start values.\nLogs and saved layouts stay.", 23f, MenuLook.Ink);
            page.Button(40f, height - button - 36f, 300f, button, "<  Back", back);
            page.Button(width - 340f, height - button - 36f, 300f, button, "Change patient", () =>
            {
                sessionManager.EndSession();
                menus.Choices.Reset();
                Open(whenDone);
            }, ButtonLook.Main);
        });
    }
}

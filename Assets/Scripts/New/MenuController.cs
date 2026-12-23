using UnityEngine;

/// <summary>Switches between the main menu, the Auto menu and the Manual menu.</summary>
public class MenuController : MonoBehaviour
{
    [Header("Main UI Panels")]
    public GameObject mainMenuPanel;
    public GameObject settingsGroup;
    public GameObject manualPanel;

    [Header("Bubble Menu Objects (On Hand)")]
    public GameObject autoBubble;
    public GameObject manualBubble;

    [Header("Visual Effects")]
    public GameObject effectMeshObject;

    /// <summary>Ends and saves a running round, and closes an open layout, before a menu opens.</summary>
    public void ResetAndStayInSettings()
    {
        var flow = FindFirstObjectByType<RoundFlow>();
        if (flow != null) flow.Stop();
        var layouts = FindFirstObjectByType<LayoutMenus>();
        if (layouts != null) layouts.Close();
        var presetMode = FindFirstObjectByType<PresetMode>();
        if (presetMode != null) presetMode.Stop();

        if (effectMeshObject != null) effectMeshObject.SetActive(false);
    }

    public void ResetAndGoToMainMenu()
    {
        ResetAndStayInSettings();
        SetPanelState(true, false, false);

        if (autoBubble != null) autoBubble.SetActive(false);
        if (manualBubble != null) manualBubble.SetActive(false);
    }

    public void GoToAutoSettings()
    {
        SetPanelState(false, true, false);
        if (autoBubble != null) autoBubble.SetActive(true);
        if (manualBubble != null) manualBubble.SetActive(false);
    }

    public void GoToManualSettings()
    {
        SetPanelState(false, false, true);
        if (manualBubble != null) manualBubble.SetActive(true);
        if (autoBubble != null) autoBubble.SetActive(false);
    }

    private void SetPanelState(bool main, bool auto, bool manual)
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(main);
        if (settingsGroup != null) settingsGroup.SetActive(auto);
        if (manualPanel != null) manualPanel.SetActive(manual);
    }
}

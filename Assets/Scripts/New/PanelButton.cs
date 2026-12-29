using System;
using TMPro;
using UnityEngine;

/// <summary>
/// One button of the menu around a layout, as it was before migration step 7. Not used any more.
/// It stays until the old menus are removed, because the scene of an earlier version still names it.
/// </summary>
public class PanelButton : MonoBehaviour
{
    [SerializeField] private Renderer visible;
    [SerializeField] private TextMeshPro label;

    public void Press() { }
}

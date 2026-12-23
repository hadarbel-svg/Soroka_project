using UnityEngine;

/// <summary>
/// Shows the small menu at the left hand while the left thumbstick is pressed in.
/// The checks for X and the right stick never react, because OVRInput gives those buttons other names for a single controller.
/// </summary>
public class LeftHandMenuActivator : MonoBehaviour
{
    [Header("UI Settings")]
    public GameObject bubbleMenu;

    private void Update()
    {
        if (bubbleMenu == null) return;

        bool rightStick = OVRInput.Get(OVRInput.Button.SecondaryThumbstick, OVRInput.Controller.RTouch);
        bool leftStick = OVRInput.Get(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch);
        bool xButton = OVRInput.Get(OVRInput.Button.Three, OVRInput.Controller.LTouch);
        bubbleMenu.SetActive(rightStick || leftStick || xButton);
    }
}

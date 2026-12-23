using UnityEngine;

/// <summary>Shows the small menu at the left hand while X or one of the sticks is held down.</summary>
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

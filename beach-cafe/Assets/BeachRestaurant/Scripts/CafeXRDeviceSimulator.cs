using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Release simulated buttons even after their hand's manipulation modifier is released.</summary>
public sealed class CafeXRDeviceSimulator : XRDeviceSimulator
{
#if ENABLE_VR || UNITY_GAMECORE
    private NearFarInteractor leftHand, rightHand;
    private int restingHandIndex;
    private int fallbackHand;

    protected override void ProcessControlInput()
    {
        restingHandIndex = 0;
        fallbackHand = 0;
        if (!manipulatingLeftController && !manipulatingRightController)
        {
            if (!leftHand || !rightHand)
                foreach (var hand in FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None))
                    if (hand.transform.parent && hand.transform.parent.name == "Left Controller") leftHand = hand;
                    else if (hand.transform.parent && hand.transform.parent.name == "Right Controller") rightHand = hand;

            if (rightHand && rightHand.hasSelection) fallbackHand = 2;
            else if (leftHand && leftHand.hasSelection) fallbackHand = 1;
            else if (rightHand && rightHand.hasHover) fallbackHand = 2;
            else if (leftHand && leftHand.hasHover) fallbackHand = 1;
        }
        base.ProcessControlInput();
    }

    protected override void ProcessAnalogButtonControlInput(ref XRSimulatedControllerState controllerState)
    {
        // When both controllers are resting, route the mouse to the hand
        // already holding or pointing at an interactable (right wins ties).
        if (!manipulatingLeftController && !manipulatingRightController && ++restingHandIndex == fallbackHand)
        {
            ProcessButtonControlInput(ref controllerState);
            return;
        }
        base.ProcessAnalogButtonControlInput(ref controllerState);
        // XRI otherwise preserves button state on a hand that is no longer being
        // manipulated. Releasing Space before the mouse would leave Select pressed.
        if (triggerAction != null && triggerAction.action != null && !triggerAction.action.IsPressed())
        {
            controllerState.trigger = 0f;
            controllerState.WithButton(ControllerButton.TriggerButton, false);
        }
        if (gripAction != null && gripAction.action != null && !gripAction.action.IsPressed())
        {
            controllerState.grip = 0f;
            controllerState.WithButton(ControllerButton.GripButton, false);
        }
    }
#endif
}

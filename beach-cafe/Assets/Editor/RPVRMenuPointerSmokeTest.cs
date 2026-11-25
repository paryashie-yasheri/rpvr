using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.EditorCoroutines.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class RPVRMenuRaycastSmokeTest
{
    public const string ResultPath = "/tmp/rpvr-menu-raycast-test.txt";

    public static void Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        File.WriteAllText(ResultPath, "RUNNING\n");
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
        EditorCoroutineUtility.StartCoroutineOwnerless(CheckRaycast());
    }

    private static IEnumerator CheckRaycast()
    {
        yield return null;
        var menu = UnityEngine.Object.FindAnyObjectByType<CafeMenuController>();
        try
        {
            var input = EventSystem.current.currentInputModule as XRUIInputModule;
            Check(input && input.enableXRInput && !input.enableMouseInput && !input.enableTouchInput,
                "XRUIInputModule accepts XR input only");
            var trackedRaycaster = menu.menuCanvas.GetComponent<TrackedDeviceGraphicRaycaster>();
            Check(trackedRaycaster && trackedRaycaster.enabled && !menu.menuCanvas.GetComponent<UnityEngine.UI.GraphicRaycaster>(),
                "Menu canvas has only the tracked-device raycaster");
            foreach (var hand in UnityEngine.Object.FindObjectsByType<NearFarInteractor>())
                Check(hand.enableUIInteraction && hand.uiPressInput.inputActionReferencePerformed,
                    hand.name + " has UI ray and press actions enabled");

            Canvas.ForceUpdateCanvases();
            var target = menu.mainPanel.transform.Find("Settings").gameObject;
            var origin = menu.viewer.transform.position;
            var direction = (target.transform.position - origin).normalized;
            var eventData = new TrackedDeviceEventData(EventSystem.current)
            {
                layerMask = ~0,
                rayPoints = new List<Vector3> { origin, target.transform.position + direction * .1f },
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            trackedRaycaster.Raycast(eventData, hits);
            Check(hits.Exists(hit => hit.gameObject == target || hit.gameObject.transform.IsChildOf(target.transform)),
                "Tracked-device ray hits the Settings control");
            File.AppendAllText(ResultPath, "PASS\n");
            Debug.Log("RPVR menu XR raycast smoke test passed.");
        }
        catch (Exception exception)
        {
            File.AppendAllText(ResultPath, "FAIL " + exception.Message + "\n");
            Debug.LogException(exception);
        }
    }

    private static void Check(bool condition, string message)
    {
        File.AppendAllText(ResultPath, (condition ? "OK " : "FAIL ") + message + "\n");
        if (!condition) throw new InvalidOperationException(message);
    }
}

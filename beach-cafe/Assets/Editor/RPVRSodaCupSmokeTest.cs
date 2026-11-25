using System;
using System.Collections;
using System.IO;
using Unity.EditorCoroutines.Editor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public static class RPVRSodaCupSmokeTest
{
    public static void Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        File.WriteAllText("/tmp/rpvr-soda-cup-test.txt", "RUNNING");
        EditorCoroutineUtility.StartCoroutineOwnerless(RunChecks());
    }

    private static IEnumerator RunChecks()
    {
        var cup = UnityEngine.Object.FindAnyObjectByType<SodaCupAssembly>();
        var lid = UnityEngine.Object.FindAnyObjectByType<SodaCupLid>();
        var hand = new GameObject("Soda Test Hand").AddComponent<XRDirectInteractor>();
        var cupBody = cup.GetComponent<Rigidbody>();
        cupBody.isKinematic = true;
        var lidGrab = lid.GetComponent<XRGrabInteractable>();
        Check(!cup.IsClosed && !cup.GetComponent<ServingItem>().CanPlaceOnTray, "Empty cup starts open");
        var cupShapes = cup.GetComponentsInChildren<Collider>(true);
        var lidShapes = lid.GetComponentsInChildren<Collider>(true);
        Check(cupShapes.Length == 1 && cupShapes[0] is MeshCollider cupShape && cupShape.convex && cupShape.contactOffset <= .0011f,
            "Cup has one convex hitbox with a small contact margin");
        Check(lidShapes.Length == 1 && lidShapes[0] is MeshCollider lidShape && lidShape.convex,
            "Lid has one disk hitbox and no snagging straw collider");
        Check(GameObject.Find("Drink Nozzle").GetComponentsInChildren<Collider>(true).Length == 0 &&
            GameObject.Find("Drink Dispenser Face").GetComponentsInChildren<Collider>(true).Length == 0,
            "Dispenser decorations leave the filling space clear");
        hand.transform.SetPositionAndRotation(cup.lidAnchor.position, cup.lidAnchor.rotation);
        lid.transform.SetPositionAndRotation(cup.lidAnchor.position, cup.lidAnchor.rotation);
        hand.StartManualInteraction((IXRSelectInteractable)lidGrab);
        for (int frame = 0; frame < 4; frame++) yield return null;
        Check(!cup.CanAcceptLid && !cup.PreviewObject, "Unfilled cup does not offer lid snapping");
        hand.EndManualInteraction();
        for (int frame = 0; frame < 4; frame++) yield return null;
        Check(!cup.IsClosed, "Early lid release cannot seal an empty cup");
        lid.transform.position += Vector3.right * .3f;
        var fillable = cup.GetComponent<SodaFillable>();
        var dispenser = UnityEngine.Object.FindAnyObjectByType<SodaDispenser>();
        Check(fillable && dispenser && fillable is IPreparationProgress, "Soda uses shared preparation interface");
        int readyEvents = 0;
        int progressEvents = 0;
        fillable.Ready += () => readyEvents++;
        fillable.ProgressChanged += value => progressEvents++;
        float duration = fillable.secondsToFill;
        fillable.secondsToFill = 1f;
        var fillingPosition = dispenser.spout.position - Vector3.up * (.06f + cup.lidAnchor.localPosition.y);
        cup.transform.SetPositionAndRotation(fillingPosition, Quaternion.identity);
        Physics.SyncTransforms();
        foreach (var machineShape in dispenser.GetComponentsInChildren<Collider>(true))
            Check(!Physics.ComputePenetration(cupShapes[0], cupShapes[0].transform.position, cupShapes[0].transform.rotation,
                machineShape, machineShape.transform.position, machineShape.transform.rotation, out _, out _),
                "Cup has clear physical space below the outlet");
        float deadline = Time.realtimeSinceStartup + 5f;
        while (fillable.Progress < .35f && Time.realtimeSinceStartup < deadline) yield return null;
        Check(fillable.Progress >= .35f && !fillable.IsReady, "Aligned open cup fills gradually");
        Check(fillable.liquidSurface.gameObject.activeSelf && dispenser.stream.gameObject.activeSelf, "Liquid level and pour stream are visible");
        Check(dispenser.stream.isPlaying && dispenser.stream.particleCount > 0 && !dispenser.stream.collision.enabled &&
            dispenser.stream.GetComponentsInChildren<Collider>(true).Length == 0, "Pour uses live non-colliding particles");
        var bar = cup.transform.Find("Cooking Progress");
        Check(bar && bar.gameObject.activeSelf && bar.Find("Status").GetComponent<UnityEngine.UI.Text>().text.StartsWith("FILLING"), "Cooking progress bar shows filling percentage");
        float partial = fillable.Progress;
        cup.transform.position += Vector3.right * .3f;
        for (int frame = 0; frame < 6; frame++) yield return null;
        Check(Mathf.Approximately(partial, fillable.Progress) && !fillable.IsPreparing, "Removing cup pauses filling");
        Check(!dispenser.stream.isPlaying && dispenser.stream.particleCount == 0, "Removing cup clears the particle stream");
        cup.transform.SetPositionAndRotation(fillingPosition, Quaternion.Euler(65, 0, 0));
        for (int frame = 0; frame < 4; frame++) yield return null;
        Check(Mathf.Approximately(partial, fillable.Progress) && !dispenser.CanFill(fillable), "Tilted cup cannot fill");
        cup.transform.SetPositionAndRotation(fillingPosition, Quaternion.identity);
        deadline = Time.realtimeSinceStartup + 5f;
        while (!fillable.IsReady && Time.realtimeSinceStartup < deadline) yield return null;
        for (int frame = 0; frame < 4; frame++) yield return null;
        Check(fillable.IsReady && fillable.Progress == 1f && readyEvents == 1 && progressEvents > 1, "Filling resumes, caps at full, and raises cooking events");
        Check(Mathf.Abs(fillable.liquidSurface.localPosition.y - fillable.fullHeight) < .001f, "Liquid rises to full anchor");
        Check(!dispenser.stream.gameObject.activeSelf && bar.Find("Status").GetComponent<UnityEngine.UI.Text>().text == "FULL  100%", "Full cup stops stream and shows full progress");
        Check(!cup.GetComponent<ServingItem>().CanPlaceOnTray, "Full cup still needs its lid");
        fillable.secondsToFill = duration;
        hand.transform.position = cup.lidAnchor.position + Vector3.up * .4f;
        hand.StartManualInteraction((IXRSelectInteractable)lidGrab);
        yield return null;
        Check(lidGrab.isSelected && !lid.GetComponent<Rigidbody>().isKinematic, "Lid grabs dynamically");
        hand.EndManualInteraction();
        for (int frame = 0; frame < 4; frame++) yield return null;
        Check(!cup.IsClosed, "Distant release does not snap");
        hand.transform.SetPositionAndRotation(cup.lidAnchor.position, cup.lidAnchor.rotation);
        lid.transform.SetPositionAndRotation(cup.lidAnchor.position, cup.lidAnchor.rotation);
        hand.StartManualInteraction((IXRSelectInteractable)lidGrab);
        for (int frame = 0; frame < 5; frame++)
        {
            lid.transform.SetPositionAndRotation(cup.lidAnchor.position, cup.lidAnchor.rotation);
            yield return null;
        }
        Check(cup.PreviewObject, "Held lid shows snap preview");
        hand.EndManualInteraction();
        for (int frame = 0; frame < 8; frame++) yield return null;
        Check(cup.IsClosed && cup.AttachedLid == lid, "Release snaps lid");
        Check(!lid.GetComponent<Rigidbody>() && !lid.GetComponent<XRGrabInteractable>(), "Lid joins cup physics body");
        Check(cup.GetComponent<XRGrabInteractable>().colliders.Count == 2, "Assembled cup keeps only cup and lid hitboxes");
        Check(Vector3.Distance(lid.transform.position, cup.lidAnchor.position) < .001f, "Lid matches anchor");
        Check(cup.GetComponent<ServingItem>().CanPlaceOnTray, "Closed cup can be served");
        Check(!dispenser.CanFill(fillable), "Closed cup blocks the dispenser");
        fillable.fillProgress = 0;
        Check(!cup.GetComponent<ServingItem>().IsPrepared && cup.GetComponent<ServingItem>().CanPlaceOnTray &&
            !cup.GetComponent<ServingItem>().IsCookQualityCorrect, "Empty lidded cup can be delivered but receives a quality fine");
        fillable.fillProgress = 1;
        CheckCookingReadiness();
        var cupGrab = cup.GetComponent<XRGrabInteractable>();
        cupBody.isKinematic = false;
        hand.StartManualInteraction((IXRSelectInteractable)cupGrab);
        yield return null;
        Check(cupGrab.isSelected && !cupBody.isKinematic, "Assembled cup grabs dynamically");
        hand.EndManualInteraction();
        yield return null;
        Check(!cupGrab.isSelected && cupBody.useGravity && !cupBody.isKinematic, "Assembled cup releases dynamically");
        File.AppendAllText("/tmp/rpvr-soda-cup-test.txt", "\nPASS\n");
        Debug.Log("RPVR soda cup smoke test passed.");
        UnityEngine.Object.Destroy(hand.gameObject);
    }

    private static void Check(bool condition, string message)
    {
        File.AppendAllText("/tmp/rpvr-soda-cup-test.txt", "\n" + (condition ? "OK " : "FAIL ") + message);
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void CheckCookingReadiness()
    {
        var food = new GameObject("Preparation Readiness Test");
        var serving = food.AddComponent<ServingItem>();
        serving.itemType = OrderItem.Fries;
        var stove = food.AddComponent<StoveCookable>();
        Check(!serving.IsPrepared, "Raw stove food is not prepared");
        stove.cookProgress = 1;
        Check(serving.IsPrepared, "Ready stove food is prepared");
        stove.cookProgress = 1.3f;
        Check(serving.CanPlaceOnTray && !serving.IsCookQualityCorrect, "Burnt stove food can be delivered and receives a quality fine");
        stove.cookProgress = 1;
        var fryer = food.AddComponent<FryerCookable>();
        Check(!serving.IsPrepared, "Raw fried food is not prepared");
        fryer.fryProgress = 1;
        Check(serving.IsPrepared, "Ready fried food is prepared");
        fryer.fryProgress = 1.3f;
        Check(serving.CanPlaceOnTray && !serving.IsCookQualityCorrect, "Burnt fried food can be delivered and receives a quality fine");
        UnityEngine.Object.Destroy(food);
    }
}

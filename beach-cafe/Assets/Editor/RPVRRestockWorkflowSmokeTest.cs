using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Exercises each restock button, its spawned item, and the XRI grab/release path in Play Mode.</summary>
public static class RPVRRestockWorkflowSmokeTest
{
    private sealed class ExpectedSupply
    {
        public string Label;
        public string PrefabName;
        public string CompanionPrefabName;
        public BurgerIngredient.IngredientKind? BurgerKind;
        public bool IsFries;
        public bool IsCup;
    }

    private static readonly ExpectedSupply[] ExpectedSupplies =
    {
        new ExpectedSupply { Label = "Bottom Bun", PrefabName = "Bottom Bun Supply", BurgerKind = BurgerIngredient.IngredientKind.BottomBun },
        new ExpectedSupply { Label = "Top Bun", PrefabName = "Top Bun Supply", BurgerKind = BurgerIngredient.IngredientKind.TopBun },
        new ExpectedSupply { Label = "Patty", PrefabName = "Patty Supply", BurgerKind = BurgerIngredient.IngredientKind.Patty },
        new ExpectedSupply { Label = "Raw Fries", PrefabName = "Raw Fries Supply", IsFries = true },
        new ExpectedSupply { Label = "Empty Cup", PrefabName = "Empty Cup Supply", CompanionPrefabName = "Cup Lid Supply", IsCup = true },
    };

    private static bool running;
    private static List<GameObject> createdItems;
    private static NearFarInteractor activeHand;
    private static XRGrabInteractable heldItem;
    private static XRGrabInteractable companionItem;
    private static string activeLabel;
    public static string Status { get; private set; } = "Not run";

    [MenuItem("RPVR/Tests/Restock/Bottom Bun")]
    private static void RunBottomBun() => StartFromMenu("Bottom Bun");

    [MenuItem("RPVR/Tests/Restock/Top Bun")]
    private static void RunTopBun() => StartFromMenu("Top Bun");

    [MenuItem("RPVR/Tests/Restock/Patty")]
    private static void RunPatty() => StartFromMenu("Patty");

    [MenuItem("RPVR/Tests/Restock/Raw Fries")]
    private static void RunRawFries() => StartFromMenu("Raw Fries");

    [MenuItem("RPVR/Tests/Restock/Empty Cup")]
    private static void RunEmptyCup() => StartFromMenu("Empty Cup");

    private static void StartFromMenu(string label)
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("Enter Play Mode before running a restock workflow smoke test.");
        var host = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        if (!host) throw new InvalidOperationException("The main scene needs a GameManager to run the workflow test.");
        host.StartCoroutine(Run(label));
    }

    public static IEnumerator Run(string label)
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("Enter Play Mode before running a restock workflow smoke test.");
        if (running) throw new InvalidOperationException("A restock workflow smoke test is already running.");
        return CatchFailures(RunSteps(label));
    }

    private static IEnumerator RunSteps(string label)
    {
        running = true;
        activeLabel = label;
        Status = $"Running: {label}";
        createdItems = new List<GameObject>();
        activeHand = null;
        heldItem = null;
        companionItem = null;
        var dispenser = UnityEngine.Object.FindAnyObjectByType<RestockDispenser>();
        if (!dispenser || !dispenser.outputPoint || !dispenser.outputArea)
            throw new InvalidOperationException("The Ingredient Restock Station needs a dispenser, output point, and pickup shelf collider.");
        if (dispenser.supplies == null || dispenser.supplies.Length != ExpectedSupplies.Length)
            throw new InvalidOperationException($"Expected {ExpectedSupplies.Length} restock slots; found {dispenser.supplies?.Length ?? 0}.");

        int selectedIndex = Array.FindIndex(ExpectedSupplies, expected => expected.Label == label);
        if (selectedIndex < 0) throw new InvalidOperationException($"Unknown restock supply '{label}'.");
        for (int index = 0; index < ExpectedSupplies.Length; index++)
            ValidateSlot(dispenser.supplies[index], ExpectedSupplies[index]);

        activeHand = UnityEngine.Object.FindObjectsByType<NearFarInteractor>()
            .FirstOrDefault(interactor => interactor.transform.parent != null && interactor.transform.parent.name == "Right Controller");
        if (!activeHand) throw new InvalidOperationException("Could not find the Right Controller Near-Far Interactor.");
        if (activeHand.hasSelection) throw new InvalidOperationException("Release the Right Controller's current item before running this test.");

        var expected = ExpectedSupplies[selectedIndex];
        var slot = dispenser.supplies[selectedIndex];
        var first = PressAndFindSpawn(slot, expected);
        ValidateSpawnedItem(first, expected);
        if (Vector3.Distance(first.transform.position, dispenser.outputPoint.position) > 0.001f)
            throw new InvalidOperationException($"{expected.Label} did not appear at the pickup point.");

        // Give the spawned collider time to settle into the pickup shelf's physics query.
        yield return new WaitForSecondsRealtime(0.25f);
        Physics.SyncTransforms();
        var beforeBlockedPress = SnapshotGrabObjects();
        slot.button.Press();
        yield return new WaitForFixedUpdate();
        Physics.SyncTransforms();
        var blockedPressSpawns = FindNewSlotSpawns(beforeBlockedPress, expected);
        if (blockedPressSpawns.Length != 0)
        {
            createdItems.AddRange(blockedPressSpawns.Select(item => item.gameObject));
            throw new InvalidOperationException($"{expected.Label} dispensed a second item while the pickup shelf was occupied.");
        }

        var body = first.GetComponent<Rigidbody>();
        heldItem = first.GetComponent<XRGrabInteractable>();
        activeHand.StartManualInteraction((IXRSelectInteractable)heldItem);
        if (!activeHand.interactablesSelected.Contains(heldItem) || body.isKinematic)
            throw new InvalidOperationException($"{expected.Label} could not be grabbed as a dynamic Rigidbody.");

        activeHand.EndManualInteraction();
        heldItem = null;
        if (activeHand.interactablesSelected.Contains(first.GetComponent<XRGrabInteractable>()) || body.isKinematic || !body.useGravity)
            throw new InvalidOperationException($"{expected.Label} did not release back to gravity.");

        // Simulate clearing the pickup shelf, then confirm the same button can dispense another portion.
        first.transform.position = dispenser.outputPoint.position + dispenser.transform.right * 0.8f + Vector3.up * 0.5f;
        body.position = first.transform.position;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        MoveCompanionOffTray(dispenser);
        Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        var second = PressAndFindSpawn(slot, expected);
        ValidateSpawnedItem(second, expected);
        second.transform.position = dispenser.outputPoint.position + dispenser.transform.right * 0.9f + Vector3.up * 0.5f;
        var secondBody = second.GetComponent<Rigidbody>();
        secondBody.position = second.transform.position;
        secondBody.linearVelocity = Vector3.zero;
        secondBody.angularVelocity = Vector3.zero;
        MoveCompanionOffTray(dispenser);
        Physics.SyncTransforms();
    }

    private static IEnumerator CatchFailures(IEnumerator steps)
    {
        Exception failure = null;
        while (true)
        {
            object next = null;
            bool hasNext;
            try
            {
                hasNext = steps.MoveNext();
                if (hasNext) next = steps.Current;
            }
            catch (Exception exception)
            {
                failure = exception;
                break;
            }
            if (!hasNext) break;
            yield return next;
        }

        if (heldItem && activeHand && activeHand.interactablesSelected.Contains(heldItem))
            activeHand.EndManualInteraction();
        foreach (var item in createdItems)
            if (item) UnityEngine.Object.Destroy(item);
        Physics.SyncTransforms();
        running = false;
        Status = failure == null ? "PASS: " + activeLabel : "FAIL: " + failure.Message;
        if (failure == null) Debug.Log($"Restock workflow passed: {Status}");
        else Debug.LogException(failure);
    }

    private static void ValidateSlot(RestockDispenser.SupplySlot slot, ExpectedSupply expected)
    {
        if (slot == null || !slot.button || !slot.ingredientPrefab)
            throw new InvalidOperationException($"{expected.Label} needs a button and an ingredient prefab.");
        if (slot.label != expected.Label || slot.ingredientPrefab.name != expected.PrefabName)
            throw new InvalidOperationException($"Restock mapping mismatch for {expected.Label}: got '{slot.label}' / '{slot.ingredientPrefab.name}'.");
        string companionName = slot.companionPrefab ? slot.companionPrefab.name : null;
        if (companionName != expected.CompanionPrefabName)
            throw new InvalidOperationException($"Restock companion mismatch for {expected.Label}: got '{companionName ?? "none"}'.");

        var prefab = slot.ingredientPrefab;
        var grab = prefab.GetComponent<XRGrabInteractable>();
        if (!grab || grab.colliders == null || grab.colliders.Count == 0 || !grab.colliders.Any(collider => collider))
            throw new InvalidOperationException($"{expected.Label} prefab needs an XR grab interactable with a collider.");
        if (!prefab.GetComponent<Rigidbody>())
            throw new InvalidOperationException($"{expected.Label} prefab needs a Rigidbody.");

        if (expected.BurgerKind.HasValue)
        {
            var ingredient = prefab.GetComponent<BurgerIngredient>();
            if (!ingredient || ingredient.kind != expected.BurgerKind.Value)
                throw new InvalidOperationException($"{expected.Label} prefab has the wrong BurgerIngredient kind.");
        }
        if (expected.IsFries && !prefab.GetComponent<FryerCookable>())
            throw new InvalidOperationException("Raw Fries prefab needs FryerCookable.");
        if (expected.IsCup && (!prefab.GetComponent<SodaCupAssembly>() || !prefab.GetComponent<SodaFillable>()))
            throw new InvalidOperationException("Empty Cup prefab needs SodaCupAssembly and SodaFillable.");
        if (expected.CompanionPrefabName != null)
        {
            var companion = slot.companionPrefab;
            if (!companion.GetComponent<SodaCupLid>() || !companion.GetComponent<Rigidbody>())
                throw new InvalidOperationException("The cup companion needs a SodaCupLid and Rigidbody.");
            var companionGrab = companion.GetComponent<XRGrabInteractable>();
            if (!companionGrab || companionGrab.colliders == null || !companionGrab.colliders.Any(collider => collider))
                throw new InvalidOperationException("The cup companion needs an XR grab collider.");
        }
        if (!slot.button.Interaction || !slot.button.Interaction.colliders.Any(collider => collider))
            throw new InvalidOperationException($"{expected.Label} stock button needs an active XRI collider.");
    }

    private static XRGrabInteractable PressAndFindSpawn(RestockDispenser.SupplySlot slot, ExpectedSupply expected)
    {
        var existingObjects = SnapshotGrabObjects();
        slot.button.Press();
        Physics.SyncTransforms();
        var created = FindNewSlotSpawns(existingObjects, expected);
        var primary = created.Where(item => item.name == expected.PrefabName).ToArray();
        var companions = created.Where(item => item.name == expected.CompanionPrefabName).ToArray();
        if (primary.Length != 1 || companions.Length != (expected.CompanionPrefabName == null ? 0 : 1))
        {
            createdItems.AddRange(created.Select(item => item.gameObject));
            throw new InvalidOperationException($"Pressing {expected.Label} created {primary.Length} main items and {companions.Length} companion items.");
        }
        createdItems.AddRange(created.Select(item => item.gameObject));
        companionItem = companions.Length > 0 ? companions[0] : null;
        if (companionItem)
        {
            var companionBody = companionItem.GetComponent<Rigidbody>();
            if (!companionItem.enabled || !companionBody || companionBody.isKinematic || !companionBody.detectCollisions || !companionBody.useGravity)
                throw new InvalidOperationException("Dispensed cup lid is not a dynamic grabbable.");
        }
        return primary[0];
    }

    private static HashSet<XRGrabInteractable> SnapshotGrabObjects() =>
        new HashSet<XRGrabInteractable>(UnityEngine.Object.FindObjectsByType<XRGrabInteractable>());

    private static XRGrabInteractable[] FindNewSlotSpawns(HashSet<XRGrabInteractable> existingObjects, ExpectedSupply expected) =>
        UnityEngine.Object.FindObjectsByType<XRGrabInteractable>()
            .Where(interactable => !existingObjects.Contains(interactable) &&
                (interactable.name == expected.PrefabName || interactable.name == expected.CompanionPrefabName))
            .ToArray();

    private static void MoveCompanionOffTray(RestockDispenser dispenser)
    {
        if (!companionItem) return;
        companionItem.transform.position = dispenser.outputPoint.position + dispenser.transform.right * 0.95f + Vector3.up * 0.5f;
        var body = companionItem.GetComponent<Rigidbody>();
        if (body)
        {
            body.position = companionItem.transform.position;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        companionItem = null;
    }

    private static void ValidateSpawnedItem(XRGrabInteractable item, ExpectedSupply expected)
    {
        var body = item.GetComponent<Rigidbody>();
        if (!item.enabled || item.colliders == null || item.colliders.Count == 0 || !item.colliders.Any(collider => collider))
            throw new InvalidOperationException($"Dispensed {expected.Label} is missing its enabled grab collider list.");
        if (!body || body.isKinematic || !body.detectCollisions || !body.useGravity)
            throw new InvalidOperationException($"Dispensed {expected.Label} is missing its dynamic Rigidbody setup.");
        if (expected.BurgerKind.HasValue)
        {
            var ingredient = item.GetComponent<BurgerIngredient>();
            if (!ingredient || ingredient.kind != expected.BurgerKind.Value || !item.GetComponent<StoveCookable>())
                throw new InvalidOperationException($"Dispensed {expected.Label} is missing its burger/cooking components.");
        }
        if (expected.IsFries && !item.GetComponent<FryerCookable>())
            throw new InvalidOperationException("Dispensed Raw Fries is missing FryerCookable.");
        if (expected.IsCup && (!item.GetComponent<SodaCupAssembly>() || !item.GetComponent<SodaFillable>()))
            throw new InvalidOperationException("Dispensed Empty Cup is missing its fill and lid assembly components.");
    }
}

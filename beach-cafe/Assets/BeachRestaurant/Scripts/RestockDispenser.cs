using System;
using UnityEngine;

/// <summary>Dispenses a fresh grabbable ingredient whenever its labeled XR button is pressed.</summary>
public sealed class RestockDispenser : MonoBehaviour
{
    [Serializable]
    public sealed class SupplySlot
    {
        public string label;
        public HoverPressButton button;
        public GameObject ingredientPrefab;
        public GameObject companionPrefab;
        public Vector3 companionOffset;
        [NonSerialized] public Action pressHandler;
    }

    public SupplySlot[] supplies = Array.Empty<SupplySlot>();
    public Transform outputPoint;
    public BoxCollider outputArea;

    private void OnEnable()
    {
        foreach (var supply in supplies)
            if (supply != null && supply.button)
            {
                supply.pressHandler = () => Dispense(supply);
                supply.button.Pressed += supply.pressHandler;
            }
    }

    private void OnDisable()
    {
        foreach (var supply in supplies)
        {
            if (supply != null && supply.button && supply.pressHandler != null)
                supply.button.Pressed -= supply.pressHandler;
            if (supply != null) supply.pressHandler = null;
        }
    }

    private void Dispense(SupplySlot supply)
    {
        if (supply == null || !supply.ingredientPrefab) { Debug.LogWarning("Restock: missing supply or ingredient prefab.", this); return; }
        if (!outputPoint) { Debug.LogWarning($"Restock '{supply.label}': missing output point.", this); return; }
        if (IsOutputOccupied()) { Debug.Log($"Restock '{supply.label}': pickup shelf is occupied.", this); return; }

        var item = Instantiate(supply.ingredientPrefab, outputPoint.position, outputPoint.rotation);
        PrepareSpawn(item, supply.ingredientPrefab.name);
        Debug.Log($"Restock '{supply.label}': spawned '{item.name}' at {item.transform.position}.", item);

        if (supply.companionPrefab)
        {
            var companion = Instantiate(supply.companionPrefab,
                outputPoint.TransformPoint(supply.companionOffset), outputPoint.rotation);
            PrepareSpawn(companion, supply.companionPrefab.name);
        }
    }

    private static void PrepareSpawn(GameObject item, string itemName)
    {
        item.name = itemName;
        foreach (var body in item.GetComponentsInChildren<Rigidbody>())
        {
            body.isKinematic = false;
            body.detectCollisions = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        foreach (var grab in item.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>())
            grab.enabled = true;
    }

    private bool IsOutputOccupied()
    {
        if (!outputArea) return false;
        var bounds = outputArea.bounds;
        var center = bounds.center + Vector3.up * 0.15f;
        var extents = bounds.extents + Vector3.up * 0.15f;
        var overlaps = Physics.OverlapBox(center, extents,
            Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (var overlap in overlaps)
        {
            if (!overlap || overlap.transform.IsChildOf(transform)) continue;
            if (overlap.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>())
                return true;
        }
        return false;
    }
}

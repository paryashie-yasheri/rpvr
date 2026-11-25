using UnityEngine;

public sealed class ServingItem : MonoBehaviour
{
    public OrderItem itemType;

    public bool IsCookQualityCorrect
    {
        get
        {
            foreach (var component in GetComponentsInChildren<MonoBehaviour>())
                if (component is IPreparationProgress preparation && !preparation.IsReady) return false;
            return true;
        }
    }

    public bool IsPrepared
    {
        get
        {
            foreach (var component in GetComponentsInChildren<MonoBehaviour>())
                if (component is IPreparationProgress preparation && !preparation.IsReady) return false;
            return true;
        }
    }

    public bool CanPlaceOnTray
    {
        get
        {
            if (itemType == OrderItem.Soda)
            {
                var cup = GetComponent<SodaCupAssembly>();
                return !cup || cup.IsClosed;
            }
            if (itemType != OrderItem.Burger) return true;
            var assembly = GetComponentInChildren<BurgerAssembly>();
            return assembly && assembly.IsComplete;
        }
    }
}

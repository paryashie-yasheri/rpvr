using UnityEngine;

public class DebugGameManager : GameManager
{
    private int nextOrderIndex;
    private static readonly OrderItem[][] Pattern = {
        new[] { OrderItem.Burger, OrderItem.Fries, OrderItem.Soda },
        new[] { OrderItem.Fries },
        new[] { OrderItem.Soda, OrderItem.Burger }
    };

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
        if (Orders.Count == 0)
        {
            foreach (var items in Pattern) EnqueueOrder(new Order(items));
        }
    }

    protected override Order GenerateNextOrder()
    {
        var order = new Order(Pattern[nextOrderIndex]);
        nextOrderIndex = (nextOrderIndex + 1) % Pattern.Length;
        return order;
    }
}

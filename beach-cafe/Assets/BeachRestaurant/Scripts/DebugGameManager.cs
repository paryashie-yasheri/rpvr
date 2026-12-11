using System.Collections.Generic;
using UnityEngine;

public class DebugGameManager : GameManager
{
    private const int InitialOrderCount = 3;
    private static readonly OrderItem[] MenuItems = {
        OrderItem.Burger,
        OrderItem.Fries,
        OrderItem.Soda
    };

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
        if (Orders.Count == 0)
        {
            for (int index = 0; index < InitialOrderCount; index++)
                EnqueueOrder(CreateRandomOrder());
        }
    }

    protected override Order GenerateNextOrder() => CreateRandomOrder();

    private static Order CreateRandomOrder()
    {
        var shuffledItems = new List<OrderItem>(MenuItems);
        for (int index = shuffledItems.Count - 1; index > 0; index--)
        {
            int swapIndex = Random.Range(0, index + 1);
            (shuffledItems[index], shuffledItems[swapIndex]) = (shuffledItems[swapIndex], shuffledItems[index]);
        }

        int itemCount = Random.Range(1, shuffledItems.Count + 1);
        return new Order(shuffledItems.GetRange(0, itemCount).ToArray());
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

public static class RPVROrderSmokeTest
{
    public const string ResultPath = "/tmp/rpvr-orders/result.txt";

    public static void Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
        File.WriteAllText(ResultPath, "RUNNING\n");
        new GameObject("Order Smoke Test").AddComponent<RPVROrderSmokeTestRunner>();
    }
}

public sealed class RPVROrderSmokeTestRunner : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return null;
        var menu = FindAnyObjectByType<CafeMenuController>();
        if (menu) menu.StartGame();
        yield return null;
        GameObject itemObject = null;
        GameObject placedItemObject = null;
        try
        {
            var manager = GameManager.Instance;
            var label = FindAnyObjectByType<OrderLabel>().GetComponent<TextMesh>();
            Check(manager && manager.CurrentOrder != null, "A current order is available");
            Check(label.text.Contains("ORDER 1") && label.text.Contains("SHIFT " + manager.ShiftClock) &&
                label.text.Contains("CASH"), "Plate shows the active order, shift timer, and cash total");
            Check(manager.CurrentOrder.items.Count >= 1 && manager.CurrentOrder.items.Count <= 3 &&
                manager.CurrentOrder.items.All(item => label.text.Contains(GameManager.ItemName(item))),
                "Plate lists the randomized order task");

            var generateOrder = typeof(GameManager).GetMethod("GenerateNextOrder", BindingFlags.Instance | BindingFlags.NonPublic);
            var savedRandomState = UnityEngine.Random.state;
            var generatedTasks = new HashSet<string>();
            try
            {
                UnityEngine.Random.InitState(417);
                for (int index = 0; index < 16; index++)
                {
                    var generated = (Order)generateOrder.Invoke(manager, null);
                    generatedTasks.Add(string.Join("+", generated.items.OrderBy(item => item)));
                }
            }
            finally
            {
                UnityEngine.Random.state = savedRandomState;
            }
            Check(generatedTasks.Count > 1, "New tasks vary across randomized menu combinations");

            itemObject = new GameObject("Order Scoring Test Fries");
            var serving = itemObject.AddComponent<ServingItem>();
            serving.itemType = OrderItem.Fries;
            var fryer = itemObject.AddComponent<FryerCookable>();
            fryer.fryProgress = 1f;
            var friesOrder = new Order(OrderItem.Fries);
            var fastPerfect = GameManager.CreateReceipt(friesOrder, new[] { serving }, 10f, 100, 50, 90f, 25);
            var slowPerfect = GameManager.CreateReceipt(friesOrder, new[] { serving }, 90f, 100, 50, 90f, 25);
            Check(fastPerfect.Tip == 44 && fastPerfect.Fine == 0 && fastPerfect.NetPoints == 144,
                "Fast correctly cooked order earns base points plus a tip and no fine");
            Check(slowPerfect.Tip == 0 && slowPerfect.Fine == 0 && slowPerfect.NetPoints == 100,
                "Slow correctly cooked order earns base points without a tip or fine");

            fryer.fryProgress = .5f;
            var undercooked = GameManager.CreateReceipt(friesOrder, new[] { serving }, 10f, 100, 50, 90f, 25);
            Check(undercooked.Fine == 25 && undercooked.NetPoints == 119, "Undercooked item receives one fine");
            fryer.fryProgress = 1.3f;
            var overcooked = GameManager.CreateReceipt(friesOrder, new[] { serving }, 10f, 100, 50, 90f, 25);
            Check(overcooked.Fine == 25 && overcooked.NetPoints == 119, "Overcooked item receives one fine");

            var handoff = FindAnyObjectByType<OrderHandoffController>();
            var tray = handoff.activeTray;
            int startingMoney = manager.Money;
            int startingOrdersServed = manager.OrdersServed;
            var queueField = typeof(GameManager).GetField("orders", BindingFlags.Instance | BindingFlags.NonPublic);
            var queue = (Queue<Order>)queueField.GetValue(manager);
            queue.Clear();
            manager.EnqueueOrder(friesOrder);
            Check(!manager.EvaluateDelivery(Array.Empty<ServingItem>(), out _) && manager.OrdersServed == startingOrdersServed,
                "Missing tray items block delivery without awarding money");

            var trayItemsField = typeof(TrayContents).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic);
            var trayItems = (List<ServingItem>)trayItemsField.GetValue(tray);
            placedItemObject = new GameObject("Delivery Smoke Test Fries");
            placedItemObject.transform.SetParent(tray.transform, false);
            var placedServing = placedItemObject.AddComponent<ServingItem>();
            placedServing.itemType = OrderItem.Fries;
            var placedCookable = placedItemObject.AddComponent<FryerCookable>();
            placedCookable.fryProgress = 1f;
            trayItems.Add(placedServing);
            manager.ClearDeliveryMessage();
            manager.SetActiveTray(null);
            manager.SetActiveTray(tray);
            yield return null;
            ScreenCapture.CaptureScreenshot("/tmp/rpvr-order-checklist.png");
            yield return null;
            var bell = handoff.bell;
            bell.Press();
            float handoffDeadline = Time.realtimeSinceStartup + 3f;
            while ((!handoff.activeTray || handoff.activeTray == tray) && Time.realtimeSinceStartup < handoffDeadline)
                yield return null;
            Check(manager.OrdersServed == startingOrdersServed + 1 && manager.Money == startingMoney + 150,
                "Bell delivery credits base points and the fast perfect tip");
            Check(handoff.activeTray && handoff.activeTray != tray && manager.CurrentOrder != null,
                "Handoff removes the old tray and spawns a clean tray for the next order");

            File.AppendAllText(RPVROrderSmokeTest.ResultPath, "PASS\n");
            Debug.Log("RPVR order and scoring smoke test passed.");
        }
        finally
        {
            if (itemObject) Destroy(itemObject);
            if (placedItemObject) Destroy(placedItemObject);
            Destroy(gameObject);
        }
    }

    private static void Check(bool condition, string message)
    {
        File.AppendAllText(RPVROrderSmokeTest.ResultPath, (condition ? "OK " : "FAIL ") + message + "\n");
        if (!condition) throw new InvalidOperationException(message);
    }
}

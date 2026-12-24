using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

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
            var orderLabel = FindAnyObjectByType<OrderLabel>();
            var label = orderLabel.GetComponent<TextMesh>();
            Check(manager && manager.CurrentOrder != null, "A current order is available");
            Check(label.text.Contains("ORDER 1") && orderLabel.timerLabel.text == manager.ShiftClock &&
                label.transform.parent.Find("Order Money"), "Board shows the active order, shift timer, and cash total");
            Check(manager.CurrentOrder.items.Count >= 1 && manager.CurrentOrder.items.Count <= 3 &&
                manager.CurrentOrder.items.All(item => label.transform.parent.Find("Order " + item)),
                "Board shows icons for the randomized order");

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

            var bell = handoff.bell;
            bell.Press();
            var feedback = handoff.GetComponents<AudioSource>().SingleOrDefault(source =>
                source.clip == handoff.imperfectOrderClip && source.pitch > 1f);
            Check(feedback && feedback.isPlaying && handoff.activeTray == tray,
                "Rejected order plays feedback and keeps the tray");

            placedItemObject = PlaceFries(tray, 1f);
            var placedServing = placedItemObject.GetComponent<ServingItem>();
            var body = placedItemObject.GetComponent<Rigidbody>();
            yield return null;
            Check(tray.Items.Contains(placedServing), "Fries are selected by the tray socket");
            bell.Press();
            Check(feedback.isPlaying && feedback.clip == handoff.perfectOrderClip && feedback.pitch == 1f,
                "Perfect order plays the success chime");
            Check(placedItemObject.transform.parent == tray.transform && body.isKinematic && !body.detectCollisions,
                "Handoff releases the socket and attaches the fries to the tray");
            var localPosition = placedItemObject.transform.localPosition;
            var localRotation = placedItemObject.transform.localRotation;
            var trayStart = tray.transform.position;
            float initialScale = tray.transform.localScale.magnitude;
            yield return new WaitForSeconds(handoff.handoffDuration * .5f);
            Check(Vector3.Distance(tray.transform.position, trayStart) > .05f &&
                placedItemObject.transform.parent == tray.transform &&
                Vector3.Distance(placedItemObject.transform.localPosition, localPosition) < .001f &&
                Quaternion.Angle(placedItemObject.transform.localRotation, localRotation) < .1f,
                "Fries keep their position and rotation on the moving tray");
            float handoffDeadline = Time.realtimeSinceStartup + 3f;
            bool shrankBeforeRemoval = false;
            while ((!handoff.activeTray || handoff.activeTray == tray) && Time.realtimeSinceStartup < handoffDeadline)
            {
                if (tray && tray.transform.localScale.magnitude < initialScale * .25f)
                    shrankBeforeRemoval = true;
                yield return null;
            }
            Check(shrankBeforeRemoval, "The outgoing tray shrinks before it is removed");
            Check(manager.OrdersServed == startingOrdersServed + 1 && manager.Money == startingMoney + 150,
                "Bell delivery credits base points and the fast perfect tip");
            Check(handoff.activeTray && handoff.activeTray != tray && manager.CurrentOrder != null,
                "Handoff removes the old tray and spawns a clean tray for the next order");

            foreach (float fryProgress in new[] { .5f, 1.3f })
            {
                tray = handoff.activeTray;
                queue.Clear();
                manager.EnqueueOrder(friesOrder);
                placedItemObject = PlaceFries(tray, fryProgress);
                yield return null;
                Check(manager.EvaluateDelivery(tray.Items, out var receipt) && receipt.QualityFaults == 1,
                    $"Fries at progress {fryProgress} are accepted with a quality fault");
                bell.Press();
                Check(feedback.isPlaying && feedback.clip == handoff.imperfectOrderClip && feedback.pitch < 1f,
                    $"Fries at progress {fryProgress} play the low quality signal");
                handoffDeadline = Time.realtimeSinceStartup + 3f;
                while ((!handoff.activeTray || handoff.activeTray == tray) && Time.realtimeSinceStartup < handoffDeadline)
                    yield return null;
                Check(handoff.activeTray && handoff.activeTray != tray, "A quality fault still completes the delivery");
            }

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

    private GameObject PlaceFries(TrayContents tray, float progress)
    {
        var slot = tray.slots.Single(candidate => candidate.acceptedItem == OrderItem.Fries);
        var item = new GameObject("Delivery Smoke Test Fries");
        item.transform.SetParent(transform, false);
        item.transform.position = slot.transform.position;
        item.AddComponent<ServingItem>().itemType = OrderItem.Fries;
        item.AddComponent<FryerCookable>().fryProgress = progress;
        item.AddComponent<BoxCollider>().size = Vector3.one * .05f;
        item.AddComponent<Rigidbody>().interpolation = RigidbodyInterpolation.Interpolate;
        var grab = item.AddComponent<XRGrabInteractable>();
        slot.interactionManager.SelectEnter((IXRSelectInteractor)slot, grab);
        return item;
    }

    private static void Check(bool condition, string message)
    {
        File.AppendAllText(RPVROrderSmokeTest.ResultPath, (condition ? "OK " : "FAIL ") + message + "\n");
        if (!condition) throw new InvalidOperationException(message);
    }
}

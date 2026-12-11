using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum OrderItem { Burger, Fries, Soda }

[Serializable]
public class Order
{
    public List<OrderItem> items = new List<OrderItem>();

    public Order(params OrderItem[] items) => this.items = new List<OrderItem>(items);
}

public sealed class OrderDeliveryReceipt
{
    public Order Order { get; }
    public int BasePoints { get; }
    public int Tip { get; }
    public int Fine { get; }
    public int QualityFaults { get; }
    public int NetPoints => BasePoints + Tip - Fine;
    public float SecondsTaken { get; }

    public OrderDeliveryReceipt(Order order, int basePoints, int tip, int fine, int qualityFaults, float secondsTaken)
    {
        Order = order;
        BasePoints = basePoints;
        Tip = tip;
        Fine = fine;
        QualityFaults = qualityFaults;
        SecondsTaken = secondsTaken;
    }
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private List<Order> initialOrders = new List<Order>();
    [Header("Delivery scoring")]
    [Min(0)] public int basePointsPerOrder = 100;
    [Min(0)] public int maximumTip = 50;
    [Min(1f)] public float tipWindowSeconds = 90f;
    [Min(0)] public int finePerBadItem = 25;
    [Header("Playtest shift")]
    [Min(1f)] public float shiftDurationSeconds = 180f;
    private readonly Queue<Order> orders = new Queue<Order>();
    private float currentOrderStartedAt;
    private float shiftSecondsRemaining;
    private bool shiftStarted;
    private bool shiftEnded;
    private TrayContents activeTray;
    private string lastDeliveryMessage = "";
    public bool DeliveryMismatch { get; private set; }
    private int money;
    private int ordersServed;

    public IReadOnlyCollection<Order> Orders => orders;
    public Order CurrentOrder => orders.Count > 0 ? orders.Peek() : null;
    public event Action OrdersChanged;
    public event Action StateChanged;
    public event Action<TrayContents> ActiveTrayChanged;
    public event Action ShiftEnded;
    public TrayContents ActiveTray => activeTray;
    public int Money => money;
    public int OrdersServed => ordersServed;
    public string LastDeliveryMessage => lastDeliveryMessage;
    public bool ShiftStarted => shiftStarted;
    public bool IsShiftOver => shiftEnded;
    public float ShiftSecondsRemaining => Mathf.Max(0f, shiftSecondsRemaining);
    public string ShiftClock
    {
        get
        {
            int seconds = Mathf.CeilToInt(ShiftSecondsRemaining);
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }
    public int CurrentTip => !shiftStarted || shiftEnded || CurrentOrder == null
        ? 0
        : CalculateTip(Time.time - currentOrderStartedAt, maximumTip, tipWindowSeconds);

    protected virtual void Awake()
    {
        if (Instance && Instance != this)
        {
            Debug.LogError("Only one GameManager can be active.", this);
            enabled = false;
            return;
        }
        Instance = this;
        foreach (var order in initialOrders) if (order != null) orders.Enqueue(order);
        activeTray = FindAnyObjectByType<TrayContents>();
        currentOrderStartedAt = Time.time;
        shiftSecondsRemaining = shiftDurationSeconds;
    }

    private void Update()
    {
        if (!shiftStarted || shiftEnded) return;
        shiftSecondsRemaining = Mathf.Max(0f, shiftSecondsRemaining - Time.deltaTime);
        if (shiftSecondsRemaining <= 0f) EndShift();
    }

    protected virtual void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void EnqueueOrder(Order order)
    {
        if (order == null) throw new ArgumentNullException(nameof(order));
        bool wasEmpty = orders.Count == 0;
        orders.Enqueue(order);
        if (wasEmpty) currentOrderStartedAt = Time.time;
        OrdersChanged?.Invoke();
        StateChanged?.Invoke();
    }

    public void StartShift()
    {
        if (shiftStarted || shiftEnded) return;
        shiftStarted = true;
        shiftSecondsRemaining = Mathf.Max(1f, shiftDurationSeconds);
        currentOrderStartedAt = Time.time;
        money = 0;
        ordersServed = 0;
        lastDeliveryMessage = "";
        DeliveryMismatch = false;
        StateChanged?.Invoke();
    }

    private void EndShift()
    {
        if (shiftEnded) return;
        shiftSecondsRemaining = 0f;
        shiftEnded = true;
        ShiftEnded?.Invoke();
        StateChanged?.Invoke();
    }

    public Order CompleteCurrentOrder()
    {
        if (orders.Count == 0) return null;
        var order = orders.Dequeue();
        currentOrderStartedAt = Time.time;
        OrdersChanged?.Invoke();
        StateChanged?.Invoke();
        return order;
    }

    protected void ReplaceCurrentOrder(Order order)
    {
        if (order == null) throw new ArgumentNullException(nameof(order));
        var remaining = orders.ToArray();
        orders.Clear();
        orders.Enqueue(order);
        for (int i = 1; i < remaining.Length; i++) orders.Enqueue(remaining[i]);
        currentOrderStartedAt = Time.time;
        OrdersChanged?.Invoke();
        StateChanged?.Invoke();
    }

    protected virtual Order GenerateNextOrder() => null;

    public void SetActiveTray(TrayContents tray)
    {
        if (activeTray == tray) return;
        activeTray = tray;
        ActiveTrayChanged?.Invoke(activeTray);
        StateChanged?.Invoke();
    }

    public void ClearDeliveryMessage()
    {
        if (string.IsNullOrEmpty(lastDeliveryMessage)) return;
        lastDeliveryMessage = "";
        DeliveryMismatch = false;
        StateChanged?.Invoke();
    }

    public bool EvaluateDelivery(IReadOnlyList<ServingItem> items, out OrderDeliveryReceipt receipt)
    {
        receipt = null;
        DeliveryMismatch = false;
        if (shiftEnded)
        {
            SetDeliveryMessage("Shift over. Final cash: $" + money);
            return false;
        }
        var order = CurrentOrder;
        if (order == null)
        {
            SetDeliveryMessage("No active order.");
            return false;
        }

        var served = items == null ? new List<ServingItem>() : items.Where(item => item).ToList();
        if (served.Any(item => !item.CanPlaceOnTray))
        {
            SetDeliveryMessage("Finish assembling every item first.");
            return false;
        }
        if (!MatchesOrder(order, served))
        {
            DeliveryMismatch = true;
            SetDeliveryMessage(DescribeOrderMismatch(order, served));
            return false;
        }

        float secondsTaken = Mathf.Max(0f, Time.time - currentOrderStartedAt);
        receipt = CreateReceipt(order, served, secondsTaken, basePointsPerOrder, maximumTip, tipWindowSeconds, finePerBadItem);
        return true;
    }

    public bool CompleteDelivery(OrderDeliveryReceipt receipt)
    {
        if (receipt == null || CurrentOrder != receipt.Order) return false;
        if (orders.Count > 0) orders.Dequeue();
        ordersServed++;
        money += receipt.NetPoints;
        if (!shiftEnded && orders.Count == 0)
        {
            var next = GenerateNextOrder();
            if (next != null) orders.Enqueue(next);
        }
        currentOrderStartedAt = Time.time;
        lastDeliveryMessage = $"+${receipt.NetPoints}  (tip ${receipt.Tip}, fine ${receipt.Fine})";
        DeliveryMismatch = false;
        OrdersChanged?.Invoke();
        StateChanged?.Invoke();
        return true;
    }

    public static OrderDeliveryReceipt CreateReceipt(Order order, IReadOnlyList<ServingItem> items, float secondsTaken,
        int basePoints, int maximumTip, float tipWindowSeconds, int finePerBadItem)
    {
        int qualityFaults = items.Count(item => item && !item.IsCookQualityCorrect);
        int tip = CalculateTip(secondsTaken, maximumTip, tipWindowSeconds);
        return new OrderDeliveryReceipt(order, basePoints, tip, qualityFaults * finePerBadItem, qualityFaults, secondsTaken);
    }

    public static int CalculateTip(float secondsTaken, int maximumTip, float tipWindowSeconds) =>
        maximumTip <= 0 || tipWindowSeconds <= 0f
            ? 0
            : Mathf.RoundToInt(maximumTip * Mathf.Clamp01(1f - Mathf.Max(0f, secondsTaken) / tipWindowSeconds));

    private void SetDeliveryMessage(string message)
    {
        lastDeliveryMessage = message;
        StateChanged?.Invoke();
    }

    private static bool MatchesOrder(Order order, IReadOnlyList<ServingItem> items)
    {
        if (order.items == null || order.items.Count != items.Count) return false;
        foreach (OrderItem type in Enum.GetValues(typeof(OrderItem)))
            if (order.items.Count(item => item == type) != items.Count(item => item.itemType == type)) return false;
        return true;
    }

    private static string DescribeOrderMismatch(Order order, IReadOnlyList<ServingItem> items)
    {
        var missing = new List<string>();
        var extra = new List<string>();
        foreach (OrderItem type in Enum.GetValues(typeof(OrderItem)))
        {
            int difference = order.items.Count(item => item == type) - items.Count(item => item.itemType == type);
            if (difference > 0) missing.Add($"{ItemName(type)} x{difference}");
            else if (difference < 0) extra.Add($"{ItemName(type)} x{-difference}");
        }
        if (missing.Count > 0 && extra.Count > 0) return $"Missing {string.Join(", ", missing)}; extra {string.Join(", ", extra)}.";
        if (missing.Count > 0) return $"Missing {string.Join(", ", missing)}.";
        return $"Remove {string.Join(", ", extra)}.";
    }

    public static string ItemName(OrderItem item)
    {
        switch (item)
        {
            case OrderItem.Burger: return "Burger";
            case OrderItem.Fries: return "Fries";
            case OrderItem.Soda: return "Soda";
            default: return item.ToString();
        }
    }
}

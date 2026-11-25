using System.Linq;
using System.Text;
using UnityEngine;

[RequireComponent(typeof(TextMesh))]
public sealed class OrderLabel : MonoBehaviour
{
    private GameManager manager;
    private TrayContents tray;
    private TextMesh label;
    private float nextRefresh;

    private void Awake() => label = GetComponent<TextMesh>();

    private void Start()
    {
        manager = GameManager.Instance;
        if (!manager)
        {
            Debug.LogError("OrderLabel requires a GameManager in the scene.", this);
            return;
        }
        manager.OrdersChanged += Refresh;
        manager.StateChanged += Refresh;
        manager.ActiveTrayChanged += SetTray;
        SetTray(manager.ActiveTray);
        Refresh();
    }

    private void Update()
    {
        if (!manager || Time.time < nextRefresh) return;
        nextRefresh = Time.time + .5f;
        Refresh();
    }

    private void OnDestroy()
    {
        if (manager)
        {
            manager.OrdersChanged -= Refresh;
            manager.StateChanged -= Refresh;
            manager.ActiveTrayChanged -= SetTray;
        }
        SetTray(null);
    }

    private void SetTray(TrayContents next)
    {
        if (tray) tray.ContentsChanged -= Refresh;
        tray = next;
        if (tray) tray.ContentsChanged += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        if (!label || !manager) return;
        var order = manager.CurrentOrder;
        if (order == null || order.items == null || order.items.Count == 0)
        {
            label.text = $"NO ORDERS\nCASH  ${manager.Money}";
            return;
        }

        var text = new StringBuilder();
        text.AppendLine($"ORDER {manager.OrdersServed + 1}");
        foreach (var group in order.items.GroupBy(item => item))
        {
            int required = group.Count();
            int present = tray ? tray.Count(group.Key) : 0;
            string task = OrderName(group.Key, required);
            bool complete = present >= required;
            int qualityFaults = tray
                ? tray.Items.Count(item => item && item.itemType == group.Key && !item.IsCookQualityCorrect)
                : 0;
            text.AppendLine(complete ? CrossOut(task) + (qualityFaults > 0 ? " !" : "") : $"[ ] {task}");
        }

        foreach (OrderItem type in System.Enum.GetValues(typeof(OrderItem)))
        {
            int count = tray ? tray.Count(type) : 0;
            int required = order.items.Count(item => item == type);
            if (count > required) text.AppendLine($"REMOVE {GameManager.ItemName(type)} x{count - required}");
        }

        text.AppendLine($"TIP ${manager.CurrentTip}    CASH ${manager.Money}");
        if (!string.IsNullOrEmpty(manager.LastDeliveryMessage)) text.AppendLine(manager.LastDeliveryMessage);
        label.text = text.ToString().TrimEnd();
    }

    private static string OrderName(OrderItem item, int count) =>
        count == 1 ? GameManager.ItemName(item) : $"{GameManager.ItemName(item)} x{count}";

    private static string CrossOut(string value)
    {
        var crossed = new StringBuilder(value.Length * 2);
        foreach (char character in value)
        {
            crossed.Append(character);
            if (!char.IsWhiteSpace(character)) crossed.Append('\u0336');
        }
        return crossed.ToString();
    }
}

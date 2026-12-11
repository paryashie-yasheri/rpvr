using System.Linq;
using System.Text;
using UnityEngine;

[RequireComponent(typeof(TextMesh))]
public sealed class OrderLabel : MonoBehaviour
{
    public TextMesh timerLabel;
    public Sprite burgerIcon, friesIcon, sodaIcon;
    private TextMesh moneyLabel;
    private readonly System.Collections.Generic.List<GameObject> itemIcons = new System.Collections.Generic.List<GameObject>();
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
        moneyLabel = CreateText("Order Money", new Vector3(-.48f, 1.94f, .245f), .008f);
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
        if (timerLabel) timerLabel.text = manager.ShiftClock;
        if (moneyLabel) moneyLabel.text = $"TIP ${manager.CurrentTip}\nCASH ${manager.Money}";
        foreach (var icon in itemIcons) if (icon) Destroy(icon);
        itemIcons.Clear();
        if (manager.IsShiftOver)
        {
            label.text = $"SHIFT COMPLETE\nFINAL CASH  ${manager.Money}\nORDERS SERVED  {manager.OrdersServed}";
            return;
        }

        var order = manager.CurrentOrder;
        if (order == null || order.items == null || order.items.Count == 0)
        {
            label.text = $"NO ORDERS\nCASH  ${manager.Money}";
            return;
        }

        label.text = $"ORDER {manager.OrdersServed + 1}";
        var groups = order.items.GroupBy(item => item).ToArray();
        for (int i = 0; i < groups.Length; i++)
        {
            var group = groups[i];
            int required = group.Count();
            int present = tray ? tray.Count(group.Key) : 0;
            int faults = tray ? tray.Items.Count(item => item && item.itemType == group.Key && !item.IsCookQualityCorrect) : 0;
            var sprite = group.Key == OrderItem.Burger ? burgerIcon : group.Key == OrderItem.Fries ? friesIcon : sodaIcon;
            float x = (i - (groups.Length - 1) * .5f) * .20f;
            var root = new GameObject("Order " + group.Key);
            root.transform.SetParent(transform.parent, true);
            root.transform.position = new Vector3(x, 1.57f, .245f);
            root.transform.rotation = Quaternion.identity;
            var icon = root.AddComponent<SpriteRenderer>();
            icon.sprite = sprite;
            icon.color = present >= required ? new Color(.3f, .65f, .38f) : new Color(.16f, .34f, .38f);
            if (sprite) root.transform.localScale = Vector3.one * (.14f / sprite.bounds.size.x);
            itemIcons.Add(root);
            var status = CreateText("Order Item Status", new Vector3(x, 1.45f, .245f), .006f);
            status.text = $"{present}/{required}" + (faults > 0 ? " !" : "") + (present > required ? " REMOVE" : "");
            itemIcons.Add(status.gameObject);
        }
        if (!string.IsNullOrEmpty(manager.LastDeliveryMessage)) label.text += "\n" + manager.LastDeliveryMessage;
    }

    private TextMesh CreateText(string objectName, Vector3 position, float characterSize)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform.parent, true);
        go.transform.SetPositionAndRotation(position, label.transform.rotation);
        var text = go.AddComponent<TextMesh>();
        text.font = label.font;
        text.fontSize = label.fontSize;
        text.fontStyle = label.fontStyle;
        text.characterSize = characterSize;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = label.color;
        go.GetComponent<Renderer>().sharedMaterial = text.font.material;
        return text;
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

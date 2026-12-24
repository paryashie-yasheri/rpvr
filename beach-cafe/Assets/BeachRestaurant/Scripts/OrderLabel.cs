using System.Linq;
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
        moneyLabel = CreateText("Order Money", new Vector3(-.48f, 1.78f, .245f), .008f);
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
        if (tray) tray.ContentsChanged -= Refresh;
        if (moneyLabel) Destroy(moneyLabel.gameObject);
        ClearItemIcons();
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
        if (!isActiveAndEnabled || !label || !manager) return;
        if (timerLabel) timerLabel.text = manager.ShiftClock;
        if (moneyLabel) moneyLabel.text = $"TIP ${manager.CurrentTip}\nCASH ${manager.Money}";
        ClearItemIcons();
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
        var items = order.items.ToList();
        if (manager.DeliveryMismatch && tray)
            foreach (OrderItem type in System.Enum.GetValues(typeof(OrderItem)))
            {
                int extra = tray.Items.Count(item => item && item.itemType == type) - order.items.Count(item => item == type);
                for (int i = 0; i < extra; i++) items.Add(type);
            }
        items.Sort();
        for (int i = 0; i < items.Count; i++)
        {
            var type = items[i];
            int occurrence = items.Take(i).Count(item => item == type);
            bool extra = occurrence >= order.items.Count(item => item == type);
            var served = tray ? tray.Items.Where(item => item && item.itemType == type).ToArray() : System.Array.Empty<ServingItem>();
            var sprite = type == OrderItem.Burger ? burgerIcon : type == OrderItem.Fries ? friesIcon : sodaIcon;
            float x = (i - (items.Count - 1) * .5f) * .20f;
            var root = new GameObject("Order " + type);
            root.transform.SetParent(transform.parent, true);
            root.transform.position = new Vector3(x, 1.69f, .245f);
            root.transform.rotation = Quaternion.identity;
            var icon = root.AddComponent<SpriteRenderer>();
            icon.sprite = sprite;
            icon.color = occurrence >= served.Length ? new Color(.38f, .45f, .43f) : served[occurrence].IsCookQualityCorrect ? Color.white : new Color(.85f, .16f, .12f);
            if (sprite) root.transform.localScale = Vector3.one * (.14f / sprite.bounds.size.x);
            itemIcons.Add(root);
            if (manager.DeliveryMismatch && (extra || occurrence >= served.Length))
            {
                var cross = CreateText("Missing Item Cross", new Vector3(x, 1.59f, .245f), .008f);
                cross.text = "×";
                cross.color = new Color(.85f, .16f, .12f);
                itemIcons.Add(cross.gameObject);
            }
        }
        if (!manager.DeliveryMismatch && !string.IsNullOrEmpty(manager.LastDeliveryMessage)) label.text += "\n" + manager.LastDeliveryMessage;
    }

    private void ClearItemIcons()
    {
        foreach (var icon in itemIcons) if (icon) Destroy(icon);
        itemIcons.Clear();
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

}

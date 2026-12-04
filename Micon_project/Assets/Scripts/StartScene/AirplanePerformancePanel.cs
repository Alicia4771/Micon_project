using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AirplanePerformancePanel : MonoBehaviour
{
    [SerializeField] private AirPlaneChoosePanelManager chooseManager;
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private TMP_FontAsset fontAsset;
    [SerializeField] private Vector2 topLeftMargin = new Vector2(20f, 20f);
    [SerializeField] private Vector2 panelSize = new Vector2(220f, 155f);
    private TextMeshProUGUI nameText, descriptionText;
    private readonly RectTransform[] hpFills = new RectTransform[10];
    private readonly RectTransform[] movementFills = new RectTransform[10];
    private bool hasDisplayedType;
    private AirplaneType displayedType;

    private void Start()
    {
        if (chooseManager == null || targetCanvas == null || fontAsset == null)
        {
            Debug.LogError("性能パネルの参照を設定してください。", this);
            enabled = false;
            return;
        }
        RectTransform panel = Rect("AirplanePerformancePanel", targetCanvas.transform);
        Place(panel, new Vector2(topLeftMargin.x, -topLeftMargin.y),
            new Vector2(Mathf.Max(220f, panelSize.x), Mathf.Max(155f, panelSize.y)));
        Image(panel, new Color(0.04f, 0.07f, 0.12f, 0.88f));
        CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        nameText = Text("AirplaneName", panel, new Vector2(16f, -12f), panel.sizeDelta.x - 32f, 24f);
        nameText.fontStyle = FontStyles.Bold;
        Text("HpLabel", panel, new Vector2(16f, -53f), 82f, 18f).text = "耐久力";
        Text("MovementLabel", panel, new Vector2(16f, -85f), 82f, 18f).text = "移動性能";
        Meter(panel, "Hp", -59f, new Color(0.35f, 0.85f, 0.55f), hpFills);
        Meter(panel, "Movement", -91f, new Color(0.3f, 0.7f, 1f), movementFills);
        descriptionText = Text("Description", panel, new Vector2(16f, -120f), panel.sizeDelta.x - 32f, 16f);
        descriptionText.enableAutoSizing = true;
        descriptionText.fontSizeMin = 11f;
        descriptionText.fontSizeMax = 16f;
    }

    private void LateUpdate()
    {
        if (!chooseManager.TryGetPreviewAirplaneType(out AirplaneType type)) return;
        if (hasDisplayedType && type == displayedType) return;
        displayedType = type;
        hasDisplayedType = true;
        AirplanePerformance performance = AirplaneSelection.GetPerformance(type);
        float maxHp = 1f, maxMovement = 0.01f;
        foreach (AirplaneType candidate in System.Enum.GetValues(typeof(AirplaneType)))
        {
            AirplanePerformance value = AirplaneSelection.GetPerformance(candidate);
            maxHp = Mathf.Max(maxHp, value.MaxHp);
            maxMovement = Mathf.Max(maxMovement, value.MovementMultiplier);
        }
        Fill(hpFills, performance.MaxHp / maxHp);
        Fill(movementFills, performance.MovementMultiplier / maxMovement);
        switch (type)
        {
            case AirplaneType.Lightweight:
                nameText.text = "軽量型";
                descriptionText.text = "素早く動けるが、衝突に弱い";
                break;
            case AirplaneType.Heavyweight:
                nameText.text = "重量型";
                descriptionText.text = "衝突に強いが、早めの回避が必要";
                break;
            default:
                nameText.text = "標準型";
                descriptionText.text = "操作と耐久力のバランスがよい";
                break;
        }
    }

    private void Meter(RectTransform parent, string name, float y, Color color, RectTransform[] fills)
    {
        float width = (parent.sizeDelta.x - 116f - 27f) / 10f;
        for (int i = 0; i < 10; i++)
        {
            RectTransform segment = Rect(name + i, parent);
            Place(segment, new Vector2(100f + i * (width + 3f), y), new Vector2(width, 18f));
            Image(segment, new Color(0.25f, 0.3f, 0.36f));
            RectTransform fill = Rect("Fill", segment);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            Image(fill, color);
            fills[i] = fill;
        }
    }

    private void Fill(RectTransform[] fills, float ratio)
    {
        for (int i = 0; i < fills.Length; i++)
        {
            fills[i].anchorMax = new Vector2(Mathf.Clamp01(ratio * 10f - i), 1f);
            fills[i].offsetMin = fills[i].offsetMax = Vector2.zero;
        }
    }

    private RectTransform Rect(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void Image(RectTransform rect, Color color)
    {
        UnityEngine.UI.Image image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private TextMeshProUGUI Text(string name, RectTransform parent, Vector2 position, float width, float size)
    {
        RectTransform rect = Rect(name, parent);
        Place(rect, position, new Vector2(width, 30f));
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = fontAsset;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        return text;
    }
}

using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 조리대 모형이 곧 키 격자다 (구현 중 결정 2026-12-17). 통마다 키 글자·재료 이름·남은 양을 띄우고,
// 키를 누르면 그 통이 내려갔다 올라오고, 틀린 키면 빨갛게도 보인다. 보여 주기만 하고 재고는 바꾸지 않는다.
// 모형의 부품 이름(Bin_meat_Q, Lid_meat_R, Food_meat_Q)에서 키를 찾는다.
public class CounterKeyGrid : MonoBehaviour, IKeyGrid
{
    [SerializeField] private ZoneType zone;
    [SerializeField] private PrepTable prepTable;
    [SerializeField] private Camera viewCamera;
    [Tooltip("글자를 붙일 곳. 제조 화면(MakingScreen) 안이라 구역 밖에서는 함께 숨는다")]
    [SerializeField] private RectTransform labelRoot;

    [Header("누르는 손맛 (입력을 막지 않는다)")]
    [Tooltip("통이 내려가는 깊이(m)")]
    [SerializeField, Min(0f)] private float pressDepth = 0.035f;
    [Tooltip("내려가는 시간. 짧을수록 바로 반응하는 느낌")]
    [SerializeField, Min(0f)] private float pressSeconds = 0.03f;
    [Tooltip("올라오는 시간")]
    [SerializeField, Min(0f)] private float releaseSeconds = 0.16f;
    [SerializeField] private Ease releaseEase = Ease.OutBack;

    [Header("틀린 키 (주문에 없거나 더 넣음, 재료 부족, 닫힌 칸)")]
    [SerializeField] private Color wrongColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField, Min(0.01f)] private float wrongSeconds = 0.15f;

    [Header("글자")]
    [Tooltip("통 하나의 폭(m). 글자 크기를 화면에 보이는 통의 크기에 맞춘다")]
    [SerializeField, Min(0.01f)] private float binWidth = 0.21f;
    [SerializeField] private Color labelColor = Color.white;

    private const float LabelSize = 120f;   // 글자를 배치하는 기준 크기. 화면의 통 크기에 맞춰 통째로 늘이고 줄인다
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private class Slot
    {
        public Transform Bin;
        public Vector3 RestPosition;
        public Vector3 PressedPosition;
        public Renderer[] Wood;         // 통과 뚜껑. 틀린 키일 때 빨갛게 물든다
        public GameObject Food;
        public RectTransform Label;
        public Text NameText;
        public Text AmountText;
        public bool Open = true;
    }

    private readonly Dictionary<Key, Slot> slots = new Dictionary<Key, Slot>();
    private MaterialPropertyBlock tintBlock;
    private bool visible;

    public ZoneType Zone => zone;

    private void Awake()
    {
        tintBlock = new MaterialPropertyBlock();
        FindParts();
    }

    private void Start()
    {
        // 재료가 떨어지면 통이 비어 보인다. 직원이 쓰거나 채운 것도 따라간다.
        foreach (IngredientBin bin in prepTable.GetZone(zone).Bins)
        {
            IngredientBin source = bin;
            source.Changed += () => ShowFood(source);
            ShowFood(source);
        }
    }

    private void OnDestroy()
    {
        foreach (Slot slot in slots.Values)
        {
            slot.Bin.DOKill();
            DOTween.Kill(slot);
        }
    }

    // 이 조리대 앞에 있을 때만 글자를 보인다.
    public void Show(bool on)
    {
        visible = on;
        foreach (Slot slot in slots.Values)
            slot.Label.gameObject.SetActive(on && slot.NameText.text.Length > 0);
    }

    public void SetCell(Key key, string label, bool open, string amount = "")
    {
        if (!slots.TryGetValue(key, out Slot slot))
            return;
        slot.Open = open;
        slot.NameText.text = open ? label : "";
        slot.AmountText.text = open ? amount : "";
        slot.Label.gameObject.SetActive(visible && slot.NameText.text.Length > 0);
    }

    public void Flash(Key key, bool right)
    {
        if (!slots.TryGetValue(key, out Slot slot))
            return;
        if (slot.Open)   // 뚜껑이 덮인 칸은 눌리지 않고 빨간 표시만 한다
            Press(slot);
        DOTween.Kill(slot);   // 앞서 틀린 표시가 남아 있으면 멈춘다
        if (right)
            ClearTint(slot);
        else
            TintRed(slot);
    }

    // 연달아 눌러도 매번 처음부터 다시 내려간다.
    private void Press(Slot slot)
    {
        slot.Bin.DOKill();
        slot.Bin.localPosition = slot.RestPosition;
        DOTween.Sequence().SetTarget(slot.Bin)
               .Append(slot.Bin.DOLocalMove(slot.PressedPosition, pressSeconds).SetEase(Ease.OutQuad))
               .Append(slot.Bin.DOLocalMove(slot.RestPosition, releaseSeconds).SetEase(releaseEase));
    }

    private void TintRed(Slot slot)
    {
        DOVirtual.Color(wrongColor, Color.white, wrongSeconds, color => Tint(slot, color))
                 .SetTarget(slot)
                 .OnComplete(() => ClearTint(slot));
    }

    private void Tint(Slot slot, Color color)
    {
        tintBlock.SetColor(BaseColorId, color);
        foreach (Renderer wood in slot.Wood)
            wood.SetPropertyBlock(tintBlock);
    }

    private static void ClearTint(Slot slot)
    {
        foreach (Renderer wood in slot.Wood)
            wood.SetPropertyBlock(null);
    }

    private void ShowFood(IngredientBin bin)
    {
        if (slots.TryGetValue(bin.Key, out Slot slot) && slot.Food != null)
            slot.Food.SetActive(bin.HasIngredient && bin.Remaining > 0);
    }

    // 카메라가 다가오는 동안에도, 통이 내려가는 동안에도 글자가 통에 붙어 있게 한다.
    private void LateUpdate()
    {
        if (visible)
            PlaceLabels();
    }

    private void PlaceLabels()
    {
        float canvasScale = labelRoot.lossyScale.x;
        foreach (Slot slot in slots.Values)
        {
            if (!slot.Label.gameObject.activeSelf)
                continue;
            Vector3 center = viewCamera.WorldToScreenPoint(slot.Bin.position);
            Vector3 side = viewCamera.WorldToScreenPoint(slot.Bin.position + viewCamera.transform.right * binWidth);
            slot.Label.position = new Vector3(center.x, center.y, 0f);
            slot.Label.localScale = Vector3.one * ((side.x - center.x) / canvasScale / LabelSize);
        }
    }

    private void FindParts()
    {
        var parts = new Dictionary<string, Transform>();
        foreach (Transform part in GetComponentsInChildren<Transform>())
            if (part.name.StartsWith("Bin_") || part.name.StartsWith("Lid_") || part.name.StartsWith("Food_"))
                parts[KindAndKey(part.name)] = part;

        foreach (Key key in TypingKeyLayout.AllKeys)
        {
            if (!parts.TryGetValue($"Bin_{key}", out Transform bin))
            {
                Debug.LogWarning($"[조리대] {name}: {key} 통이 모형에 없습니다.");
                continue;
            }

            var slot = new Slot { Bin = bin, RestPosition = bin.localPosition };
            slot.PressedPosition = slot.RestPosition - bin.parent.InverseTransformVector(bin.up * pressDepth);
            var wood = new List<Renderer> { bin.GetComponent<Renderer>() };
            if (parts.TryGetValue($"Lid_{key}", out Transform lid))
            {
                lid.SetParent(bin, true);   // 통과 함께 움직이게 한다
                wood.Add(lid.GetComponent<Renderer>());
            }
            if (parts.TryGetValue($"Food_{key}", out Transform food))
            {
                food.SetParent(bin, true);
                slot.Food = food.gameObject;
            }
            slot.Wood = wood.ToArray();
            CreateLabel(slot, key);
            slots[key] = slot;
        }
    }

    // "Bin_meat_Q" → "Bin_Q"
    private static string KindAndKey(string partName)
    {
        string[] words = partName.Split('_');
        return $"{words[0]}_{words[words.Length - 1]}";
    }

    // TODO(임시): legacy Text. 실제 UI 시안 때 글꼴과 모양을 정한다.
    private void CreateLabel(Slot slot, Key key)
    {
        var go = new GameObject($"Bin_{zone}_{TypingKeyLayout.Label(key)}", typeof(RectTransform));
        slot.Label = (RectTransform)go.transform;
        slot.Label.SetParent(labelRoot, false);
        slot.Label.sizeDelta = new Vector2(LabelSize, LabelSize);
        CreateText("KeyText", 30, TextAnchor.UpperLeft).text = TypingKeyLayout.Label(key);
        slot.NameText = CreateText("NameText", 19, TextAnchor.LowerCenter);
        slot.AmountText = CreateText("AmountText", 24, TextAnchor.UpperRight);
        go.SetActive(false);

        Text CreateText(string textName, int size, TextAnchor anchor)
        {
            Text text = TempUi.CreateText(slot.Label, textName, Vector2.zero, new Vector2(LabelSize - 8f, LabelSize - 4f), size, anchor);
            text.fontStyle = FontStyle.Bold;
            text.color = labelColor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.05f, 0.02f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }
    }
}

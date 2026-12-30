using System.Collections.Generic;
using System.Linq;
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

    [Tooltip("재료마다 통 속 모습. 비우면 모형에 붙은 재료(DayTest 배치)를 그대로 쓴다")]
    [SerializeField] private BinFoodLook foodLook;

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
    [Tooltip("틀린 키를 방패가 막았을 때")]
    [SerializeField] private Color blockedColor = new Color(0.35f, 0.75f, 1f);   // TODO(임시)
    [SerializeField, Min(0.01f)] private float blockedSeconds = 0.35f;           // TODO(임시)

    [Header("조리대가 주문서일 때 통의 모습 (CounterOrderView가 정해 준다)")]
    [Tooltip("치면 안 되는 통")]
    [SerializeField] private BinLook offLook = new BinLook { tint = new Color(0.24f, 0.24f, 0.24f), gray = 0.9f };      // TODO(임시)
    [Tooltip("칠 통이지만 아직 차례가 아니다")]
    [SerializeField] private BinLook laterLook = new BinLook { tint = new Color(1.05f, 1.05f, 1.05f), gray = 1f, wood = new Color(0.62f, 0.62f, 0.62f, 0.7f) };   // TODO(임시)
    [Tooltip("지금 칠 통")]
    [SerializeField] private BinLook nowLook = new BinLook { tint = new Color(1.1f, 1.1f, 1.1f) };   // TODO(임시)
    [Tooltip("잘못 넣은 통")]
    [SerializeField] private BinLook wrongLook = new BinLook { tint = Color.white, wood = new Color(1f, 0.12f, 0.06f, 0.92f), food = new Color(0.9f, 0.08f, 0.04f, 0.5f) };   // TODO(임시)
    [Tooltip("맞는 키를 누른 통이 번쩍이는 색과 시간")]
    [SerializeField] private Color rightFlash = new Color(1f, 1f, 1f, 0.75f);        // TODO(임시)
    [SerializeField, Min(0.01f)] private float rightFlashSeconds = 0.14f;            // TODO(임시)
    [Tooltip("지금 칠 통의 테두리")]
    [SerializeField] private Color nowFrameColor = new Color(1f, 0.85f, 0.2f);
    [Tooltip("키캡 그림 (흰색)")]
    [SerializeField] private Sprite keyCap;

    [Header("글자")]
    [Tooltip("키 글자와 재료 이름의 글꼴. 비우면 기본 글꼴")]
    [SerializeField] private Font font;
    [Tooltip("통 하나의 폭(m). 글자 크기를 화면에 보이는 통의 크기에 맞춘다")]
    [SerializeField, Min(0.01f)] private float binWidth = 0.21f;
    [SerializeField] private Color labelColor = Color.white;
    [Tooltip("통 위의 키 글자 크기. 기호 키는 TypingKeyLayout.LabelScale만큼 더 크게 쓴다")]
    [SerializeField, Min(1)] private int keySize = 30;

    private const float LabelSize = 120f;   // 글자를 배치하는 기준 크기. 화면의 통 크기에 맞춰 통째로 늘이고 줄인다
    private const int NameSize = 19;
    private const float MaxNameWidth = 108f;   // 재료 이름의 최대 너비 (LabelSize 기준)
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private static readonly int GrayId = Shader.PropertyToID("_Gray");
    private static readonly int PaintId = Shader.PropertyToID("_Paint");

    // 통을 어떻게 물들이나. 나무와 재료에 따로 덧칠한다 (알파가 세기)
    [System.Serializable]
    private class BinLook
    {
        public Color tint = Color.white;
        [Range(0f, 1f)] public float gray;
        public Color wood = Color.clear;
        public Color food = Color.clear;
    }
    private static readonly BinLook PlainLook = new BinLook();

    private class Slot
    {
        public Transform Bin;
        public Vector3 RestPosition;
        public Vector3 PressedPosition;
        public Quaternion RestRotation;
        public Renderer[] Wood;         // 0번은 통, 1번은 뚜껑(있으면). 틀린 키일 때 빨갛게 물들고, 스킨 재질을 입는다
        public Material[] WoodOriginal; // 모형의 원래 재질. 스킨에 재질이 없으면 이것으로 돌아간다
        public GameObject Lid;          // 닫힌 칸을 덮는다. 열린 칸에서는 숨긴다
        public GameObject Food;
        public Renderer FoodRenderer;
        public MeshFilter FoodMesh;     // foodLook을 쓸 때: 통에 든 재료에 맞춰 모양을 바꾼다
        public RectTransform Label;
        public Text KeyText;
        public BinKeyCap Cap;
        public BinLamps Lamps;
        public BinLight Light;          // 조리대가 주문서일 때 무엇을 알리나. 아니면 None
        public Color FoodTint = Color.white;
        public Text NameText;
        public Text AmountText;
        public bool Open = true;
        public GameObject Extra;        // 재료가 아닌 것(약초 소스)이 담겨 있으면 그 모습. 재료 통의 일(뚜껑, 이름)은 이 칸을 건너뛴다
        public bool Held;               // 열렸지만 아직 뚜껑을 덮어 둔 칸 (HoldLids)
    }

    private readonly Dictionary<Key, Slot> slots = new Dictionary<Key, Slot>();
    private MaterialPropertyBlock tintBlock;
    private CounterSkins skins;   // 조리대 재질과 키 소리 (기획서 4.16). 씬에 없으면 모형 그대로, 소리 없음
    private Renderer body;        // 조리대 몸통. 통·뚜껑과 함께 스킨 재질을 입는다. 두 번째 재질 칸(있으면)은 윗면 도마
    private Material[] bodyOriginal;
    private bool visible;
    private readonly HashSet<IngredientBin> watched = new HashSet<IngredientBin>();   // 이미 따라가는 통

    public ZoneType Zone => zone;
    public bool HoldLids { get; set; }   // 켜면 새로 열린 칸의 뚜껑을 바로 치우지 않고 ReleaseLid를 기다린다 (CounterLidOpener)
    public bool IsShown => body.gameObject.activeInHierarchy;

    private void Awake()
    {
        tintBlock = new MaterialPropertyBlock();
        FindParts();
        skins = CounterSkins.Active;
        if (skins != null)
        {
            skins.Changed += ApplySkin;
            ApplySkin();
        }
    }

    private void Start()
    {
        // 재료가 떨어지면 통이 비어 보인다. 직원이 쓰거나 채운 것도 따라간다.
        // 칸이 열리고 닫히면(플레이테스트 레벨) 통을 다시 찾는다.
        prepTable.GetZone(zone).BinsChanged += WatchBins;
        WatchBins();
    }

    private void WatchBins()
    {
        IngredientZone source = prepTable.GetZone(zone);
        foreach (var pair in slots)
        {
            if (pair.Value.Extra != null)
                continue;
            bool open = source.TryGetBin(pair.Key, out _);
            if (pair.Value.Lid != null)
                Cover(pair.Value, !open);   // 닫힌 칸만 뚜껑을 덮는다
            if (pair.Value.Food != null && !open)
                pair.Value.Food.SetActive(false);  // 닫힌 칸은 비어 보인다
        }
        foreach (IngredientBin bin in source.Bins)
        {
            if (watched.Add(bin))
            {
                IngredientBin watchedBin = bin;
                watchedBin.Changed += () => ShowFood(watchedBin);
            }
            ShowFood(bin);
        }
    }

    private void OnDestroy()
    {
        if (skins != null)
            skins.Changed -= ApplySkin;
        if (prepTable != null)
            prepTable.GetZone(zone).BinsChanged -= WatchBins;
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
            RefreshLabel(slot);
    }

    public void SetCell(Key key, string label, bool open, string amount = "")
    {
        if (!slots.TryGetValue(key, out Slot slot) || slot.Extra != null)
            return;
        slot.Open = open;
        slot.NameText.text = open ? label : "";
        FitName(slot.NameText);
        slot.AmountText.text = open ? amount : "";
        RefreshLabel(slot);
    }

    // 긴 이름(Honey Mustard)은 옆 통의 이름에 닿지 않게 글자를 줄인다
    private static void FitName(Text text)
    {
        text.fontSize = NameSize;
        float width = text.preferredWidth;
        if (width > MaxNameWidth)
            text.fontSize = Mathf.FloorToInt(NameSize * MaxNameWidth / width);
    }

    private void RefreshLabel(Slot slot) =>
        slot.Label.gameObject.SetActive(visible && !slot.Held && slot.NameText.text.Length > 0);

    // 칸이 닫히면 뚜껑을 덮고, 열리면 치운다. HoldLids면 덮여 있던 뚜껑을 그대로 두고 기다린다.
    private void Cover(Slot slot, bool closed)
    {
        slot.Held = !closed && HoldLids && slot.Lid.activeSelf;
        slot.Lid.SetActive(closed || slot.Held);
        RefreshLabel(slot);
    }

    // 열렸지만 아직 덮어 둔 뚜껑. 없으면 null
    public Transform HeldLid(Key key) => slots.TryGetValue(key, out Slot slot) && slot.Held ? slot.Lid.transform : null;

    public void ReleaseLid(Key key)
    {
        if (!slots.TryGetValue(key, out Slot slot) || !slot.Held)
            return;
        slot.Held = false;
        slot.Lid.SetActive(false);
        RefreshLabel(slot);
    }

    // 닫힌 칸을 열어 재료가 아닌 것을 담아 둔다 (4라운드의 약초 소스). 재료가 든 칸이면 그대로 둔다.
    public void OpenExtra(Key key, string label, GameObject look)
    {
        if (!slots.TryGetValue(key, out Slot slot) || slot.Extra != null || prepTable.GetZone(zone).TryGetBin(key, out _))
            return;
        slot.Extra = Instantiate(look, slot.Bin);
        slot.Open = true;
        slot.NameText.text = label;
        Cover(slot, false);
    }

    public void CloseExtra(Key key)
    {
        if (!slots.TryGetValue(key, out Slot slot) || slot.Extra == null)
            return;
        Destroy(slot.Extra);
        slot.Extra = null;
        slot.Open = false;
        slot.NameText.text = "";
        Cover(slot, true);
    }

    public void PressExtra(Key key)
    {
        if (slots.TryGetValue(key, out Slot slot) && slot.Extra != null)
            Press(slot);
    }

    public void Flash(Key key, bool right)
    {
        if (!slots.TryGetValue(key, out Slot slot))
            return;
        if (slot.Open)   // 뚜껑이 덮인 칸은 눌리지 않고 빨간 표시만 한다. 소리도 없다
        {
            Press(slot);
            if (skins != null)
                skins.PlayPress(right);
            if (TypingMeter.Active != null)   // 타수·정확도 (기획서 4.16). 닫힌 칸은 세지 않는다
                TypingMeter.Active.Record(right);
        }
        DOTween.Kill(slot);   // 앞서 틀린 표시가 남아 있으면 멈춘다
        if (right && slot.Light != BinLight.None)
            Flare(slot, rightFlash, rightFlashSeconds);
        else if (right)
            ClearTint(slot);
        else
            Flare(slot, wrongColor, wrongSeconds);
    }

    public void FlashBlocked(Key key)
    {
        if (!slots.TryGetValue(key, out Slot slot))
            return;
        if (slot.Open)
        {
            Press(slot);
            if (TypingMeter.Active != null)
                TypingMeter.Active.Record(false);
        }
        DOTween.Kill(slot);
        Flare(slot, blockedColor, blockedSeconds);
    }

    // 조리대가 주문서일 때 통 하나의 모습과 불. 닫힌 칸은 그대로 둔다.
    public void Light(Key key, BinSign sign)
    {
        if (!slots.TryGetValue(key, out Slot slot) || (!slot.Open && sign.Light != BinLight.None))
            return;
        slot.Lamps.Show(sign);
        if (slot.Light == sign.Light)
            return;
        slot.Light = sign.Light;
        bool plain = sign.Light == BinLight.None;
        slot.NameText.enabled = plain;   // 이름은 불과 자리가 겹치고, 색으로 이미 알 수 있다
        slot.KeyText.enabled = plain;
        slot.Cap.Show(sign.Light);
        if (!DOTween.IsTweening(slot))   // 번쩍이는 중이면 끝날 때 이 모습이 된다
            ClearTint(slot);
    }

    public void ClearLights()
    {
        foreach (Key key in slots.Keys)
            Light(key, default);
    }

    public void Confirm()
    {
        if (skins != null)
            skins.PlayConfirm();
    }

    public void Undo()
    {
        if (skins != null)
            skins.PlayUndo();
    }

    // 조리대 모형을 통째로 보이거나 숨긴다. 같은 자리에 겹친 조리대를 바꿀 때 쓴다 (CounterFlip). 도마는 그대로 둔다.
    public void SetShown(bool on) => body.transform.parent.gameObject.SetActive(on);

    // 열린 통들이 화면에서 차지하는 네모 (픽셀). 안내 화면이 비출 자리를 물어본다.
    public Rect OpenBinsOnScreen() => OnScreen(slots.Values.Where(slot => slot.Open));

    // 이 키의 통들만
    public Rect BinsOnScreen(IEnumerable<Key> keys) => OnScreen(keys.Where(slots.ContainsKey).Select(key => slots[key]));

    // 조리대 몸통이 화면에서 차지하는 네모. 가게의 손님 표시가 비켜날 자리를 물어본다 (CounterPanel).
    public Rect BodyOnScreen() => OnScreen(viewCamera, body.bounds);

    // 통이 눌려 내려가 있어도 변하지 않는, 통 한가운데가 화면에 보이는 자리 (픽셀). 조리대에 그림을 그리는 쪽이 묻는다.
    public Vector2 RestOnScreen(Key key)
    {
        Slot slot = slots[key];
        return viewCamera.WorldToScreenPoint(slot.Bin.parent.TransformPoint(slot.RestPosition));
    }

    // Shift를 누르고 있는 동안 통의 글자를 노랗게: 지금 치면 두툼하게 들어간다.
    public void ShowThick(bool on)
    {
        foreach (Slot slot in slots.Values)
            slot.KeyText.color = slot.NameText.color = on ? nowFrameColor : labelColor;
    }

    private Rect OnScreen(IEnumerable<Slot> bins)
    {
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        foreach (Slot slot in bins)
        {
            Rect rect = OnScreen(viewCamera, slot.Wood[0].bounds);
            min = Vector2.Min(min, rect.min);
            max = Vector2.Max(max, rect.max);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // 상자 하나가 그 카메라의 화면에서 차지하는 네모 (픽셀)
    public static Rect OnScreen(Camera camera, Bounds bounds)
    {
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            var side = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
            Vector2 point = camera.WorldToScreenPoint(bounds.center + Vector3.Scale(bounds.extents, side));
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // 열린 통을 가로축으로 돌린다. 0이 제자리.
    public void TurnOpenBins(float degrees)
    {
        Quaternion turn = Quaternion.AngleAxis(degrees, Vector3.right);
        foreach (Slot slot in slots.Values)
            if (slot.Open)
                slot.Bin.localRotation = turn * slot.RestRotation;
    }

    // 스킨 재질을 몸통·통·뚜껑에 입힌다. 스킨에 재질이 없으면 모형의 원래 재질.
    private void ApplySkin()
    {
        Material skinMaterial = skins.Current != null ? skins.Current.CounterMaterial : null;
        if (body != null)
            body.sharedMaterials = skinMaterial != null ? SkinnedBody(skins.Current) : bodyOriginal;
        foreach (Slot slot in slots.Values)
            for (int i = 0; i < slot.Wood.Length; i++)
                slot.Wood[i].sharedMaterial = skinMaterial == null ? slot.WoodOriginal[i]
                    : i == 0 ? skins.Current.BinMaterial : skinMaterial;
    }

    // 몸통 재질 칸: 0번은 조리대, 1번은 도마 (도마를 따로 나눈 몸통 모형만 칸이 2개다)
    private Material[] SkinnedBody(CounterSkin skin)
    {
        var materials = new Material[bodyOriginal.Length];
        for (int i = 0; i < materials.Length; i++)
            materials[i] = i == 1 ? skin.BoardMaterial : skin.CounterMaterial;
        return materials;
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

    private void Flare(Slot slot, Color from, float seconds)
    {
        Color to = slot.Light == BinLight.None ? Color.white : new Color(from.r, from.g, from.b, 0f);
        DOVirtual.Color(from, to, seconds, color => Tint(slot, color))
                 .SetTarget(slot)
                 .OnComplete(() => ClearTint(slot));
    }

    private void Tint(Slot slot, Color color)
    {
        if (slot.Light != BinLight.None)
        {
            Paint(slot, color);
            return;
        }
        tintBlock.Clear();
        tintBlock.SetColor(BaseColorId, color);
        foreach (Renderer wood in slot.Wood)
            wood.SetPropertyBlock(tintBlock);
    }

    private void ClearTint(Slot slot) => Paint(slot, Color.clear);

    private BinLook LookOf(BinLight light) => light switch
    {
        BinLight.Off => offLook,
        BinLight.Later => laterLook,
        BinLight.Now => nowLook,
        BinLight.Wrong => wrongLook,
        _ => PlainLook
    };

    // 통의 나무와 재료를 지금 모습대로 칠하고, 그 위에 번쩍임(알파가 세기)을 얹는다.
    private void Paint(Slot slot, Color flash)
    {
        BinLook look = LookOf(slot.Light);
        foreach (Renderer wood in slot.Wood)
        {
            if (slot.Light == BinLight.None)
                wood.SetPropertyBlock(null);
            else
                PaintOne(wood, look, look.tint, Over(look.wood, flash));
        }
        if (slot.FoodRenderer != null)
            PaintOne(slot.FoodRenderer, look, look.tint * slot.FoodTint, Over(look.food, flash * new Color(1f, 1f, 1f, 0.5f)));
    }

    private void PaintOne(Renderer target, BinLook look, Color tint, Color paint)
    {
        tintBlock.Clear();
        tintBlock.SetColor(BaseColorId, tint);
        tintBlock.SetFloat(GrayId, look.gray);
        tintBlock.SetColor(PaintId, paint);
        target.SetPropertyBlock(tintBlock);
    }

    // 아래 칠 위에 위 칠을 겹친 색
    private static Color Over(Color below, Color above)
    {
        float alpha = above.a + below.a * (1f - above.a);
        if (alpha <= 0f)
            return Color.clear;
        Color mixed = (above * above.a + below * (below.a * (1f - above.a))) / alpha;
        mixed.a = alpha;
        return mixed;
    }

    private void ShowFood(IngredientBin bin)
    {
        if (!slots.TryGetValue(bin.Key, out Slot slot) || slot.Food == null)
            return;
        bool show = bin.HasIngredient && bin.Remaining > 0;
        if (slot.FoodMesh != null)
        {
            BinFoodLook.Entry look = bin.HasIngredient ? foodLook.Find(bin.Ingredient) : null;
            slot.FoodMesh.sharedMesh = look?.mesh;
            show &= slot.FoodMesh.sharedMesh != null;
            if (show)
            {
                slot.FoodRenderer.sharedMaterial = foodLook.MaterialOf(look);
                slot.FoodTint = look.tint;
                if (!DOTween.IsTweening(slot))
                    ClearTint(slot);
            }
        }
        slot.Food.SetActive(show);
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
            if (part.name == "Body")
                body = part.GetComponent<Renderer>();
            else if (part.name.StartsWith("Bin_") || part.name.StartsWith("Lid_") || part.name.StartsWith("Food_"))
                parts[KindAndKey(part.name)] = part;

        if (body != null)
            bodyOriginal = body.sharedMaterials;

        // 모형에는 처음 닫힌 24칸에만 뚜껑이 있다. 어느 칸이든 닫힐 수 있게(플레이테스트 레벨),
        // 뚜껑이 없는 칸에는 다른 칸의 뚜껑을 통에 대한 같은 자리로 복사해 둔다.
        Transform templateLid = null, templateBin = null;
        foreach (Key key in TypingKeyLayout.AllKeys)
            if (parts.TryGetValue($"Lid_{key}", out templateLid) && parts.TryGetValue($"Bin_{key}", out templateBin))
                break;

        foreach (Key key in TypingKeyLayout.AllKeys)
        {
            if (!parts.TryGetValue($"Bin_{key}", out Transform bin))
            {
                Debug.LogWarning($"[조리대] {name}: {key} 통이 모형에 없습니다.");
                continue;
            }

            var slot = new Slot { Bin = bin, RestPosition = bin.localPosition, RestRotation = bin.localRotation };
            slot.PressedPosition = slot.RestPosition - bin.parent.InverseTransformVector(bin.up * pressDepth);
            var wood = new List<Renderer> { bin.GetComponent<Renderer>() };
            if (!parts.TryGetValue($"Lid_{key}", out Transform lid) && templateLid != null)
                lid = CopyLid(templateLid, templateBin, bin, key);
            if (lid != null)
            {
                lid.SetParent(bin, true);   // 통과 함께 움직이게 한다
                wood.Add(lid.GetComponent<Renderer>());
                slot.Lid = lid.gameObject;
            }
            if (parts.TryGetValue($"Food_{key}", out Transform food))
            {
                food.SetParent(bin, true);
                slot.Food = food.gameObject;
            }
            if (foodLook != null)
                UseFoodLook(slot, bin);
            slot.Wood = wood.ToArray();
            slot.WoodOriginal = System.Array.ConvertAll(slot.Wood, renderer => renderer.sharedMaterial);
            CreateLabel(slot, key);
            slots[key] = slot;
        }
    }

    // 모형에 붙은 재료 대신, 통에 든 재료에 맞는 모습을 그릴 자리를 만든다. 재료 조각의 원점은 통의 원점이다.
    private void UseFoodLook(Slot slot, Transform bin)
    {
        if (slot.Food != null)
            Destroy(slot.Food);
        var go = new GameObject("Food", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(bin, false);
        slot.FoodRenderer = go.GetComponent<MeshRenderer>();
        slot.FoodRenderer.sharedMaterial = foodLook.Material;
        slot.FoodMesh = go.GetComponent<MeshFilter>();
        slot.Food = go;
        go.SetActive(false);
    }

    // 본보기 뚜껑이 제 통에 대해 놓인 자리 그대로 다른 통 위에 놓는다.
    private static Transform CopyLid(Transform templateLid, Transform templateBin, Transform bin, Key key)
    {
        Transform copy = Instantiate(templateLid, templateLid.parent);
        copy.name = $"Lid_{key}";
        copy.SetPositionAndRotation(bin.TransformPoint(templateBin.InverseTransformPoint(templateLid.position)),
                                    bin.rotation * (Quaternion.Inverse(templateBin.rotation) * templateLid.rotation));
        return copy;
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
        float labelScale = TypingKeyLayout.LabelScale(key);
        Text keyText = CreateText("KeyText", Mathf.RoundToInt(keySize * labelScale), TextAnchor.UpperLeft);
        keyText.text = TypingKeyLayout.Label(key);
        slot.KeyText = keyText;
        keyText.alignByGeometry = labelScale > 1f;   // 기호도 통 왼쪽 위 모서리에 붙게
        slot.NameText = CreateText("NameText", NameSize, TextAnchor.LowerCenter);
        slot.AmountText = CreateText("AmountText", 24, TextAnchor.UpperRight);
        slot.Cap = new BinKeyCap(slot.Label, LabelSize, TypingKeyLayout.Label(key), labelScale, keyCap, font, nowFrameColor);
        slot.Lamps = new BinLamps(slot.Label, LabelSize, font);
        go.SetActive(false);

        Text CreateText(string textName, int size, TextAnchor anchor)
        {
            Text text = TempUi.CreateText(slot.Label, textName, Vector2.zero, new Vector2(LabelSize - 8f, LabelSize - 4f), size, anchor);
            if (font != null)
                text.font = font;
            else
                text.fontStyle = FontStyle.Bold;   // 따로 고른 글꼴(주아)은 원래 굵어서 더 굵게 하면 뭉친다
            text.color = labelColor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.05f, 0.02f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }
    }
}

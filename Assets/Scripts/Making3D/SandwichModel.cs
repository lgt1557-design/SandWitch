using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

// 3D 샌드위치 한 개의 모습. 보여 주기만 한다. 무엇이 떠 있고 쌓였는지는 Sandwich(데이터)가 정하고,
// 이 샌드위치를 놓은 곳(SandwichBoard, OvenSandwichView)이 알려 준다. (기획서 4.2 도마 위 재료 표시)
//  - 펼친 바게트: 뒤쪽이 위 빵(고기·치즈), 앞쪽이 아래 빵(야채·소스)
//  - 재료는 종류마다 다른 높이에 가만히 떠 있다가 Land()로 한꺼번에 떨어져 쌓인다. 야채 구역은 이어서 위 빵이 덮인다.
//  - 샌드위치 한 개에 모형 하나: 조리대 → 화덕 → 야채 조리대 → 포장대로 같은 모형이 날아간다. For()로 찾는다.
//  - SetToast(): 0이면 굽기 전, 1이면 다 구운 모습. 빵·고기·치즈만 구워진다.
public class SandwichModel : MonoBehaviour
{
    private enum PieceState { Floating, Landing, Landed }

    private const float RushOutPart = 0.25f;   // 서둘러 보낼 때 덮인 뒤 미끄러져 나가는 데 쓰는 시간의 비율

    private class PieceView
    {
        public IngredientData Ingredient;
        public SandwichLook.Piece Look;
        public Transform Transform;
        public MeshRenderer Renderer;
        public PieceState State;
        public int Slot;
        public int Layer = -1;   // 순서가 있는 주문: 쌓인 순서(구역마다 0부터). -1이면 종류마다 정해진 높이
    }

    public const float Length = 0.62f;      // 바게트의 길이 (모형 1배에서 m)
    private const float BiteDepth = 0.1f;   // U자 자국이 파고드는 깊이만큼 가장자리를 남긴다
    private const float FollowRate = 18f;   // 떠 있는 재료가 새 자리로 따라가는 빠르기 (재료가 늘고 줄 때만 움직인다)
    private static readonly Dictionary<Sandwich, SandwichModel> live = new Dictionary<Sandwich, SandwichModel>();
    private static readonly Dictionary<Material, Material> bitten = new Dictionary<Material, Material>();   // 재질마다 하나씩 만들어 돌려쓴다
    private static readonly int BiteAlongId = Shader.PropertyToID("_BiteAlong");
    private static readonly int BiteAcrossId = Shader.PropertyToID("_BiteAcross");
    private static readonly int BiteUpId = Shader.PropertyToID("_BiteUp");
    private static readonly int BiteEdgeId = Shader.PropertyToID("_BiteEdge");
    private static readonly int InsideColorId = Shader.PropertyToID("_InsideColor");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private SandwichLook look;
    private Sandwich sandwich;
    private float meatTop;
    private float vegTop;
    private Transform vegRoot;
    private Transform topPivot;
    private Transform topHalf;
    private readonly List<Renderer> bread = new List<Renderer>();
    private readonly List<PieceView> pieces = new List<PieceView>();
    private readonly List<PieceView> floating = new List<PieceView>();   // 넣은 순서
    private readonly List<IngredientData> wantedScratch = new List<IngredientData>();
    private MaterialPropertyBlock block;
    private float toast = -1f;
    private float burn;
    private Transform spread;   // 뿌린 약초 소스와, 덮은 뒤 흘러내린 소스. 약초가 없으면 null
    private Transform drip;

    // 지금 이 모형을 맡은 곳 (도마, 화덕). 아무도 안 맡으면 null
    public Object Holder { get; set; }
    // 옮겨지는 중이면 true. 맡은 곳은 이동이 끝날 때까지 자리를 잡지 않는다
    public bool Moving { get; private set; }

    // 덮기 전에 뿌릴 약초 소스 (4라운드). 없으면 null
    public HerbSauceLook.Sauce Sauce { get; set; }

    // 이 샌드위치의 모형. 없으면 null
    public static SandwichModel For(Sandwich sandwich) =>
        sandwich != null && live.TryGetValue(sandwich, out SandwichModel model) ? model : null;

    public static SandwichModel Create(SandwichLook look, Transform parent, Sandwich sandwich)
    {
        var root = new GameObject($"Sandwich #{sandwich.Order.Number}");
        root.transform.SetParent(parent, false);
        SandwichModel model = root.AddComponent<SandwichModel>();
        model.sandwich = sandwich;
        live[sandwich] = model;
        model.Build(look);
        return model;
    }

    private void Build(SandwichLook sandwichLook)
    {
        look = sandwichLook;
        meatTop = look.TopOf(ZoneType.Meat);
        vegTop = look.TopOf(ZoneType.Vegetable);
        block = new MaterialPropertyBlock();
        SandwichLook.BreadShape shape = look.ShapeOf(sandwich.Bread);
        bread.Add(AddMesh("BreadBottom", shape.bottom, transform, new Vector3(0f, look.VegBase, 0f)));

        vegRoot = new GameObject("Vegetables").transform;
        vegRoot.SetParent(transform, false);
        vegRoot.localPosition = new Vector3(0f, look.VegBase, 0f);

        // 위 빵은 뒤쪽 모서리를 축으로 책처럼 접힌다
        topPivot = new GameObject("TopPivot").transform;
        topPivot.SetParent(transform, false);
        topHalf = new GameObject("TopHalf").transform;
        topHalf.SetParent(topPivot, false);
        topHalf.localPosition = new Vector3(0f, 0f, -look.HalfWidth);
        bread.Add(AddMesh("BreadTop", shape.top, topHalf, Vector3.zero));
        SetFold(0f);
        SetToast(0f, 0f);
    }

    private MeshRenderer AddMesh(string name, Mesh mesh, Transform parent, Vector3 position)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer meshRenderer = part.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = look.RawMaterial;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;   // 작은 조각의 그림자는 계단처럼 깨져 보여서 드리우지 않는다
        return meshRenderer;
    }

    // ---------- 재료 ----------

    // 이미 쌓인 재료를 바로 놓는다 (앞 구역에서 쌓은 것).
    public void ShowStacked(IReadOnlyDictionary<IngredientData, int> confirmed)
    {
        foreach (KeyValuePair<IngredientData, int> pair in confirmed)
            for (int i = 0; i < pair.Value; i++)
            {
                PieceView piece = AddPiece(pair.Key);
                if (piece == null)
                    break;
                piece.State = PieceState.Landed;
            }
        Relayout(snap: true);
    }

    // 떠 있는 재료를 데이터와 맞춘다. 앞에서부터 같은 것은 두고, 달라진 뒤쪽만 빼고 넣는다 (Backspace는 맨 뒤를 뺀다).
    public void SyncFloating(IReadOnlyList<PlacedIngredient> wanted)
    {
        wantedScratch.Clear();
        foreach (PlacedIngredient placed in wanted)
            wantedScratch.Add(placed.Ingredient);
        SyncFloating(wantedScratch);
    }

    public void SyncFloating(IReadOnlyList<IngredientData> wanted)
    {
        int same = 0;
        while (same < floating.Count && same < wanted.Count && floating[same].Ingredient == wanted[same])
            same++;
        if (same == floating.Count && same == wanted.Count)
            return;
        if (IsOneLess(wanted, same))
        {
            RemovePiece(floating[same]);
            floating.RemoveAt(same);
            Relayout(snap: false);
            return;
        }

        for (int i = floating.Count - 1; i >= same; i--)
            RemovePiece(floating[i]);
        floating.RemoveRange(same, floating.Count - same);

        for (int i = same; i < wanted.Count; i++)
        {
            PieceView piece = AddPiece(wanted[i]);
            if (piece == null)
                continue;
            floating.Add(piece);
            piece.Transform.localScale = Vector3.zero;
            if (!IsSauce(piece))   // 소스는 떠 있지 않고 확정할 때 뿌려진다 (기획서 4.2)
                piece.Transform.DOScale(FullScale(piece), look.PopSeconds).SetEase(Ease.OutBack);
        }
        Relayout(snap: false);
        List<IngredientData> kinds = FloatKinds();
        for (int i = same; i < floating.Count; i++)
            floating[i].Transform.localPosition = FloatPosition(floating[i], kinds);   // 새로 뜬 것은 제자리에서 나타난다
    }

    // 가운데에서 하나만 빠졌나 (틀린 재료만 지우기). 그러면 나머지는 다시 띄우지 않는다.
    private bool IsOneLess(IReadOnlyList<IngredientData> wanted, int gone)
    {
        if (wanted.Count != floating.Count - 1)
            return false;
        for (int i = gone; i < wanted.Count; i++)
            if (floating[i + 1].Ingredient != wanted[i])
                return false;
        return true;
    }

    // Enter: 떠 있는 재료가 아래 층부터 아주 짧은 시간차로 한꺼번에 떨어진다. close면 이어서 위 빵이 덮인다.
    // confirmed: 확정된 재료. 키와 Enter가 같은 프레임에 눌려 아직 못 띄운 재료가 있으면 여기서 채운다.
    // after초 뒤에 시작한다. 끝날 때까지 걸리는 시간(초, after 포함)을 돌려준다.
    public float Land(IReadOnlyDictionary<IngredientData, int> confirmed, bool close, float after = 0f)
    {
        var late = new List<PieceView>();
        foreach (KeyValuePair<IngredientData, int> pair in confirmed)
            for (int have = pieces.Count(piece => piece.Ingredient == pair.Key); have < pair.Value; have++)
            {
                PieceView piece = AddPiece(pair.Key);
                if (piece == null)
                    break;
                floating.Add(piece);
                late.Add(piece);
            }
        Relayout(snap: false);
        List<IngredientData> kinds = FloatKinds();
        foreach (PieceView piece in late)
            piece.Transform.localPosition = FloatPosition(piece, kinds);

        // 순서가 있는 주문(1·2단계)은 누른 순서대로, 아니면 아래 층 재료부터 (기획서 4.2)
        bool ordered = sandwich != null && sandwich.Order.Shape.InOrder;
        List<PieceView> order = ordered ? InPressedOrder(floating) : floating.OrderBy(piece => piece.Look.height).ToList();
        if (ordered)
            foreach (PieceView piece in order)
                piece.Layer = pieces.Count(other => other != piece && other.Layer >= 0 && SameZone(other, piece));
        floating.Clear();
        float end = after;
        for (int i = 0; i < order.Count; i++)
        {
            PieceView piece = order[i];
            piece.State = PieceState.Landing;
            float delay = after + i * look.DropStagger;
            Transform t = piece.Transform;
            t.DOKill();
            Sequence drop = DOTween.Sequence().SetTarget(t).SetDelay(delay);
            if (IsSauce(piece))
            {
                t.localPosition = SlotPosition(piece);
                t.localScale = new Vector3(0f, 1f, 1f);
                drop.Append(t.DOScale(1f, look.DropSeconds).SetEase(Ease.OutQuad));
            }
            else
            {
                drop.Join(t.DOScale(FullScale(piece), look.DropSeconds * 0.5f));
                drop.Join(t.DOLocalMove(SlotPosition(piece), look.DropSeconds).SetEase(Ease.InQuad));
                drop.Append(t.DOScale(new Vector3(1.06f, 0.6f, 1.06f), 0.05f));
                drop.Append(t.DOScale(FullScale(piece), 0.12f).SetEase(Ease.OutBack));
            }
            drop.OnComplete(() => piece.State = PieceState.Landed);
            end = Mathf.Max(end, delay + look.DropSeconds + 0.17f);
        }

        if (close)
        {
            float closeAt = after + (order.Count > 0 ? order.Count * look.DropStagger + look.DropSeconds : 0f);
            if (Sauce != null)
            {
                float pourAt = after + order.Count * look.DropStagger;   // 재료 위에 마지막으로 뿌린다
                closeAt = pourAt + look.DropSeconds;
                Pour(pourAt, closeAt + look.FoldSeconds);
            }
            Close(closeAt);
            end = closeAt + look.FoldSeconds + look.SettleSeconds;
        }
        return end;
    }

    private PieceView AddPiece(IngredientData ingredient)
    {
        SandwichLook.Piece pieceLook = look.Find(ingredient);
        if (pieceLook == null || pieceLook.mesh == null)
        {
            Debug.LogWarning($"[샌드위치 모습] {ingredient.DisplayName}의 모형이 SandwichLook에 없습니다.");
            return null;
        }

        bool onTop = ingredient.Zone == ZoneType.Meat;
        MeshRenderer meshRenderer = AddMesh(ingredient.name, pieceLook.mesh, onTop ? topHalf : vegRoot, Vector3.zero);
        var piece = new PieceView { Ingredient = ingredient, Look = pieceLook, Transform = meshRenderer.transform, Renderer = meshRenderer };
        pieces.Add(piece);
        ApplyLook(piece);
        return piece;
    }

    private void RemovePiece(PieceView piece)
    {
        pieces.Remove(piece);
        Transform t = piece.Transform;
        t.DOKill();
        t.DOScale(0f, look.PopSeconds * 0.7f).SetEase(Ease.InBack).OnComplete(() => Destroy(t.gameObject));
        Relayout(snap: false);
    }

    // 두툼한 재료(Shift)는 위아래로 두껍게 보인다
    private Vector3 FullScale(PieceView piece) =>
        sandwich != null && sandwich.Order.Shape.IsThick(piece.Ingredient) ? new Vector3(1.05f, 1.9f, 1.05f) : Vector3.one;   // TODO(임시)

    private static bool IsSauce(PieceView piece) => piece.Ingredient.Category == IngredientCategory.Sauce;

    // 같은 재료가 몇 장인지에 따라 빵 길이를 따라 고르게 놓는다. 많으면 간격이 좁아진다.
    private void Relayout(bool snap)
    {
        foreach (IGrouping<IngredientData, PieceView> group in pieces.GroupBy(piece => piece.Ingredient))
        {
            int slot = 0;
            foreach (PieceView piece in group)
            {
                piece.Slot = slot++;
                if (snap)
                    piece.Transform.localPosition = SlotPosition(piece);
            }
        }
    }

    private Vector3 SlotPosition(PieceView piece)
    {
        int count = pieces.Count(other => other.Ingredient == piece.Ingredient);
        float spacing = count > 1 ? Mathf.Min(piece.Look.spacing, look.MaxSpan / (count - 1)) : 0f;
        float x = ((count - 1) * 0.5f - piece.Slot) * spacing;
        float wobble = (piece.Slot % 2 == 0 ? 1f : -1f) * 0.004f;   // 겹친 장이 깜빡이지 않게 살짝 엇갈린다
        float baseHeight = piece.Ingredient.Zone == ZoneType.Meat ? 0f : -look.VegBase;
        float height = piece.Layer >= 0 ? StackStart(piece) + piece.Layer * look.OrderedLayerGap : piece.Look.height;
        return new Vector3(x, baseHeight + height + Mathf.Abs(wobble) * 0.5f, piece.Look.depth + wobble);
    }

    // 떨어질 재료를 누른 순서대로. 마지막 키와 Enter가 같은 프레임이면 일부가 여기서 늦게 만들어지므로 샌드위치의 기록을 따른다.
    private List<PieceView> InPressedOrder(List<PieceView> landing)
    {
        var left = new List<PieceView>(landing);
        var result = new List<PieceView>();
        foreach (IngredientData item in sandwich.Stacked)
        {
            int index = left.FindIndex(piece => piece.Ingredient == item);
            if (index < 0)
                continue;
            result.Add(left[index]);
            left.RemoveAt(index);
        }
        result.AddRange(left);
        return result;
    }

    private static bool SameZone(PieceView a, PieceView b) => a.Ingredient.Zone == b.Ingredient.Zone;

    // 순서대로 쌓을 때 첫 장의 높이: 그 구역에 놓인 재료 중 가장 낮은 층
    private float StackStart(PieceView piece) =>
        pieces.Where(other => SameZone(other, piece)).Min(other => other.Look.height);

    // 떠 있는 재료는 종류마다 한 줄씩: 아래 층 재료일수록 낮은 줄. 같은 종류는 같은 줄에 빵 길이를 따라 놓인다.
    private List<IngredientData> FloatKinds() => floating
        .Where(piece => !IsSauce(piece))
        .Select(piece => piece.Ingredient)
        .Distinct()
        .OrderBy(ingredient => look.Find(ingredient).height)
        .ThenBy(ingredient => ingredient.name)
        .ToList();

    private Vector3 FloatPosition(PieceView piece, List<IngredientData> kinds)
    {
        Vector3 position = SlotPosition(piece);
        bool meat = piece.Ingredient.Zone == ZoneType.Meat;
        float top = meat ? meatTop : vegTop - look.VegBase;
        position.y = top + look.FloatHeight + Mathf.Max(0, kinds.IndexOf(piece.Ingredient)) * look.FloatTierGap;
        return position;
    }

    private void Update()
    {
        if (floating.Count == 0)
            return;
        List<IngredientData> kinds = FloatKinds();
        float follow = 1f - Mathf.Exp(-FollowRate * Time.deltaTime);
        foreach (PieceView piece in floating)
            if (!IsSauce(piece))
                piece.Transform.localPosition = Vector3.Lerp(piece.Transform.localPosition, FloatPosition(piece, kinds), follow);
    }

    // ---------- 약초 소스 (4라운드) ----------

    // pourAt초 뒤에 다른 소스처럼 옆으로 뿌려지고, 위 빵이 닿는 순간(shutAt)부터 윗빵 밑에서 흘러내린다.
    // 흘러내리는 시간은 덮인 빵이 눌렸다 멈추는 시간 안이라 날아가는 것을 늦추지 않는다.
    private void Pour(float pourAt, float shutAt)
    {
        spread = Instantiate(Sauce.spread, vegRoot).transform;
        spread.localScale = Vector3.zero;   // 폭만 0이면 외곽선이 가는 선으로 보인다
        spread.DOScale(1f, look.DropSeconds).SetEase(Ease.OutQuad).SetDelay(pourAt).From(new Vector3(0f, 1f, 1f), setImmediately: false);

        drip = Instantiate(Sauce.drip, transform).transform;
        drip.gameObject.SetActive(false);
        DOVirtual.Float(0f, 1f, look.SettleSeconds, Flow).SetEase(Ease.OutCubic).SetDelay(shutAt).SetTarget(this)
                 .OnComplete(() => spread.gameObject.SetActive(false));   // 이제 빵 속이라 안 보인다. 글자가 삐져나오지 않게 끈다
    }

    // 0 = 윗빵 밑에 맺힘, 1 = 다 흘러내림. 위쪽 끝은 제자리에 두고 아래로 늘어난다.
    private void Flow(float amount)
    {
        drip.gameObject.SetActive(amount > 0f);
        drip.localScale = new Vector3(1f, amount, 1f);
        drip.localPosition = new Vector3(0f, look.VegBase + look.DripTop * (1f - amount), 0f);
    }

    // ---------- 덮기 ----------

    private void Close(float delay)
    {
        float amount = 0f;
        Sequence fold = DOTween.Sequence().SetTarget(this).SetDelay(delay);
        // 천천히 들려서 빠르게 덮이고, 닿는 순간 살짝 더 눌렸다가 되돌아온다
        fold.Append(DOTween.To(() => amount, a => { amount = a; SetFold(a); }, 1f + 4f / look.ClosedAngle, look.FoldSeconds).SetEase(Ease.InQuad));
        fold.Append(DOTween.To(() => amount, a => { amount = a; SetFold(a); }, 1f, look.SettleSeconds).SetEase(Ease.OutElastic, 1.2f, 0.35f));

        // 야채가 눌렸다가 되올라와 조금 눌린 채로 멈춘다 (모형의 덮는 동작과 같은 값)
        float f = look.SettleSeconds;
        Sequence press = DOTween.Sequence().SetTarget(this).SetDelay(delay + look.FoldSeconds);
        press.Append(vegRoot.DOScale(new Vector3(1f, 0.40f, 1.15f), f * 0.2f));
        press.Append(vegRoot.DOScale(new Vector3(1f, 0.88f, 0.98f), f * 0.3f));
        press.Append(vegRoot.DOScale(new Vector3(1f, 0.66f, 1.05f), f * 0.3f));
        press.Append(vegRoot.DOScale(new Vector3(1f, 0.72f, 1.02f), f * 0.2f));
    }

    // 0 = 펼침, 1 = 덮임. 위 빵이 뒤쪽 모서리를 축으로 돈다. 두 빵을 잇는 띠는 없고 모서리끼리 조금 겹친다.
    private void SetFold(float amount)
    {
        float clamped = Mathf.Clamp01(amount);
        topPivot.localPosition = new Vector3(0f, Mathf.Lerp(look.OpenHeight, look.ClosedHeight, clamped), look.JoinOverlap - look.HalfWidth);
        topPivot.localRotation = Quaternion.Euler(Mathf.LerpUnclamped(look.OpenAngle, look.ClosedAngle, amount), 0f, 0f);
    }

    // ---------- 굽기 ----------

    // amount: 0 굽기 전 ~ 1 다 구움. burnt: 다 구운 뒤 타는 정도 0~1.
    public void SetToast(float amount, float burnt)
    {
        amount = Mathf.Clamp01(amount);
        burnt = Mathf.Clamp01(burnt);
        if (Mathf.Approximately(amount, toast) && Mathf.Approximately(burnt, burn))
            return;
        toast = amount;
        burn = burnt;
        foreach (Renderer part in bread)
            ApplyToast(part, look.RawMaterial, Color.white);
        foreach (PieceView piece in pieces)
            ApplyLook(piece);
    }

    private void ApplyLook(PieceView piece)
    {
        bool cooks = piece.Ingredient.Zone == ZoneType.Meat;
        if (cooks)
        {
            ApplyToast(piece.Renderer, RawOf(piece), piece.Look.tint);
            float spread = Mathf.Lerp(1f, piece.Look.meltSpread, Mathf.Max(toast, 0f));
            if (piece.State == PieceState.Landed)
                piece.Transform.localScale = Vector3.Scale(FullScale(piece), new Vector3(spread, 1f, spread));
        }
        else
        {
            piece.Renderer.sharedMaterial = RawOf(piece);
            block.Clear();
            block.SetColor(BaseColorId, piece.Look.tint);
            piece.Renderer.SetPropertyBlock(block);
        }
    }

    private Material RawOf(PieceView piece) => piece.Look.material != null ? piece.Look.material : look.RawMaterial;

    // 굽는 중에는 굽기 전 그림 위에 구운 그림을 점점 진하게 겹친다 (재질 두 개, 같은 모양을 두 번 그림).
    private void ApplyToast(Renderer part, Material raw, Color tint)
    {
        Color toasted = tint * look.ToastTint;
        Color burnt = Color.Lerp(toasted, toasted * look.BurntColor, burn);
        if (toast <= 0f)
            part.sharedMaterials = new[] { raw };
        else if (toast >= 1f)
            part.sharedMaterials = new[] { look.ToastedMaterial };
        else
            part.sharedMaterials = new[] { raw, look.ToastFadeMaterial };

        block.Clear();
        block.SetColor(BaseColorId, toast >= 1f ? burnt : tint);
        part.SetPropertyBlock(block, 0);
        if (toast > 0f && toast < 1f)
        {
            block.Clear();
            Color fade = toasted;
            fade.a = toast;
            block.SetColor(BaseColorId, fade);
            part.SetPropertyBlock(block, 1);
        }
    }

    // ---------- 베어 먹히기 (마녀의 손: WitchMeal) ----------

    // share: 길이의 얼마만큼 먹혔나 (0~1). outward: 입에서 먼 끝이 x가 큰 쪽이면 1, 작은 쪽이면 -1
    public void SetBites(float share, float outward)
    {
        float edge = (share - 0.5f) * Length - BiteDepth;
        foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>())
        {
            ReadLook(part);
            part.sharedMaterial = Bitten(part.sharedMaterial);   // 덜 구워져 두 장을 겹친 재료는 아래 장만 남는다
            Matrix4x4 inside = transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
            block.SetVector(BiteAlongId, inside.GetRow(0) * outward);
            block.SetVector(BiteAcrossId, inside.GetRow(2));
            block.SetVector(BiteUpId, inside.GetRow(1));
            block.SetFloat(BiteEdgeId, edge);
            Color crumb = look.CrumbColor;
            crumb.a = bread.Contains(part) ? 1f : 0f;   // 재료는 제 색이 보인다
            block.SetColor(InsideColorId, crumb);
            part.SetPropertyBlock(null, 0);
            part.SetPropertyBlock(block);
        }
    }

    // 지금 모습 그대로의 껍데기를 하나 더 만든다 (남은 것을 둘로 나눌 때). 받은 쪽이 없앤다.
    public Transform CopyLook()
    {
        Transform copy = new GameObject(name + " (나눈 것)").transform;
        copy.SetPositionAndRotation(transform.position, transform.rotation);
        copy.localScale = transform.localScale;
        foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>())
        {
            MeshRenderer twin = AddMesh(part.name, part.GetComponent<MeshFilter>().sharedMesh, copy, transform.InverseTransformPoint(part.transform.position));
            twin.transform.rotation = part.transform.rotation;
            Vector3 size = part.transform.lossyScale / transform.lossyScale.x;
            twin.transform.localScale = size;
            twin.sharedMaterials = part.sharedMaterials;
            ReadLook(part);
            twin.SetPropertyBlock(block);
        }
        return copy;
    }

    // 재질 칸에 따로 준 값이 있으면 그것을, 없으면 전체에 준 값을 읽는다
    private void ReadLook(Renderer part)
    {
        part.GetPropertyBlock(block, 0);
        if (block.isEmpty)
            part.GetPropertyBlock(block);
    }

    private Material Bitten(Material whole)
    {
        if (whole.shader == look.BittenShader)
            return whole;
        if (!bitten.TryGetValue(whole, out Material eaten) || eaten == null)
            bitten[whole] = eaten = new Material(whole) { shader = look.BittenShader };
        return eaten;
    }

    // ---------- 옮기기 (기획서 4.2) ----------

    // Enter 뒤: 빵과 재료가 slide만큼 옆으로 비키고 → 잠깐 멈췄다가 → 쌓이고(close면 덮이고) → 90도 돌며 작아지고 → target으로 날아간다.
    // slideOut이면 돌거나 날지 않고, 살짝 움츠렸다가 target까지 바닥을 미끄러진다.
    // within이 있으면 이 모든 것을 그 시간(초)에 맞춰 빠르게 한다. 재료가 많아도 같은 시간에 끝난다 (slideOut일 때).
    // 다 날아가면 delivered로 이 모형을 넘긴다. 그 뒤에도 아무도 맡지 않았으면(Holder) 사라진다.
    public void Send(Vector3 slide, IReadOnlyDictionary<IngredientData, int> confirmed, bool close, Vector3 target, System.Action<SandwichModel> delivered = null, bool slideOut = false, System.Action<SandwichModel> tookOff = null, float within = 0f)
    {
        Moving = true;
        transform.DOKill();
        float slideSeconds = slide == Vector3.zero ? 0f : look.SlideSeconds;   // 직원 도마는 비키지 않고 바로 쌓는다
        float landed = Land(confirmed, close, slideSeconds > 0f ? slideSeconds + look.SlidePauseSeconds : 0f);
        Sequence go = DOTween.Sequence().SetTarget(this);
        if (slideSeconds > 0f)
            go.Append(transform.DOMove(transform.position + slide, slideSeconds).SetEase(Ease.OutQuad));
        go.AppendInterval(Mathf.Max(0f, landed - slideSeconds));
        if (slideOut)
        {
            Vector3 from = transform.position + slide;
            go.Append(transform.DOMove(from - (target - from).normalized * look.SlideOutPullBack, look.SlideOutPullSeconds).SetEase(Ease.OutQuad));
            go.AppendCallback(() => tookOff?.Invoke(this));
            float outSeconds = within > 0f ? go.Duration() * RushOutPart / (1f - RushOutPart) : look.SlideOutSeconds;
            go.Append(transform.DOMove(target, outSeconds).SetEase(Ease.InQuad));
        }
        else
        {
            go.Append(transform.DORotateQuaternion(transform.rotation * Quaternion.Euler(0f, 90f, 0f), look.TurnSeconds).SetEase(Ease.InOutQuad));
            go.Join(transform.DOScale(look.TravelScale, look.TurnSeconds));
            go.AppendCallback(() => tookOff?.Invoke(this));
            go.Append(transform.DOJump(target, look.FlyHeight, 1, look.FlySeconds));
        }
        go.OnComplete(() =>
        {
            Moving = false;
            delivered?.Invoke(this);
            if (Holder == null)
                Vanish();
        });
        if (within > 0f)
            Hurry(go.Duration() / within);
    }

    // 보내는 움직임을 rate배로 빠르게 감는다
    private void Hurry(float rate)
    {
        SpeedUp(this);
        foreach (PieceView piece in pieces)
            SpeedUp(piece.Transform);

        void SpeedUp(object target)
        {
            foreach (Tween tween in DOTween.TweensByTarget(target) ?? new List<Tween>())
                tween.timeScale = rate;
        }
    }

    // 지금 자리(화덕 출구)에서 도마로 날아와, 도마 위에서 90도 돌며 원래 크기로 돌아온다.
    public void Arrive(Transform board)
    {
        if (!Moving && (transform.position - board.position).sqrMagnitude < 0.0001f)
        {
            transform.SetParent(board, true);   // 이미 그 자리에 있다 (겹쳐 둔 도마)
            return;
        }
        Moving = true;
        DOTween.Kill(this);
        transform.DOKill();
        transform.SetParent(board, true);
        Sequence go = DOTween.Sequence().SetTarget(this);
        go.Append(transform.DOJump(board.position, look.FlyHeight, 1, look.FlySeconds));
        go.Append(transform.DORotateQuaternion(board.rotation, look.TurnSeconds).SetEase(Ease.InOutQuad));
        go.Join(transform.DOScale(1f, look.TurnSeconds));
        go.OnComplete(() => Moving = false);
    }

    // 맡은 곳이 놓아준다. grace초 안에 아무도 맡지 않으면 사라진다 (화덕에서 나왔는데 야채 도마가 바로 받지 않을 때).
    public void Release(float grace)
    {
        Holder = null;
        DOVirtual.DelayedCall(grace, () =>
        {
            if (Holder == null && !Moving)
                Vanish();
        }).SetTarget(this);
    }

    // 줄어들며 사라진다. 이후 For()로 찾을 수 없다.
    public void Vanish()
    {
        Unregister();
        Holder = null;
        Moving = true;
        DOTween.Kill(this);
        transform.DOKill();
        transform.DOScale(0f, 0.25f).SetEase(Ease.InBack).OnComplete(() => Destroy(gameObject));
    }

    private void Unregister()
    {
        if (sandwich != null && live.TryGetValue(sandwich, out SandwichModel model) && model == this)
            live.Remove(sandwich);
    }

    public void Pop()
    {
        transform.localScale = Vector3.one * 0.6f;
        transform.DOScale(1f, 0.18f).SetEase(Ease.OutBack);
    }

    private void OnDestroy()
    {
        Unregister();
        DOTween.Kill(this);
        transform.DOKill();
        foreach (PieceView piece in pieces)
            if (piece.Transform != null)
                piece.Transform.DOKill();
        if (vegRoot != null)
            vegRoot.DOKill();
        if (spread != null)
            spread.DOKill();
    }
}

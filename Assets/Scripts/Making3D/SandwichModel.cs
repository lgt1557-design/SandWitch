using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

// 3D 샌드위치 한 개의 모습. 보여 주기만 한다. 무엇이 떠 있고 쌓였는지는 Sandwich(데이터)가 정하고,
// 이 샌드위치를 놓은 곳(SandwichBoard, OvenSandwichView)이 알려 준다. (기획서 4.2 도마 위 재료 표시)
//  - 펼친 바게트: 뒤쪽이 위 빵(고기·치즈), 앞쪽이 아래 빵(야채·소스)
//  - 재료는 키를 치자마자 빵에 놓인다. 같은 재료는 왼쪽부터 한 자리씩 채우고, 줄이 차면 윗줄로 올라간다. 에그마요와 소스는 왼쪽부터 발린다.
//    (사용자가 고름 2026-12-31, 시안 Docs/UI/맛있는샌드위치_시안.html 2번)
//  - Land(): 확정. 덜 놓인 것까지 놓고, 야채 구역은 이어서 위 빵이 덮인다.
//  - 샌드위치 한 개에 모형 하나: 조리대 → 화덕 → 야채 조리대 → 포장대로 같은 모형이 날아간다. For()로 찾는다.
//  - SetToast(): 0이면 굽기 전, 1이면 다 구운 모습. 빵·고기·치즈만 구워진다.
public class SandwichModel : MonoBehaviour
{
    private const float RushOutPart = 0.25f;   // 서둘러 보낼 때 덮인 뒤 미끄러져 나가는 데 쓰는 시간의 비율

    private class PieceView
    {
        public IngredientData Ingredient;
        public SandwichLook.Piece Look;
        public Transform Transform;
        public MeshRenderer Renderer;
        public bool Confirmed;
        public Vector3 Target;   // 놓일 자리
        public bool Whole;       // 한 몫이 빵 한 줄을 다 덮는다
        public float Half;       // 한 몫의 길이의 절반
        public float Age;        // 놓이기 시작해서 지난 시간. 다 놓였으면 음수
        public bool Still;       // 제자리에 있어서 더 움직일 것이 없다
    }

    public const float Length = 0.62f;      // 바게트의 길이 (모형 1배에서 m)
    private const float BiteDepth = 0.1f;   // U자 자국이 파고드는 깊이만큼 가장자리를 남긴다
    private const float FollowRate = 18f;   // 놓인 재료가 새 자리로 옮겨 가는 빠르기 (앞의 것을 지웠을 때만 움직인다)
    private const float FallPart = 0.6f;    // 놓이는 시간 가운데 떨어지는 데 쓰는 비율. 나머지는 눌렸다 펴진다
    private const float Overlap = 0.04f;    // 길이로 이만큼보다 적게 겹치면 위에 얹히지 않고 옆에 놓인 것으로 본다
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
    private Transform vegRoot;
    private Transform topPivot;
    private Transform topHalf;
    private readonly List<Renderer> bread = new List<Renderer>();
    private readonly List<PieceView> pieces = new List<PieceView>();
    private readonly List<PieceView> floating = new List<PieceView>();   // 아직 확정하지 않은 것. 넣은 순서
    private readonly List<IngredientData> wantedScratch = new List<IngredientData>();
    private MaterialPropertyBlock block;
    private float toast = -1f;
    private float burn;
    private float rate = 1f;    // 재료가 놓이는 빠르기. 서둘러 보낼 때 커진다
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
                piece.Confirmed = true;
            }
        Relayout(snap: true);
    }

    // 아직 확정하지 않은 재료를 데이터와 맞춘다. 앞에서부터 같은 것은 두고, 달라진 뒤쪽만 빼고 넣는다 (Backspace는 맨 뒤를 뺀다).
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
            if (piece != null)
                floating.Add(piece);
        }
        Relayout(snap: false);
    }

    // 가운데에서 하나만 빠졌나 (틀린 재료만 지우기). 그러면 나머지는 다시 놓지 않는다.
    private bool IsOneLess(IReadOnlyList<IngredientData> wanted, int gone)
    {
        if (wanted.Count != floating.Count - 1)
            return false;
        for (int i = gone; i < wanted.Count; i++)
            if (floating[i + 1].Ingredient != wanted[i])
                return false;
        return true;
    }

    // Enter: 놓인 재료를 확정한다. close면 마지막 재료가 다 놓이기를 기다려 위 빵이 덮인다.
    // confirmed: 확정된 재료. 키와 Enter가 같은 프레임에 눌려 아직 못 놓은 재료가 있으면 여기서 채운다.
    // after초 뒤에 시작한다. 끝날 때까지 걸리는 시간(초, after 포함)을 돌려준다.
    public float Land(IReadOnlyDictionary<IngredientData, int> confirmed, bool close, float after = 0f)
    {
        foreach (KeyValuePair<IngredientData, int> pair in confirmed)
            for (int have = pieces.Count(piece => piece.Ingredient == pair.Key); have < pair.Value; have++)
                if (AddPiece(pair.Key) == null)
                    break;
        Relayout(snap: false);
        foreach (PieceView piece in pieces)
            piece.Confirmed = true;
        floating.Clear();
        float landing = pieces.Where(piece => piece.Age >= 0f).Select(piece => look.DropSeconds - piece.Age).DefaultIfEmpty(0f).Max();   // 아직 놓이는 중인 것만 기다린다
        float end = Mathf.Max(after, landing);

        if (close)
        {
            float closeAt = end;
            if (Sauce != null)
            {
                closeAt += look.DropSeconds;
                Pour(end, closeAt + look.FoldSeconds);   // 재료 위에 마지막으로 뿌린다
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
        // 이 주문에서 한 번만 넣는 재료는 빵 전체에 편다. 안 그러면 모두 왼쪽 반에만 쌓인다 (사용자가 고름 2026-12-31)
        bool once = sandwich != null && sandwich.Order.AmountOf(ingredient) == 1;
        Mesh portion = look.PortionOf(pieceLook, once && !pieceLook.wholeBread);
        MeshRenderer meshRenderer = AddMesh(ingredient.name, portion, onTop ? topHalf : vegRoot, Vector3.zero);
        var piece = new PieceView { Ingredient = ingredient, Look = pieceLook, Transform = meshRenderer.transform, Renderer = meshRenderer, Half = portion.bounds.extents.x, Whole = once || pieceLook.wholeBread };
        piece.Transform.localScale = Vector3.zero;   // 자리가 정해지면 Update가 놓는다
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

    // 자리를 다시 정한다. 같은 재료는 왼쪽부터 한 자리씩, 줄이 차면 윗줄로. 높이는 바로 아래에 무엇이 있느냐로 정해진다.
    private void Relayout(bool snap)
    {
        LayOut(ZoneType.Meat);
        LayOut(ZoneType.Vegetable);
        foreach (PieceView piece in pieces)
        {
            if (snap)
                piece.Age = -1f;
            piece.Still = false;
            Move(piece, snap ? 1f : 0f);
        }
    }

    private void LayOut(ZoneType zone)
    {
        var done = new List<PieceView>();
        float top = 0f;
        foreach (PieceView piece in pieces)
        {
            if (piece.Ingredient.Zone != zone)
                continue;
            int nth = done.Count(other => other.Ingredient == piece.Ingredient);
            int row = piece.Whole ? nth : nth / look.Columns;
            float x = piece.Whole ? 0f : ((look.Columns - 1) * 0.5f - nth % look.Columns) * look.ColumnGap;   // +x가 플레이어의 왼쪽
            float below = 0f;
            foreach (PieceView other in done)
                if (Mathf.Abs(other.Target.x - x) < other.Half + piece.Half - Overlap)
                    below = Mathf.Max(below, other.Target.y + Thickness(other));
            float aside = row % 2 == 0 ? 0f : -0.012f;   // 윗줄은 조금 뒤로 물러나 아랫줄이 보인다
            piece.Target = new Vector3(x, below, piece.Look.depth + aside + (nth % 2 == 0 ? 0.002f : -0.002f));   // 겹친 장이 깜빡이지 않게 살짝 엇갈린다
            top = Mathf.Max(top, below + Thickness(piece));
            done.Add(piece);
        }
        float squeeze = Mathf.Min(1f, look.HighestOf(zone) / Mathf.Max(top, 0.001f));
        foreach (PieceView piece in done)
            piece.Target.y = piece.Target.y * squeeze + 0.001f + piece.Look.lift;
    }

    private float Thickness(PieceView piece) => piece.Look.thickness * FullScale(piece).y;

    private void Update()
    {
        float seconds = Time.deltaTime * rate;
        float follow = 1f - Mathf.Exp(-FollowRate * seconds);
        foreach (PieceView piece in pieces)
        {
            if (piece.Still)
                continue;
            if (piece.Age >= 0f)
                piece.Age += seconds;
            Move(piece, follow);
        }
    }

    // 놓이는 중이면 그만큼, 다 놓였으면 제자리로 follow만큼 다가간다.
    private void Move(PieceView piece, float follow)
    {
        Transform t = piece.Transform;
        Vector3 full = FullScale(piece);
        float done = piece.Age / look.DropSeconds;
        if (piece.Age < 0f || done >= 1f)
        {
            bool landing = piece.Age >= 0f;
            piece.Age = -1f;
            t.localPosition = landing ? piece.Target : Vector3.Lerp(t.localPosition, piece.Target, follow);
            piece.Still = (t.localPosition - piece.Target).sqrMagnitude < 1e-8f;
            if (landing || follow >= 1f)
            {
                t.localScale = full;
                ApplyLook(piece);
            }
            return;
        }

        if (piece.Look.smear)
        {
            float part = Mathf.Max(0.02f, 1f - (1f - done) * (1f - done));   // 왼쪽 끝은 제자리에 두고 오른쪽으로 늘어난다
            t.localScale = new Vector3(full.x * part, full.y, full.z);
            t.localPosition = piece.Target + new Vector3(piece.Half * (1f - part), 0f, 0f);
            return;
        }
        float fall = Mathf.Min(1f, done / FallPart);
        float press = Mathf.Sin(Mathf.PI * Mathf.Clamp01((done - FallPart) / (1f - FallPart)));
        t.localPosition = piece.Target + Vector3.up * (look.DropHeight * (1f - fall * fall));
        t.localScale = Vector3.Scale(full, new Vector3(1f + 0.08f * press, 1f - 0.4f * press, 1f + 0.08f * press));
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
            if (piece.Age < 0f)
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

    // Enter 뒤: 빵과 재료가 slide만큼 옆으로 비키고 → 잠깐 멈췄다가 → (close면 덮이고) → 90도 돌며 작아지고 → target으로 날아간다.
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

    // 보내는 움직임을 faster배로 빠르게 감는다
    private void Hurry(float faster)
    {
        rate = faster;
        SpeedUp(this);
        void SpeedUp(object target)
        {
            foreach (Tween tween in DOTween.TweensByTarget(target) ?? new List<Tween>())
                tween.timeScale = faster;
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

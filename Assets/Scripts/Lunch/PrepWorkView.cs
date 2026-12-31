using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// 재료를 손질하는 모습: 주인공의 팔과 몸, 칼, 줄어드는 덩어리, 그릇에 쌓이는 조각, 소스를 따르는 병, 섞는 그릇. 도마를 읽기만 한다.
// 동작은 시안(Docs/UI/만들기/손질느낌_동작.js)의 계산을 그대로 옮겼다. 애니메이션 파일 대신 도마의 진행으로 팔을 그때그때 놓아서 소리와 어긋나지 않는다.
// 자리는 모두 손질 자리(Board_*)에서 잰다: x 오른손 쪽, y 바닥에서, z 손질대 쪽 (m). 주인공은 모형만 옮기고 충돌체는 그대로 둔다.
public class PrepWorkView : MonoBehaviour
{
    [SerializeField] private CuttingBoard board;
    [Tooltip("주인공의 모형(Player/Hero). 뼈 이름은 손님과 같다")]
    [SerializeField] private Transform hero;
    [SerializeField] private SandwichLook sandwichLook;   // 썬 조각의 모형
    [SerializeField] private BinFoodLook foodLook;        // 덩어리의 모형과 색, 소스의 색

    [Header("모형 (Prop_PrepTools.fbx, 그릇과 병은 Prop_PrepWare.fbx)")]
    [SerializeField] private Mesh cleaver;
    [SerializeField] private Mesh knife;
    [SerializeField] private Mesh dish;
    [SerializeField] private Mesh bowl;
    [Tooltip("야채 손질대의 그릇(초록 띠). 비우면 위의 것을 함께 쓴다")]
    [SerializeField] private Mesh vegetableDish;
    [SerializeField] private Mesh vegetableBowl;
    [SerializeField] private Mesh fill;
    [Tooltip("병에서 소스의 색을 입히는 부분")]
    [SerializeField] private Mesh jar;
    [Tooltip("병에서 제 색이 있는 부분")]
    [SerializeField] private Mesh jarCap;
    [Tooltip("소스 줄기, 그리고 BinFoodLook에 제 모형이 없는 재료의 덩어리")]
    [SerializeField] private Mesh chunk;
    [Tooltip("젓는 나무 숟가락. 쥐는 곳이 원점이고 아래(-y)로 뻗는다. 비우면 손만 돈다")]
    [SerializeField] private Mesh spoon;
    [SerializeField] private Material cleaverMaterial;
    [SerializeField] private Material knifeMaterial;
    [Tooltip("흰 재질. 덩어리와 소스는 여기에 재료의 색을 입힌다")]
    [SerializeField] private Material plainMaterial;
    [Tooltip("그릇과 병의 색 그림이 있는 재질. 비우면 흰 재질에 아래의 색을 입힌다")]
    [SerializeField] private Material wareMaterial;
    [SerializeField] private Color dishColor = new Color(0.86f, 0.82f, 0.72f);
    [SerializeField] private Color spoonColor = new Color(0.62f, 0.37f, 0.18f);

    [Header("움직임")]
    [Tooltip("써는 동안 모형이 비켜서는 곳. 오른손 앞에 재료가 와야 모자가 가리지 않는다")]
    [SerializeField] private Vector2 step = new Vector2(-0.31f, 0.45f);
    [SerializeField, Min(0.01f)] private float stepSeconds = 0.18f;
    [Tooltip("팔이 짧아 상판까지 닿지 않을 때 늘이는 한도")]
    [SerializeField, Min(1f)] private float maxStretch = 1.4f;

    [Header("젓기")]   // 자세는 사용자가 "온몸으로 크게"를 고름 (시안 Docs/UI/젓기_시안.html, 2026-12-30)
    [Tooltip("치지 않을 때 저절로 도는 빠르기(도/초)")]
    [SerializeField, Min(0f)] private float idleStirSpeed = 86f;
    [Tooltip("친 만큼 따라 도는 가장 느린 빠르기(도/초). 한 번 치면 60도 돈다")]
    [SerializeField, Min(1f)] private float stirSpeed = 344f;

    private const float Line = 1.11f, Cut = 0.04f, KnifeReach = 0.25f, Palm = 0.05f;   // 도마·재료·그릇의 줄, 칼이 닿는 x, 손잡이에서 날 가운데까지, 손목에서 손바닥까지
    private const float MeatTop = 0.985f, VegetableTop = 0.935f;                       // 도마의 높이
    private const float SpoonReach = 0.3f;                                             // 숟가락의 쥐는 곳에서 소스에 닿는 머리까지
    private static readonly Vector3 DishAt = new Vector3(0.56f, 0.885f, Line);
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private class Arm
    {
        public Transform Upper, Fore, Hand;
        public Quaternion ForeStraight, HandStraight;   // 팔을 곧게 편 모양(뼈대의 처음 자세)
        public Vector3 Along;                           // 팔이 뻗은 축. 늘일 때 쓴다

        public Vector3 Reach(Vector3 target, float weight, float maxStretch)
        {
            target = Vector3.Lerp(Hand.position, target, weight);
            Fore.localRotation = Quaternion.Slerp(Fore.localRotation, ForeStraight, weight);
            Hand.localRotation = Quaternion.Slerp(Hand.localRotation, HandStraight, weight);
            Vector3 now = Hand.position - Upper.position, want = target - Upper.position;
            Upper.rotation = Quaternion.FromToRotation(now, want) * Upper.rotation;
            float stretch = Mathf.Lerp(1f, Mathf.Clamp(want.magnitude / (now.magnitude + Palm), 1f, maxStretch), weight);
            Upper.localScale = Vector3.one + Along * (stretch - 1f);
            return Hand.position + want.normalized * Palm;
        }
    }

    private Transform spine;
    private Quaternion spineStraight;
    private Arm right, left;
    private Vector3 heroScale;
    private float on;                 // 0이면 평소, 1이면 써는 자세
    private CuttingBoard last;        // 마지막으로 썬 도마, 방법, 재료, 때. 자세를 푸는 동안에도 남는다
    private PrepKind kind;
    private IngredientData item;
    private float time;
    private float stirred;            // 저은 각도. 위에서 보아 시계 방향이고 0이면 손이 왼쪽(A 쪽)에 있어 W를 치면 왼쪽 위로 간다
    private float owed;               // 쳤는데 아직 덜 돈 각도
    private int strokes;              // 여기까지 저은 횟수를 owed에 넣었다

    private readonly Dictionary<CuttingBoard, Transform> knives = new Dictionary<CuttingBoard, Transform>();
    private readonly List<MeshRenderer> slices = new List<MeshRenderer>();
    private MeshRenderer chunkPart, bowlPart, fillPart, jarPart, capPart, streamPart, spoonPart;
    private MaterialPropertyBlock block;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        heroScale = hero.localScale;
        Transform[] bones = hero.GetComponentsInChildren<Transform>(true);
        spine = Bone("Spine");
        spineStraight = spine.localRotation;
        right = NewArm("Right");
        left = NewArm("Left");
        chunkPart = Part("Chunk", chunk, plainMaterial);
        bowlPart = Ware("Bowl", bowl);
        fillPart = Part("Fill", fill, plainMaterial);
        jarPart = Part("Jar", jar, plainMaterial);
        capPart = Ware("JarCap", jarCap);
        streamPart = Part("Stream", chunk, plainMaterial);
        spoonPart = Part("Spoon", spoon, plainMaterial);
        Paint(spoonPart, spoonColor);
        for (int i = 0; i < PrepBeat.Hits(PrepKind.Vegetable).Length; i++)
            slices.Add(Part("Slice", null, plainMaterial));
        HideWork();

        Transform Bone(string boneName) => bones.First(bone => bone.name == boneName);
        Arm NewArm(string side)
        {
            var arm = new Arm { Upper = Bone(side + "Arm"), Fore = Bone(side + "ForeArm"), Hand = Bone(side + "Hand") };
            arm.ForeStraight = arm.Fore.localRotation;
            arm.HandStraight = arm.Hand.localRotation;
            Vector3 way = arm.Fore.localPosition;
            Vector3 size = new Vector3(Mathf.Abs(way.x), Mathf.Abs(way.y), Mathf.Abs(way.z));
            arm.Along = size.x > size.y && size.x > size.z ? Vector3.right : size.y > size.z ? Vector3.up : Vector3.forward;
            return arm;
        }
    }

    private void Start()
    {
        foreach (CuttingBoard desk in board.Group.OfType<CuttingBoard>())
        {
            bool isMeat = desk.Zone == ZoneType.Meat;
            knives[desk] = Part("Knife", isMeat ? cleaver : knife, isMeat ? cleaverMaterial : knifeMaterial).transform;
            Rest(desk);
            MeshRenderer plate = Ware("Dish", isMeat || vegetableDish == null ? dish : vegetableDish);
            plate.transform.SetPositionAndRotation(Spot(desk, DishAt), desk.transform.rotation);
        }
    }

    // 동작 재생기(Animator)가 뼈를 놓은 다음에 고쳐 놓는다
    private void LateUpdate()
    {
        CuttingBoard cutter = board.Cutter;
        if (cutter != null)
        {
            if (last != null && last != cutter)
                Rest(last);
            last = cutter;
            item = cutter.Current;
            kind = PrepBeat.KindOf(cutter);
            time = cutter.Progress * PrepBeat.Seconds;
            if (kind == PrepKind.Mix)
                Stir(cutter.Strokes);
        }
        if (cutter == null && on <= 0f)
            return;
        on = Mathf.MoveTowards(on, cutter != null ? 1f : 0f, Time.deltaTime / stepSeconds);
        right.Upper.localScale = left.Upper.localScale = Vector3.one;   // 재생기가 되돌려 놓지 않는 것은 여기서 되돌린다. 안 그러면 프레임마다 쌓인다
        spine.localRotation = spineStraight;
        HideWork();
        if (on <= 0f)
        {
            hero.localPosition = Vector3.zero;
            hero.localRotation = Quaternion.identity;
            hero.localScale = heroScale;
            Rest(last);
            return;
        }
        Work(Mathf.SmoothStep(0f, 1f, on));
    }

    private void Work(float weight)
    {
        Transform player = hero.parent;
        Vector3 stand = Spot(last, new Vector3(step.x, 0f, step.y));
        Vector3 place = Vector3.Lerp(player.position, stand, weight);
        place.y = player.position.y;
        Quaternion facing = player.rotation;
        float top = last.Zone == ZoneType.Meat ? MeatTop : VegetableTop;
        Vector3 grip = new Vector3(Cut - step.x, top, Line - step.y - KnifeReach);   // 써는 자세에서 칼 손잡이

        float u = 0f, gap = 0f, since = 0f;
        if (kind != PrepKind.Mix)
            Wave(out u, out gap, out since);
        float lean = 0f, squash = 0f, bend, twist = 0f, tip = 0f, yaw = 0f, pour = 0f;
        Vector3 rightHand, leftHand, spoonTip = Vector3.zero;
        if (kind == PrepKind.Meat)   // 높이 들었다가 묵직하게 내리친다
        {
            float lift = u < 0.2f ? 0f : u < 0.8f ? Mathf.SmoothStep(0f, 1f, (u - 0.2f) / 0.6f) : 1f - Mathf.Pow((u - 0.8f) / 0.2f, 2f);
            float hit = Mathf.Exp(-since * 9f);
            lean = 0.02f - 0.1f * lift + 0.05f * hit;
            bend = 0.02f - 0.12f * lift + 0.08f * hit;
            squash = -0.05f * hit;
            rightHand = grip + new Vector3(0.3f * lift, 0.1f + 0.42f * lift, -0.3f * lift);
            leftHand = grip + new Vector3(-0.32f, 0.1f, 0.1f);
            tip = -0.06f - lift;
        }
        else if (kind == PrepKind.Vegetable)   // 가볍게 네 번 썰고 칼로 그릇 쪽에 민다
        {
            float lift = Mathf.Sin(Mathf.PI * u) * Mathf.Min(1f, gap / 0.2f), push = Sweep();
            lean = 0.03f;
            bend = 0.04f + 0.03f * Mathf.Exp(-since * 22f);
            twist = 0.16f * push;
            rightHand = grip + new Vector3(0.2f * push, 0.045f + (push > 0f ? 0.02f : 0.13f * lift), 0f);
            leftHand = grip + new Vector3(-0.3f, 0.09f, 0.1f);
            tip = -0.05f - (push > 0f ? 0.05f : 0.35f * lift);
            yaw = 0.5f * push;
        }
        else if (kind == PrepKind.Mix)   // 왼손으로 그릇을 잡고, 몸을 함께 돌리며 오른손으로 크게 젓는다. 도는 방향은 키의 차례와 같다
        {
            float at = (180f - stirred) * Mathf.Deg2Rad;
            Vector3 middle = grip + new Vector3(0.04f, 0f, KnifeReach);
            float x = Mathf.Cos(at), z = Mathf.Sin(at);
            lean = 0.04f + 0.05f * z;
            bend = 0.05f + 0.07f * z;
            twist = 0.2f * x;
            squash = 0.022f * Mathf.Sin(2f * at);
            rightHand = middle + new Vector3(0.05f + 0.1f * x, 0.27f + 0.015f * z, 0.1f * z - 0.05f);
            leftHand = middle + new Vector3(-0.17f, 0.1f, -0.02f);
            spoonTip = middle + new Vector3(0.02f + 0.06f * x, 0.13f, 0.044f + 0.06f * z);
            ShowBowl(top, 0.5f);   // 숟가락의 머리가 소스 위로 보이게 가득 채우지 않는다
        }
        else   // 두 손으로 병을 들어 기울인다
        {
            float part = time % PrepBeat.Bar(kind) / PrepBeat.Bar(kind);
            pour = Mathf.SmoothStep(0f, 1f, (part - 0.06f) / 0.16f) - Mathf.SmoothStep(0f, 1f, (part - 0.5f) / 0.2f);
            bend = 0.05f * pour;
            Vector3 hold = grip + new Vector3(0.04f, 0.3f + 0.08f * pour, -0.07f);
            rightHand = hold + Vector3.right * 0.09f;
            leftHand = hold - Vector3.right * 0.09f;
            ShowPour(place + facing * hold, facing * Quaternion.Euler(pour * 1.95f * Mathf.Rad2Deg, 0f, 0f), part > 0.2f && part < 0.48f, top);
        }

        lean *= weight;
        bend *= weight;
        twist *= weight;
        squash *= weight;
        hero.SetPositionAndRotation(place, facing * Quaternion.Euler(lean * Mathf.Rad2Deg, 0f, 0f));
        hero.localScale = Vector3.Scale(heroScale, new Vector3(1f - squash * 0.6f, 1f + squash, 1f - squash * 0.6f));
        spine.rotation = Quaternion.AngleAxis(twist * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(bend * Mathf.Rad2Deg, facing * Vector3.right) * spine.rotation;
        Vector3 floor = new Vector3(place.x, 0f, place.z);
        Vector3 palm = right.Reach(floor + facing * rightHand, weight, maxStretch);
        left.Reach(floor + facing * leftHand, weight, maxStretch);
        if (kind == PrepKind.Mix)
        {
            // 팔이 짧아 손은 그릇 가장자리까지만 닿는다. 숟가락은 머리를 그릇에 맞추고 손 쪽으로 눕혀야 소매에 가리지 않는다
            Vector3 head = floor + facing * spoonTip;
            Vector3 handle = (palm - head).normalized;
            Put(spoonPart, head + handle * SpoonReach, Quaternion.FromToRotation(Vector3.up, handle) * facing, Vector3.one);
        }
        if (kind == PrepKind.Mix || kind == PrepKind.Pour)
        {
            Rest(last);
            return;
        }
        knives[last].SetPositionAndRotation(palm, facing * Quaternion.Euler(tip * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0f));
        ShowSlices(top);
    }

    // 치는 만큼 돌고, 치지 않으면 천천히 돈다. 빨리 치면 밀린 만큼 빨리 따라간다 (시안과 같은 계산)
    private void Stir(int count)
    {
        strokes = Mathf.Min(strokes, count);   // 새로 섞기 시작하면 0부터 센다
        owed += (count - strokes) * 60f;
        strokes = count;
        float turn = owed > 0f ? Mathf.Min(owed, Mathf.Max(stirSpeed, owed * 12f) * Time.deltaTime) : idleStirSpeed * Time.deltaTime;
        owed = Mathf.Max(0f, owed - turn);
        stirred = (stirred + turn) % 360f;
    }

    // 바로 앞의 칼질과 다음 칼질 사이에서 얼마나 왔는가(u), 그 사이의 길이(gap), 칼이 닿은 뒤 지난 시간(since)
    private void Wave(out float u, out float gap, out float since)
    {
        PrepBeat.Hit[] hits = PrepBeat.Hits(kind);
        float bar = PrepBeat.Bar(kind);
        float before = hits[0].Time - bar * (kind == PrepKind.Vegetable ? 0.45f : 1f), after = hits[0].Time;
        foreach (PrepBeat.Hit hit in hits)
        {
            if (hit.Time > time)
            {
                after = hit.Time;
                break;
            }
            before = hit.Time;
            after = hit.Time + bar;
        }
        gap = after - before;
        u = Mathf.Clamp01((time - before) / gap);
        since = time >= hits[0].Time ? time - before : 9f;
    }

    private float Sweep()
    {
        float u = (time % PrepBeat.Bar(PrepKind.Vegetable) - 0.5f) / 0.26f;
        return u > 0f && u < 1f ? Mathf.Sin(Mathf.PI * u) : 0f;
    }

    // 썬 조각은 도마에 서 있다가 그릇으로 옮겨 가 납작하게 쌓인다. 덩어리는 썬 만큼 짧아진다
    private void ShowSlices(float top)
    {
        bool isMeat = kind == PrepKind.Meat;
        PrepBeat.Hit[] hits = PrepBeat.Hits(kind);
        SandwichLook.Piece piece = sandwichLook.Find(item);
        float size = isMeat ? 0.2f : 0.16f;
        int cut = 0;
        for (int i = 0; i < hits.Length && time >= hits[i].Time; i++)
        {
            cut++;
            if (piece == null)
                continue;
            float leaves = isMeat ? hits[i].Time + 0.03f : hits[i].Time - 0.1f - 0.12f * hits[i].Index + 0.53f;   // 야채는 네 조각을 한꺼번에 민다
            float go = Mathf.SmoothStep(0f, 1f, (time - leaves) / 0.2f), angle = i * 2.4f, far = isMeat ? 0.05f : 0.085f;
            var from = new Vector3(Cut + 0.035f + (isMeat ? 0f : (3 - hits[i].Index) * 0.028f), top + size / 2f, Line);
            Vector3 to = DishAt + new Vector3(Mathf.Cos(angle) * far, 0.035f + (isMeat ? i * 0.03f : i / 5 * 0.022f + i % 5 * 0.004f), Mathf.Sin(angle) * far);
            Vector3 at = Vector3.Lerp(from, to, go) + Vector3.up * (Mathf.Sin(Mathf.PI * go) * 0.1f);
            Bounds bounds = piece.mesh.bounds;
            float scale = size * 1.1f / Mathf.Max(bounds.size.x, bounds.size.z);
            Quaternion turn = last.transform.rotation * Quaternion.Euler(0f, 0f, 90f * (1f - go)) * Quaternion.Euler(0f, i * 40f * go, 0f);
            MeshRenderer part = slices[i];
            part.GetComponent<MeshFilter>().sharedMesh = piece.mesh;
            part.sharedMaterial = piece.material != null ? piece.material : sandwichLook.RawMaterial;
            Paint(part, piece.tint);
            Put(part, Spot(last, at) - turn * bounds.center * scale, turn, Vector3.one * scale);
        }
        float length = 0.42f * (1f - (float)cut / hits.Length);
        if (length < 0.01f)
            return;
        ShapeChunk();
        Put(chunkPart, Spot(last, new Vector3(Cut - 0.012f, top + size / 2f, Line)), last.transform.rotation, new Vector3(length, size, size));
    }

    // 재료의 제 모형. 없으면 둥근 덩어리에 재료의 색을 입힌다
    private void ShapeChunk()
    {
        Mesh own = foodLook.ChunkMaterial != null ? foodLook.Find(item)?.chunkMesh : null;
        bool hasOwn = own != null;
        chunkPart.GetComponent<MeshFilter>().sharedMesh = hasOwn ? own : chunk;
        chunkPart.sharedMaterial = hasOwn ? foodLook.ChunkMaterial : plainMaterial;
        Paint(chunkPart, hasOwn ? Color.white : ColorOf(item));
    }

    private void ShowPour(Vector3 at, Quaternion turn, bool flows, float top)
    {
        Color color = ColorOf(item);
        ShowBowl(top, Mathf.Clamp01(time / PrepBeat.Seconds));
        Paint(jarPart, color);
        Put(jarPart, at, turn, Vector3.one);
        Put(capPart, at, turn, Vector3.one);
        if (!flows)
            return;
        Vector3 mouth = at + turn * new Vector3(0f, 0.19f, 0f);
        Paint(streamPart, color);
        Put(streamPart, mouth, Quaternion.Euler(0f, 0f, 90f), new Vector3(Mathf.Max(0.01f, mouth.y - top - 0.04f), 0.035f, 0.035f));
    }

    // 담거나 섞는 그릇. full: 재료가 찬 만큼
    private void ShowBowl(float top, float full)
    {
        var under = new Vector3(Cut + 0.04f, top, Line);
        bowlPart.GetComponent<MeshFilter>().sharedMesh = last.Zone == ZoneType.Meat || vegetableBowl == null ? bowl : vegetableBowl;
        Put(bowlPart, Spot(last, under), last.transform.rotation, Vector3.one);
        Paint(fillPart, ColorOf(item));
        Put(fillPart, Spot(last, under + Vector3.up * (0.035f + 0.05f * full)), last.transform.rotation, new Vector3(0.88f + 0.2f * full, 1f, 0.88f + 0.2f * full));
    }

    // 쓰지 않는 칼은 도마의 왼쪽에 눕혀 둔다
    private void Rest(CuttingBoard desk) =>
        knives[desk].SetPositionAndRotation(Spot(desk, new Vector3(-0.4f, (desk.Zone == ZoneType.Meat ? MeatTop : VegetableTop) + 0.015f, Line - 0.1f)),
                                            desk.transform.rotation * Quaternion.Euler(0f, 0f, 90f));

    private void HideWork()
    {
        chunkPart.enabled = bowlPart.enabled = fillPart.enabled = jarPart.enabled = capPart.enabled = streamPart.enabled = spoonPart.enabled = false;
        foreach (MeshRenderer slice in slices)
            slice.enabled = false;
    }

    private Color ColorOf(IngredientData ingredient) => foodLook.Find(ingredient)?.chunkColor ?? Color.white;

    private static Vector3 Spot(CuttingBoard desk, Vector3 at)
    {
        Vector3 spot = desk.transform.position + desk.transform.rotation * at;
        spot.y = at.y;
        return spot;
    }

    private static void Put(MeshRenderer part, Vector3 position, Quaternion turn, Vector3 scale)
    {
        part.enabled = true;
        part.transform.SetPositionAndRotation(position, turn);
        part.transform.localScale = scale;
    }

    private void Paint(MeshRenderer part, Color color)
    {
        block.SetColor(BaseColorId, color);
        part.SetPropertyBlock(block);
    }

    // 그릇과 병처럼 제 색 그림이 있는 것
    private MeshRenderer Ware(string partName, Mesh mesh)
    {
        bool isPainted = wareMaterial != null;
        MeshRenderer part = Part(partName, mesh, isPainted ? wareMaterial : plainMaterial);
        Paint(part, isPainted ? Color.white : dishColor);
        return part;
    }

    private MeshRenderer Part(string partName, Mesh mesh, Material material)
    {
        var made = new GameObject(partName);
        made.transform.SetParent(transform, false);
        made.AddComponent<MeshFilter>().sharedMesh = mesh;
        var part = made.AddComponent<MeshRenderer>();
        part.sharedMaterial = material;
        part.shadowCastingMode = ShadowCastingMode.Off;   // 작은 조각의 그림자는 계단처럼 깨져 보인다
        return part;
    }
}

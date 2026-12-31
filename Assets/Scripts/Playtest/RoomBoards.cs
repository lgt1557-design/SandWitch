using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 목조 방이 숲으로 걷히는 모습. 벽돌처럼 쌓인 벽 널빤지가 위에서부터 하나씩 떨어지고, 마지막에 남은 것이 와르르 무너진다. (스테이지 기획서 8장 "장소의 흐름")
// 지붕과 뒤쪽(플레이어 쪽) 벽은 마지막에만 무너진다. 그중 마녀보다 앞에 있던 것은 화면 밖에서 그냥 사라진다.
// 떨어진 것은 바닥에 닿자마자 먼지와 나뭇조각을 내며 사라진다.
// 보여 주기만 한다. 얼마나 떨어질지는 StagePlace가 알려 준다. 방 모델(Env_Room)의 맨 위 오브젝트에 붙인다. 성의 연회장(Env_Castle)도 이것으로 무너진다.
public class RoomBoards : MonoBehaviour
{
    [Header("하나씩 떨어지기")]
    [Tooltip("무너지기 직전까지 떨어지는 벽 널빤지의 비율 (0~1). 들보 위의 널빤지는 들보가 받치고 있어 마지막까지 남는다")]
    [SerializeField, Range(0f, 1f)] private float dropShare = 0.6f;          // TODO(임시)
    [Tooltip("게이지가 한 번에 올라도 이 간격으로 하나씩 떨어진다(초)")]
    [SerializeField, Min(0.01f)] private float dropEvery = 0.25f;            // TODO(임시)
    [Tooltip("떨어지기 전에 덜컹거리는 시간(초)")]
    [SerializeField, Min(0f)] private float rattleSeconds = 0.3f;            // TODO(임시)
    [SerializeField, Min(0f)] private float rattleAngle = 1.5f;
    [SerializeField, Min(0f)] private float gravity = 7f;                    // TODO(임시)
    [Tooltip("이보다 높은 널빤지는 들보 위에 있다 (모형에서 m)")]
    [SerializeField, Min(0f)] private float beamHeight = 2.3f;

    [Header("와르르 무너지기")]
    [SerializeField, Min(0f)] private float collapseGravity = 13f;           // TODO(임시)
    [Tooltip("조각마다 이 안에서 제각각 무너지기 시작한다(초)")]
    [SerializeField, Min(0f)] private float collapseSpread = 0.3f;           // TODO(임시)
    [Tooltip("마룻바닥은 위에서 떨어진 것을 받은 뒤 이만큼 늦게 꺼진다(초)")]
    [SerializeField, Min(0f)] private float floorDelay = 0.7f;               // TODO(임시)
    [Tooltip("지붕과 뒤쪽에서 카메라로부터 이 거리 안에 걸친 조각은 무너질 때 바로 없앤다 (모형에서 m). 마녀에게 다가간 카메라 앞으로 떨어져 얼굴을 가리지 않게")]
    [SerializeField, Min(0f)] private float clearWithin = 5.6f;
    [Tooltip("무너질 때 함께 터지는 잎과 먼지")]
    [SerializeField] private ParticleSystem[] burst = new ParticleSystem[0];

    [Header("바닥에 닿을 때")]
    [SerializeField] private ParticleSystem landDust;
    [SerializeField, Min(0)] private int landDustCount = 5;
    [SerializeField] private ParticleSystem landChips;
    [SerializeField, Min(0)] private int landChipCount = 5;

    private const float Touching = 0.03f;      // 위아래로 이만큼 안이면 얹힌 것이다 (m)
    private const float FloorSink = 0.35f;     // 마루가 이만큼 꺼지면 땅에 묻힌다 (m)
    private const float ToppleAngle = 75f;     // 기둥과 문은 이만큼 넘어지면 바닥에 닿은 것으로 친다

    private enum Kind { Board, Standing, Floor }   // 벽 널빤지와 들보, 서 있는 기둥과 문, 마루
    private enum Move { Still, Dropping, Collapsing }

    private class Piece
    {
        public Transform Body;
        public Renderer Look;
        public Kind Kind;
        public Vector3 HomePosition;
        public Quaternion HomeRotation;
        public Bounds Home;       // 처음 자리에서 차지하는 곳 (월드)
        public Vector3 In;        // 방 안쪽. 지붕은 마녀 뒤로 떨어지게 뒷벽 쪽
        public bool Clears;       // 마녀 앞에 있어 무너질 때 바로 없앤다
        public Move Move;
        public float Age;         // 움직이기 시작한 뒤 지난 시간. 음수면 아직 기다린다
        public Vector3 Velocity;
        public Vector3 Spin;      // 1초에 도는 각도
        public float Toppled;     // 넘어진 각도 (기둥과 문)
    }

    private readonly List<Piece> pieces = new List<Piece>();
    private readonly List<Piece> dropOrder = new List<Piece>();   // 벽 널빤지가 떨어지는 차례
    private System.Random random;
    private int wanted;       // 지금까지 떨어져 있어야 하는 수
    private int dropped;
    private float nextDrop;   // 다음 것이 떨어질 수 있을 때까지(초)

    public bool Opened => dropped > 0;   // 하나라도 떨어져 바깥이 보인다
    public event Action BoardLanded;     // 하나씩 떨어지던 널빤지가 바닥에 닿았다. 소리는 ForestSounds가 낸다
    public event Action Collapsed;       // 방이 무너지기 시작했다

    private float FloorY => transform.position.y;   // 방의 원점이 바닥 높이다

    private void Awake()
    {
        random = new System.Random(7);   // 판마다 같은 차례로 떨어진다
        float clearLine = transform.TransformPoint(Vector3.back * clearWithin).z;
        foreach (Transform body in transform)
        {
            string part = body.name;
            var look = body.GetComponent<Renderer>();
            bool roof = part.Contains("Roof");
            pieces.Add(new Piece
            {
                Body = body,
                Look = look,
                Kind = part.Contains("Floor") ? Kind.Floor : part.Contains("Post") || part.Contains("Door") ? Kind.Standing : Kind.Board,
                HomePosition = body.localPosition,
                HomeRotation = body.localRotation,
                Home = look.bounds,
                // 게임 카메라는 -z를 보고 서서 화면 왼쪽이 +x다
                In = part.Contains("WallLeft") ? Vector3.left : part.Contains("WallRight") ? Vector3.right : roof ? Vector3.back : Vector3.forward,
                Clears = (roof || part.Contains("Rear")) && look.bounds.max.z > clearLine
            });
        }
        PlanDrops();
    }

    // 벽돌처럼 쌓였으니 위에 얹힌 것이 모두 떨어진 널빤지만 떨어질 수 있다. 그 가운데서 아무거나 고른다.
    private void PlanDrops()
    {
        float beam = transform.TransformPoint(Vector3.up * beamHeight).y;
        List<Piece> left = pieces.Where(piece => piece.Body.name.Contains("Wall") && piece.Home.center.y < beam).ToList();
        while (left.Count > 0)
        {
            List<Piece> free = left.Where(piece => !left.Any(other => RestsOn(other, piece))).ToList();
            Piece next = free[random.Next(free.Count)];
            dropOrder.Add(next);
            left.Remove(next);
        }
    }

    private static bool RestsOn(Piece upper, Piece lower) =>
        upper != lower && upper.In == lower.In && upper.Home.center.y > lower.Home.center.y
        && upper.Home.min.y - lower.Home.max.y < Touching
        && Overlap(upper.Home.min.x, upper.Home.max.x, lower.Home.min.x, lower.Home.max.x)
        && Overlap(upper.Home.min.z, upper.Home.max.z, lower.Home.min.z, lower.Home.max.z);

    private static bool Overlap(float a0, float a1, float b0, float b1) => Mathf.Min(a1, b1) - Mathf.Max(a0, b0) > 0.02f;

    // 온전한 방으로 되돌린다.
    public void Restore()
    {
        gameObject.SetActive(true);
        wanted = dropped = 0;
        nextDrop = 0f;
        foreach (Piece piece in pieces)
        {
            piece.Move = Move.Still;
            piece.Toppled = 0f;
            piece.Body.localPosition = piece.HomePosition;
            piece.Body.localRotation = piece.HomeRotation;
            piece.Body.gameObject.SetActive(true);
        }
    }

    // amount: 숲이 얼마나 드러났나 (0~1). 줄어들어도 떨어진 것은 돌아오지 않는다.
    public void Show(float amount) =>
        wanted = Mathf.Max(wanted, Mathf.CeilToInt(amount * dropShare * dropOrder.Count));

    // 남은 것이 한꺼번에 와르르 무너진다.
    public void Collapse()
    {
        wanted = dropped;
        foreach (Piece piece in pieces)
        {
            if (!piece.Body.gameObject.activeSelf || piece.Move == Move.Dropping && piece.Age > rattleSeconds)
                continue;   // 이미 떨어지는 것은 마저 떨어진다
            if (piece.Clears)
            {
                piece.Body.gameObject.SetActive(false);
                continue;
            }
            piece.Move = Move.Collapsing;
            piece.Age = -(piece.Kind == Kind.Floor ? floorDelay : 0f) - Range(0f, collapseSpread);
            if (piece.Kind == Kind.Board)
            {
                piece.Velocity = piece.In * Range(0.5f, 1.8f) + Vector3.up * Range(0f, 1.4f) + Vector3.right * Range(-0.5f, 0.5f);
                piece.Spin = new Vector3(Range(-160f, 160f), Range(-60f, 60f), Range(-160f, 160f));
            }
            else
            {
                piece.Velocity = Vector3.zero;
                piece.Spin = Vector3.forward * (random.Next(2) == 0 ? -1f : 1f);   // 화면에서 왼쪽이나 오른쪽으로 넘어진다
            }
        }
        foreach (ParticleSystem effect in burst)
            effect.Play();
        Collapsed?.Invoke();
    }

    private void Update()
    {
        nextDrop -= Time.deltaTime;
        if (dropped < wanted && nextDrop <= 0f)
        {
            Drop(dropOrder[dropped++]);
            nextDrop = dropEvery;
        }

        bool anyLeft = false;
        foreach (Piece piece in pieces)
        {
            if (piece.Move != Move.Still && piece.Body.gameObject.activeSelf)
                Step(piece, Time.deltaTime);
            anyLeft |= piece.Body.gameObject.activeSelf;
        }
        if (!anyLeft)
            gameObject.SetActive(false);
    }

    private void Drop(Piece piece)
    {
        piece.Move = Move.Dropping;
        piece.Age = 0f;
        piece.Velocity = piece.In * Range(0.7f, 1.2f);   // 바깥으로 떨어지면 남은 벽에 가려 안 보인다
        // 한쪽 끝이 먼저 처지며 벽에서 떨어진다
        float side = random.Next(2) == 0 ? -1f : 1f;
        piece.Spin = piece.In * (side * Range(35f, 80f)) + Vector3.Cross(Vector3.up, piece.In) * Range(20f, 60f);
    }

    private void Step(Piece piece, float delta)
    {
        piece.Age += delta;
        if (piece.Age < 0f)
            return;
        if (piece.Move == Move.Dropping && piece.Age < rattleSeconds)
        {
            piece.Body.localRotation = Quaternion.AngleAxis(Mathf.Sin(piece.Age * 55f) * rattleAngle, piece.In) * piece.HomeRotation;
            return;
        }
        if (piece.Move == Move.Collapsing && piece.Kind == Kind.Standing)
        {
            // 아래 끝을 축으로 점점 빨리 넘어진다
            float turn = piece.Age * 420f * delta;
            piece.Toppled += turn;
            piece.Body.RotateAround(new Vector3(piece.Home.center.x, FloorY, piece.Home.center.z), piece.Spin, turn);
            if (piece.Toppled >= ToppleAngle)
                Land(piece);
            return;
        }

        piece.Velocity += Vector3.down * ((piece.Move == Move.Collapsing ? collapseGravity : gravity) * delta);
        piece.Body.position += piece.Velocity * delta;
        if (piece.Kind == Kind.Floor)
        {
            if (piece.Home.max.y - FloorSink > piece.Look.bounds.max.y)
                piece.Body.gameObject.SetActive(false);
            return;
        }
        piece.Body.Rotate(piece.Spin * delta, Space.World);
        if (piece.Velocity.y < 0f && piece.Look.bounds.min.y <= FloorY)
            Land(piece);
    }

    // 바닥에 닿자마자 먼지와 나뭇조각을 내며 사라진다.
    private void Land(Piece piece)
    {
        Bounds at = piece.Look.bounds;
        piece.Body.gameObject.SetActive(false);
        Puff(landDust, landDustCount, at);
        Puff(landChips, landChipCount, at);
        if (piece.Move == Move.Dropping)
            BoardLanded?.Invoke();
    }

    // 닿은 널빤지의 길이만큼 퍼지게 뿌린다
    private void Puff(ParticleSystem effect, int count, Bounds at)
    {
        for (int i = 0; i < count; i++)
        {
            var place = new Vector3(Range(at.min.x, at.max.x), FloorY + 0.05f, Range(at.min.z, at.max.z));
            effect.Emit(new ParticleSystem.EmitParams { position = place, applyShapeToPosition = true }, 1);
        }
    }

    private float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
}

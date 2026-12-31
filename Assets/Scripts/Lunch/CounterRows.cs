using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게의 조리대가 재료를 따라 한 줄(3칸)씩 넓어진다: 9칸에서 시작해 12, 15, 18칸. 보여 주기만 한다. (Docs/조리대와_메뉴_계획.md)
// 몸통은 한 모형을 자른 조각들(왼쪽 9칸, 한 줄씩, 계단 모양의 오른쪽 끝)이다. 열린 줄까지의 조각과 끝을 한 메시로 이어 붙여 "Body"에 끼운다. 그래서 몸통은 언제나 하나다.
// 고기와 야채 조리대는 같은 자리에서 뒤집히므로 너비가 늘 같다. 안 열린 줄의 통과 뚜껑은 그리지 않고, 열린 줄 안의 안 열린 칸은 전처럼 뚜껑이 덮는다.
// 넓어지면 빵과 카메라가 새 가운데로 간다. 조리대를 떠나 있으면 바로, 서 있으면 미끄러지듯이. 왼쪽 끝 Q의 자리는 그대로다.
[RequireComponent(typeof(CounterPanel))]
public class CounterRows : MonoBehaviour
{
    private const int FirstColumns = 3;   // Start 조각에 든 줄

    [SerializeField] private LunchRun run;
    [SerializeField] private Camera view;

    [Header("같은 자리에 겹친 조리대들. 셋의 차례가 같다")]
    [SerializeField] private CounterKeyGrid[] counters = System.Array.Empty<CounterKeyGrid>();
    [SerializeField] private MeshFilter[] bodies = System.Array.Empty<MeshFilter>();
    [Tooltip("빵이 놓이는 자리")]
    [SerializeField] private Transform[] boards = System.Array.Empty<Transform>();

    [Header("조각 (Prop_CounterRows). 메뉴가 채운다")]
    [SerializeField] private Mesh start;
    [Tooltip("넷째 줄부터 차례대로")]
    [SerializeField] private Mesh[] rows = System.Array.Empty<Mesh>();
    [Tooltip("계단 모양의 오른쪽 끝. 9칸일 때의 자리에 만들어 두었다")]
    [SerializeField] private Mesh end;

    [Header("자리 (모형과 같은 값, m)")]
    [Tooltip("옆 칸까지의 거리")]
    [SerializeField, Min(0f)] private float columnGap = 0.2225f;
    [Tooltip("9칸일 때 빵의 x. 조리대 안에서의 자리")]
    [SerializeField] private float firstBoardX = 0.918f;

    [Header("화면에서 차지하는 너비 (화면의 너비가 1)")]
    [SerializeField, Range(0.1f, 1f)] private float firstWidth = 0.21f;     // TODO(임시): 9칸
    [SerializeField, Range(0f, 0.2f)] private float widthPerRow = 0.05f;    // TODO(임시)

    [Tooltip("조리대에 서 있을 때 한 줄이 늘어나는 만큼 옮겨 가는 시간(초). 키는 기다리지 않는다")]
    [SerializeField, Min(0.01f)] private float glideSeconds = 0.3f;         // TODO(임시)

    private readonly Dictionary<int, Mesh> shapes = new Dictionary<int, Mesh>();          // 줄의 수마다 이어 붙인 몸통
    private readonly List<(Renderer part, int column)> parts = new List<(Renderer, int)>();   // 통과 뚜껑
    private OpenGoods seen;
    private CounterPanel panel;   // 같은 물체에 있다

    public int Columns { get; private set; }                                              // 지금 보이는 한 줄의 칸 수 (3~6)
    public float ScreenWidth => firstWidth + widthPerRow * (Columns - FirstColumns);      // CounterPanel의 너비로 알맞은 값

    private void Awake() => panel = GetComponent<CounterPanel>();

    // 통과 뚜껑은 CounterKeyGrid가 Awake에서 다 갖춘 뒤에 찾는다
    private void Start()
    {
        foreach (CounterKeyGrid counter in counters)
            foreach (Renderer part in counter.GetComponentsInChildren<Renderer>(true))
                if (part.name.StartsWith("Bin_") || part.name.StartsWith("Lid_"))
                    parts.Add((part, ColumnOf(part.name.Split('_').Last())));
        Look();
    }

    private void OnDestroy()
    {
        foreach (Mesh shape in shapes.Values)
            Destroy(shape);
    }

    private void Update()
    {
        Look();
        if (Columns > 0)
            Place(run.AtCounter ? columnGap / 2f / glideSeconds * Time.deltaTime : float.PositiveInfinity);
    }

    // 새 재료가 나왔으면 줄의 수를 다시 센다
    private void Look()
    {
        if (run.Open == null || run.Open == seen)
            return;
        seen = run.Open;
        PlaytestLevel level = run.Rules.Level;
        IReadOnlyList<Key> keys = level.Keys;
        int last = new[] { level.MeatBins, level.VegetableBins }
            .SelectMany(bins => bins.Select((item, i) => seen.Has(item) ? ColumnOf(keys[i].ToString()) : -1))
            .DefaultIfEmpty(-1).Max();
        int columns = Mathf.Clamp(last + 1, FirstColumns, FirstColumns + rows.Length);
        if (columns == Columns)
            return;
        bool first = Columns == 0;
        Columns = columns;
        Mesh shape = ShapeOf(columns);
        foreach (MeshFilter body in bodies)
            body.sharedMesh = shape;
        foreach ((Renderer part, int column) in parts)
            part.enabled = column < columns;
        if (first)
            Place(float.PositiveInfinity);
    }

    // 빵을 가운데로 옮기고 카메라를 나란히 세운다
    private void Place(float step)
    {
        float x = firstBoardX - columnGap / 2f * (Columns - FirstColumns);   // 치는 사람의 오른쪽이 -x다
        foreach (Transform board in boards)
        {
            Vector3 at = board.localPosition;
            if (at.x != x)
                board.localPosition = new Vector3(Mathf.MoveTowards(at.x, x, step), at.y, at.z);
        }
        Vector3 eye = view.transform.position;
        if (eye.x != boards[0].position.x)
            view.transform.position = new Vector3(boards[0].position.x, eye.y, eye.z);
        // 아직 옮겨 가는 동안에는 오른쪽 끝이 잘리지 않게 그만큼 더 넓게 보인다. 화면의 너비는 가운데에서 양쪽으로 늘어나 두 배
        float left = Mathf.Abs(boards[0].localPosition.x - x) / columnGap;
        panel.Width = ScreenWidth + 2f * left * widthPerRow;
    }

    private Mesh ShapeOf(int columns)
    {
        if (shapes.TryGetValue(columns, out Mesh shape))
            return shape;
        int more = columns - FirstColumns;
        CombineInstance[] pieces = rows.Take(more).Prepend(start)
            .Select(piece => new CombineInstance { mesh = piece, transform = Matrix4x4.identity })
            .Append(new CombineInstance { mesh = end, transform = Matrix4x4.Translate(Vector3.left * (columnGap * more)) }).ToArray();
        shape = new Mesh { name = $"Counter_{columns * 3}", hideFlags = HideFlags.DontSave };
        shape.CombineMeshes(pieces);
        return shapes[columns] = shape;
    }

    // 부품 이름 끝의 키가 왼쪽에서 몇째인가. 키가 아니면 -1
    private static int ColumnOf(string key)
    {
        foreach (Key[] row in TypingKeyLayout.Rows)
        {
            int at = System.Array.FindIndex(row, each => each.ToString() == key);
            if (at >= 0)
                return at;
        }
        return -1;
    }
}

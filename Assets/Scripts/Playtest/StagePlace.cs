using UnityEngine;

// 1스테이지의 장소: 목조 방에서 숲으로. 어디까지 숲이 됐는지를 여기서 정하고, 방·넝쿨·숲을 그에 맞게 보여 준다. (스테이지 기획서 8장 "장소의 흐름")
//  - 제목 화면(설정창과 감사 인사까지): 숲
//  - 튜토리얼: 목조 방과 나무 조리대
//  - 1라운드: 게이지가 오르면 조리대에 넝쿨이 자란다. 게이지가 내려가도 그대로이고, 지면 방부터 다시
//    넝쿨이 다 자라면 방의 벽 널빤지가 하나씩 떨어져 숲이 드러나고, 깨는 순간 남은 것이 와르르 무너진다 (RoomBoards)
//  - 2라운드부터: 다 자란 넝쿨과 숲
// 영주의 성에서는 때가 다르다: 1~3라운드는 넝쿨 없는 연회장, 3라운드를 깨는 순간(경주하는 라운드의 앞) 벽이 한꺼번에 무너지고 4라운드는 성의 정원(숲)이다. (가게_초안.md 9장 "성의 규칙")
// 소리(ForestSounds)도 여기의 CounterIsForest를 읽는다.
public class StagePlace : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;

    [Header("조리대")]
    [SerializeField] private Renderer vines;
    [Tooltip("1라운드에서 게이지가 이만큼 오르면 넝쿨이 자라기 시작한다 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float counterStartAt = 0.5f;
    [Tooltip("1라운드에서 게이지가 이만큼 오르면 조리대가 숲이 된다 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float counterDoneAt = 0.75f;
    [Tooltip("샌드위치를 먹여 게이지가 한 번에 올라도 넝쿨은 천천히 따라 자란다: 처음부터 끝까지 자라는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float growSeconds = 5f;   // TODO(임시)

    [Header("풍경")]
    [SerializeField] private RoomBoards room;
    [Tooltip("숲의 햇살과 떨어지는 잎. 벽이 열리기 전에는 방 안에 비치지 않게 끈다. 숲은 방에 완전히 가려지므로 늘 켜 둔다(타이핑 중에 켜면 화면이 끊긴다)")]
    [SerializeField] private GameObject forestAir;

    [Header("영주의 성")]
    [Tooltip("연회장과 의자를 담은 묶음. 성에 갔을 때만 켠다. 의자는 벽이 무너져도 남는다")]
    [SerializeField] private GameObject castle;
    [Tooltip("목조 방 대신 보이고 무너지는 연회장. 비우면 성에서도 숲의 방이다")]
    [SerializeField] private RoomBoards hall;

    private static readonly int GrowId = Shader.PropertyToID("_Grow");

    private MaterialPropertyBlock block;
    private WitchHunger seenWitch;   // 라운드마다 새로 생긴다: 바뀌면 새 라운드
    private bool wasForest;
    private bool wasTitle;
    private bool inCastle;

    public float Growth { get; private set; }   // 지금 보이는 넝쿨이 자란 정도 (0~1)

    // 조리대가 숲이 된 정도 (0~1). 제목 화면이 아닌데 마녀가 없는 때(튜토리얼)는 목조 방이다
    public float CounterTarget =>
        inCastle ? (SceneryIsForest ? 1f : 0f) :
        run.AtTitle ? 1f : run.Witch == null ? 0f : run.StartsInForest ? 1f : Mathf.InverseLerp(counterStartAt, counterDoneAt, run.Witch.Peak);
    public bool CounterIsForest => CounterTarget >= 1f;
    // 1라운드에서 풍경이 숲으로 드러난 정도 (0~1): 조리대가 다 된 뒤부터 가득 찰 때까지
    private float SceneryTarget => inCastle || run.Witch == null ? 0f : Mathf.InverseLerp(counterDoneAt, 1f, run.Witch.Peak);
    public bool SceneryIsForest => inCastle ? GardenIsOpen : run.AtTitle || run.Witch != null && (run.StartsInForest || run.Witch.Result == FeedResult.Full);
    // 성: 경주하는 라운드이거나, 바로 앞 라운드를 깼다
    private bool GardenIsOpen => run.Witch != null && (run.Round.Race || run.Witch.Result == FeedResult.Full && run.NextRound != null && run.NextRound.Race);
    public bool IsHall => inCastle && !SceneryIsForest;   // 벽이 무너지기 전의 연회장이다. 숲의 바람이 불지 않는다
    public RoomBoards Hall => hall;                       // 소리(ForestSounds)가 무너지는 때를 듣는다. 없으면 null

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        inCastle = hall != null && CastleVisit.IsUnderway;
        if (!inCastle)
            return;
        room.gameObject.SetActive(false);
        castle.SetActive(true);
        room = hall;   // 이제부터 되돌리고 무너뜨리는 방은 연회장이다
    }

    private void Update()
    {
        bool newRound = run.Witch != seenWitch || run.AtTitle != wasTitle;
        seenWitch = run.Witch;
        wasTitle = run.AtTitle;
        // 새 라운드와 제목 화면은 처음부터 제 모습이고, 라운드 안에서만 천천히 자란다
        Growth = newRound ? CounterTarget : Mathf.MoveTowards(Growth, CounterTarget, Time.deltaTime / growSeconds);

        // 바다 같은 다른 스킨을 골랐으면 그 조리대 그대로 둔다 (타이핑 소리와 같은 규칙)
        vines.enabled = Growth > 0f && (CounterSkins.Active == null || CounterSkins.Active.IsDefault);
        block.SetFloat(GrowId, Growth);
        vines.SetPropertyBlock(block);

        ShowScenery(newRound);
    }

    private void ShowScenery(bool newRound)
    {
        bool isForest = SceneryIsForest;
        if (newRound && isForest)
            room.gameObject.SetActive(false);
        else if (newRound)
            room.Restore();
        else if (isForest && !wasForest)
            room.Collapse();
        else if (!isForest)
            room.Show(SceneryTarget);
        wasForest = isForest;
        forestAir.SetActive(isForest || room.Opened);
    }
}

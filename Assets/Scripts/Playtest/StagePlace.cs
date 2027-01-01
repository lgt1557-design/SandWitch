using UnityEngine;

// 1스테이지의 장소: 목조 방에서 숲으로. 어디까지 숲이 됐는지를 여기서 정하고, 방·넝쿨·숲을 그에 맞게 보여 준다. (스테이지 기획서 8장 "장소의 흐름")
//  - 제목 화면(설정창과 감사 인사까지): 숲
//  - 튜토리얼: 목조 방과 나무 조리대
//  - 1라운드: 게이지가 오르면 조리대에 넝쿨이 자란다. 게이지가 내려가도 그대로이고, 지면 방부터 다시
//    넝쿨이 다 자라면 방의 벽 널빤지가 하나씩 떨어져 숲이 드러나고, 깨는 순간 남은 것이 와르르 무너진다 (RoomBoards)
//  - 2라운드부터: 다 자란 넝쿨과 숲
// 영주의 별장에서는 때가 다르다: 넝쿨 없는 목조 방에서 하고, 1라운드 뒤 영주가 쿵 떨어지면 널빤지 몇 장이, 2라운드 뒤의 쿵에는 남은 것이 모두 무너져 숲이 나온다. (Docs/공모전_스토리.md)
// 축제는 바깥이라 방이 없고 바뀌지 않는다: 숲 위에 시장을 덮는 일은 FairStage가 한다. 조리대는 넝쿨 없는 나무 그대로다.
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

    [Header("영주의 별장")]
    [Tooltip("첫 쿵에 떨어지는 널빤지: 1라운드에서 방이 다 드러날 때까지 떨어지는 것 가운데 얼마나 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float quakeShare = 0.35f;   // TODO(임시)

    private static readonly int GrowId = Shader.PropertyToID("_Grow");

    private MaterialPropertyBlock block;
    private WitchHunger seenWitch;   // 라운드마다 새로 생긴다: 바뀌면 새 라운드
    private bool wasForest;
    private bool wasTitle;
    private bool inVilla;
    private bool inFair;

    public float Growth { get; private set; }   // 지금 보이는 넝쿨이 자란 정도 (0~1)

    // 조리대가 숲이 된 정도 (0~1). 제목 화면이 아닌데 마녀가 없는 때(튜토리얼)는 목조 방이다
    public float CounterTarget =>
        inVilla ? (SceneryIsForest ? 1f : 0f) : inFair ? 0f :
        run.AtTitle ? 1f : run.Witch == null ? 0f : run.StartsInForest ? 1f : Mathf.InverseLerp(counterStartAt, counterDoneAt, run.Witch.Peak);
    public bool CounterIsForest => CounterTarget >= 1f;
    // 별장: 첫 쿵 뒤로 떨어져 있는 정도. 숲: 1라운드에서 풍경이 숲으로 드러난 정도 (0~1): 조리대가 다 된 뒤부터 가득 찰 때까지
    private float SceneryTarget => inVilla ? (IsShaken ? quakeShare : 0f) : run.Witch == null ? 0f : Mathf.InverseLerp(counterDoneAt, 1f, run.Witch.Peak);
    public bool SceneryIsForest => inVilla ? run.Talk != null && run.Talk.Landed && run.Talk.OpensForest : inFair || run.AtTitle || run.Witch != null && (run.StartsInForest || run.Witch.Result == FeedResult.Full);
    // 별장이 한 번 흔들렸다. 대화를 건너뛰어도 다음 라운드에는 떨어져 있다
    private bool IsShaken => run.RoundIndex > 0 || run.Talk != null && run.Talk.Landed;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        inVilla = VillaVisit.AtVilla;
        inFair = VillaVisit.AtFair;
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
        else if (newRound && !(inVilla && IsShaken))
            room.Restore();
        else if (isForest && !wasForest)
            room.Collapse();
        else if (!isForest)
            room.Show(SceneryTarget);
        wasForest = isForest;
        forestAir.SetActive(!inFair && (isForest || room.Opened));   // 축제의 시장에는 숲의 햇살과 잎이 없다
    }
}

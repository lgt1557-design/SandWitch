using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게에서 강도단을 먹이는 판의 진행: [ 와 ] 로 먹일 자리를 고르고, 다 만든 샌드위치를 그 자리에 준다. 지면 처음부터 다시 하고, 이겨야 끝난다. (Docs/공모전_스토리.md 2장)
// 규칙은 BanditFeast가, 주문과 조리대는 LunchRun이, 몸은 BanditCrew가, 화면은 BanditView가 맡는다. 벌레는 숲의 것(TicketBug)이다.
// 이야기(TaleStage)가 시작하면 결과를 넘길 때마다 이야기를 기다린다: 이기면 화면을 덮은 뒤 끝내고(Finish), 지면 대사를 보여 준 뒤 다시 시작한다(Retry).
public class BanditRun : MonoBehaviour
{
    [SerializeField] private BanditRules rules;
    [SerializeField] private LunchRun run;
    [SerializeField] private MakingController controller;
    [SerializeField] private TypingInput typingInput;
    [SerializeField] private AreaCamera areaCamera;
    [Tooltip("먹이는 동안의 카메라. 숲 라운드처럼 바 뒤에서 상을 마주 본다. 화각은 가게와 같다")]
    [SerializeField] private Vector3 cameraAt = new Vector3(-14f, 3.3f, -14.1f);     // TODO(임시)
    [Tooltip("내려다보는 각도와 보는 쪽. 180이 문 쪽이다")]
    [SerializeField] private Vector3 cameraTurn = new Vector3(23f, 180f, 0f);        // TODO(임시)

    private const Key LeftKey = Key.LeftBracket, RightKey = Key.RightBracket;   // 숲 4라운드의 두 키. 재료 키판에는 없다

    private InputAction chaseAction;
    private Func<Key, bool> claimBefore;   // 조리하는 손의 키를 먼저 보던 사람. 끝나면 돌려준다
    private bool inTale;                   // 이야기가 시작했다. 결과를 넘긴 뒤의 일은 이야기가 정한다
    private float readyAt;                 // 이때부터 결과를 넘길 수 있다. 판이 끝나기 전에는 무한대

    public bool IsPlaying { get; private set; }         // 시작부터 이기고 결과를 넘길 때까지
    public BanditFeast Feast { get; private set; }      // 지금 판. 판이 아니면 null
    public TicketBug Bug { get; private set; }          // 지금 주문서의 벌레. 없으면 null
    public BanditRules Rules => rules;
    public bool IsOver => Feast != null && Feast.Result != FeastResult.None;
    public bool IsWon => Feast != null && Feast.Result == FeastResult.Won;
    public bool IsWaitingForTale { get; private set; }  // 결과를 넘겼고, 이야기가 Retry나 Finish를 부르기를 기다린다
    public bool CanGoOn => IsOver && !IsWaitingForTale && Time.time >= readyAt;

    public event Action Started;   // 새 판이다. 다시 할 때도 알린다

    private void Awake()
    {
        chaseAction = new InputAction("BanditChaseBug", InputActionType.Button, TypingKeyLayout.BindingPath(TicketBug.ChaseKey));
        chaseAction.performed += _ => ChaseBug();
    }

    private void OnEnable() => chaseAction.Enable();
    private void OnDisable() => chaseAction.Disable();

    private void OnDestroy()
    {
        chaseAction.Dispose();
        if (IsPlaying)
            StopListening();
    }

    // 이야기 장면(LunchRun.InTale) 안에서만 부른다: 저장과 시계가 멈춰 있고, 끝나면 이야기가 하던 저녁으로 돌려놓는다
    public void Begin(bool inTale = false)
    {
        if (IsPlaying)
            return;
        IsPlaying = true;
        this.inTale = inTale;
        claimBefore = controller.ClaimKey;
        controller.ClaimKey = PickSeat;
        run.FeastServed += Serve;
        typingInput.EnterPressed += OnEnter;
        areaCamera.StayAt = new Pose(cameraAt, Quaternion.Euler(cameraTurn));
        StartRound();
    }

    // 진 판을 처음부터 다시 한다
    public void Retry()
    {
        IsWaitingForTale = false;
        StartRound();
    }

    private void StartRound()
    {
        Feast = new BanditFeast(rules.Numbers);
        Bug = null;
        readyAt = float.PositiveInfinity;   // 마지막 샌드위치를 내보낸 바로 그 Enter가 결과를 넘기지 않게
        run.StartFeast();
        Started?.Invoke();
    }

    private void Update()
    {
        if (!IsPlaying || !float.IsPositiveInfinity(readyAt))   // 판이 끝나 이미 치웠다
            return;
        if (!IsOver)   // 이긴 샌드위치는 키를 받는 때에 들어가므로, 여기 왔을 때 이미 끝나 있을 수 있다
        {
            if (!controller.WaitsForFirstKey)   // 시간은 첫 재료를 누를 때부터 간다. 화면이 밝아지는 동안 대장이 배고파지지 않게
                Feast.Tick(Time.deltaTime);
            UpdateBug();
        }
        if (!IsOver)
            return;
        // 이긴 샌드위치를 내보낸 Enter를 조리하는 손이 다 처리한 다음에 조리대를 치운다
        readyAt = Time.time + rules.ResultHoldSeconds;
        Bug = null;
        run.EndFeast();
    }

    private void OnEnter()
    {
        if (!CanGoOn || Time.timeScale == 0f)
            return;
        if (inTale)
            IsWaitingForTale = true;
        else if (IsWon)
            Finish();
        else
            StartRound();
    }

    // 판을 치운다. 강도단이 사라지고 카메라가 돌아간다
    public void Finish()
    {
        StopListening();
        IsPlaying = IsWaitingForTale = false;
        Feast = null;
    }

    private void StopListening()
    {
        if (controller != null)
            controller.ClaimKey = claimBefore;
        if (run != null)
            run.FeastServed -= Serve;
        if (typingInput != null)
            typingInput.EnterPressed -= OnEnter;
        if (areaCamera != null)
            areaCamera.StayAt = null;
    }

    private bool PickSeat(Key key)
    {
        if (key != LeftKey && key != RightKey)
            return false;
        Feast.Select(key == LeftKey ? -1 : 1);
        return true;
    }

    private void Serve(float right) => Feast.Feed(right);

    // 조리대를 새로 맡을 때마다 벌레를 새로 뽑는다 (PlaytestRun과 같다). 그림을 따라 치는 주문에는 가릴 글쇠가 없어서 오지 않는다
    private void UpdateBug()
    {
        MakingStation station = controller.CurrentStation;
        WorkSession session = controller.IsInZone ? station.Session : null;
        if (session == null)
        {
            Bug = null;
            return;
        }
        if (Bug != null && Bug.Session == session)
        {
            Bug.Tick();
            return;
        }
        OrderShape shape = station.Current.Order.Shape;
        // 순서가 있는 주문은 칸마다 키가 적혀 개수를 가릴 수 없고, 연타와 두툼한 재료는 개수를 가리면 답을 알 수 없다
        Bug = new TicketBug(run.Rules.Kitchen.Bug, session, shape.PictureIn(controller.CurrentZone) != null ? 0f : rules.BugChance, keyOnly: shape.InOrder || shape.Stage > OrderShape.SpecialStage);
    }

    private void ChaseBug()
    {
        if (Time.timeScale > 0f && Bug != null && Bug.Visible)
            Bug.Chase();
    }
}

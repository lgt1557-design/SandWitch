using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

// 싸우는 손 (플레이어). 공통 틀 1층의 키 입력을 전투 행동으로 바꿔 명령을 조합하고, Enter로 실행한다.
// 규칙과 계산은 Battle이 한다. 여기서는 전투의 시간을 흘려보내고 키 격자에 상태를 쓴다.
public class BattleController : MonoBehaviour
{
    [SerializeField] private BattleRules rules;
    [SerializeField] private TypingInput typingInput;
    [SerializeField] private KeyGridView grid;

    [Header("키 격자 색 (임시)")]
    [SerializeField] private Color hpColor = new Color(0.85f, 0.3f, 0.3f);
    [SerializeField] private Color staminaColor = new Color(0.95f, 0.75f, 0.2f);

    // 밤전투 2장 기본 배치를 낮의 9칸(QWE/ASD/ZXC)과 같은 위치에 놓는다. ZXC는 빈칸.
    private static readonly Dictionary<Key, BattleAction> KeyActions = new Dictionary<Key, BattleAction>
    {
        [Key.Q] = BattleAction.Heal,
        [Key.W] = BattleAction.Guard,
        [Key.E] = BattleAction.StaminaSkill,
        [Key.A] = BattleAction.Skill1,
        [Key.S] = BattleAction.Move,
        [Key.D] = BattleAction.Skill2,
    };

    // 스킬 트리 화면에서 키가 올리는 줄기. 전투의 칸과 같은 자리다.
    private static readonly Dictionary<Key, SkillStem> KeyStems = new Dictionary<Key, SkillStem>
    {
        [Key.Q] = SkillStem.Breath,
        [Key.W] = SkillStem.Wall,
        [Key.E] = SkillStem.Heart,
        [Key.A] = SkillStem.Blade,
        [Key.S] = SkillStem.Step,
        [Key.D] = SkillStem.Hammer,
    };

    // TODO(임시): 게임을 켠 동안만 남는다. 밤마다 전투 씬이 새로 열려도 이어지게 여기 둔다. 하루 저장이 합쳐지면 저장에 넣는다.
    private static SkillTree sharedTree;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetTree() => sharedTree = null;

    public BattleRules Rules => rules;
    public SkillTree Tree => sharedTree;
    public bool IsTreeOpen { get; private set; }   // 스킬 트리 화면. 열려 있는 동안 전투의 시간이 흐르지 않는다
    private bool winHandled;       // 이긴 포인트를 이미 줬다
    private bool treeShownAfterWin;

    public Battle Battle { get; private set; }
    private const string ExecutingMessage = "아직 실행 중입니다.";

    public string Message { get; private set; } = "";
    public bool IsPaused { get; private set; }
    public float Speed { get; set; } = 1f;   // 디버그 속도 배율 (8장)
    // false면 후퇴와 "Esc: 하루 마치기"를 막고, 지면 다시 싸우기만 할 수 있다. 이야기가 걸린 밤에 하루(DayController)가 끈다. (기획서 3.0)
    public bool CanGiveUp { get; set; } = true;

    private InputAction escapeAction;
    private IReadOnlyList<EnemyPlacement> placements;

    public event Action BattleStarted;
    public event Action<BattleOutcome> Closed;   // 전투 화면을 닫을 때. 하루(DayController)가 받아 다음으로 넘어간다
    public event Action EnterRejected;   // 실행 중에 Enter를 눌렀다

    private void Awake()
    {
        sharedTree ??= new SkillTree(rules.skillTree);
        escapeAction = new InputAction("BattleEscape", InputActionType.Button, "<Keyboard>/escape");
        escapeAction.performed += _ => TogglePause();
    }

    // 전투 화면이 열려 있나. 낮의 화면(타수 확인용 표시 등)이 밤에 숨을 때 읽는다.
    public static bool AnyActive => activeCount > 0;
    private static int activeCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCount() => activeCount = 0;   // 도메인 다시 읽기를 끈 Play에서도 0부터

    private void OnEnable()
    {
        activeCount++;
        escapeAction.Enable();
    }

    private void OnDisable()
    {
        activeCount--;
        escapeAction.Disable();
    }

    private void Start()
    {
        typingInput.KeyPressed += OnKey;
        typingInput.BackspacePressed += OnBackspace;
        typingInput.EnterPressed += OnEnter;
        StartBattle(rules.enemies);
    }

    private void OnDestroy()
    {
        escapeAction.Dispose();
        if (typingInput == null)
            return;
        typingInput.KeyPressed -= OnKey;
        typingInput.BackspacePressed -= OnBackspace;
        typingInput.EnterPressed -= OnEnter;
    }

    private void Update()
    {
        if (!IsPaused && !IsTreeOpen)
            Battle.Tick(Time.deltaTime * Speed);
        if (Battle.Outcome == BattleOutcome.Win && !winHandled)
        {
            winHandled = true;
            Tree.Earn(rules.skillTree.pointsPerWin);
        }
        if (!Battle.IsExecuting && Message == ExecutingMessage)
            Message = "";
        RefreshGauges();
    }

    // 설정창이 열린 동안 전투는 완전히 멈춘다: 게이지, 명령 실행, 연출, 타이핑. (9장)
    public void TogglePause()
    {
        if (IsTreeOpen)
            return;
        if (!IsPaused && Battle.Outcome != BattleOutcome.Fighting)
        {
            if (Battle.Outcome == BattleOutcome.Lose && CanGiveUp)
                Closed?.Invoke(Battle.Outcome);   // 패배: 다시 싸우지 않고 넘어가기 (9장)
            return;
        }
        SetPaused(!IsPaused);
    }

    private void SetPaused(bool paused)
    {
        IsPaused = paused;
        typingInput.enabled = !paused;
        if (paused)
            DOTween.PauseAll();
        else
            DOTween.PlayAll();
    }

    public void Retreat()
    {
        if (!CanGiveUp)
            return;
        SetPaused(false);
        Battle.Retreat();
    }

    // prepare: 출격 전에 스킬 트리를 먼저 연다. 아직 얻은 포인트가 없으면 볼 것이 없어 열지 않는다.
    public void StartBattle(IReadOnlyList<EnemyPlacement> enemies, bool prepare = true)
    {
        SetPaused(false);
        placements = enemies;
        Battle = new Battle(rules, Tree, placements);
        winHandled = false;
        treeShownAfterWin = false;
        IsTreeOpen = prepare && Tree.EarnedPoints > 0;
        Battle.Logged += line => Debug.Log($"[전투] {line}");
        Message = "";

        foreach (Key key in TypingKeyLayout.AllKeys)
            grid.SetCell(key, KeyActions.TryGetValue(key, out BattleAction action) ? NameOf(action) : "",
                         KeyActions.ContainsKey(key));
        RefreshGauges();
        BattleStarted?.Invoke();
    }

    private void OnTreeKey(Key key)
    {
        if (!KeyStems.TryGetValue(key, out SkillStem stem))
        {
            grid.Flash(key, false);
            return;
        }

        SkillPickResult result = TypingInput.ShiftHeld ? Tree.TryTakeBranch(stem) : Tree.TryRaiseRoot(stem);
        Message = result switch
        {
            SkillPickResult.NotEnoughPoints => "포인트가 부족합니다.",
            SkillPickResult.MaxLevel => "뿌리를 다 키웠습니다.",
            SkillPickResult.NeedsRootLevel => $"뿌리를 레벨 {rules.skillTree.branchRootLevel}까지 먼저 키워야 합니다.",
            SkillPickResult.AlreadyOwned => "이미 가진 가지입니다.",
            _ => ""
        };
        grid.Flash(key, result == SkillPickResult.Picked);
    }

    private void CloseTree()
    {
        IsTreeOpen = false;
        Message = "";
        if (Battle.Outcome == BattleOutcome.Win)
            Leave();
    }

    // 끝난 전투를 떠난다. 받아 줄 하루가 없으면(BattleTest 씬만 실행) 다시 시작한다.
    private void Leave()
    {
        if (Closed == null)
            StartBattle(placements, prepare: !treeShownAfterWin);   // 이긴 뒤에 이미 봤으면 또 열지 않는다
        else
            Closed.Invoke(Battle.Outcome);
    }

    private void OnKey(Key key)
    {
        if (IsTreeOpen)
        {
            OnTreeKey(key);
            return;
        }

        if (Battle.Outcome != BattleOutcome.Fighting || !KeyActions.TryGetValue(key, out BattleAction action))
        {
            grid.Flash(key, false);
            return;
        }

        // 패시브 기력 스킬: 눌러도 아무 일도 없다 (2장). 깜빡이면 기력 부족으로 보인다.
        if (action == BattleAction.StaminaSkill && !Battle.Stats.HasEmergencyRecovery)
            return;

        CommandAddResult result = Battle.Command.TryAdd(key, action, Battle.Stamina, Battle.RecoveryUsesLeft);
        Message = result switch
        {
            CommandAddResult.NotEnoughStamina => "기력이 부족합니다.",
            CommandAddResult.MoveAlreadyUsed => "이동은 Enter 한 번에 한 번만 넣을 수 있습니다.",
            CommandAddResult.NoEffect => "긴급 회복을 모두 썼습니다.",
            _ => ""
        };

        grid.Flash(key, result == CommandAddResult.Added);
        if (result == CommandAddResult.NotEnoughStamina)
            grid.Hint(Key.E);   // 기력 칸이 깜빡여 알려 준다 (5.1). 누른 키가 아니라 소리·타수 없음
    }

    // 전투가 끝난 화면에 보여 줄 키 안내.
    public string OutcomeHint =>
        Battle.Outcome == BattleOutcome.Win ? $"스킬 포인트 +{rules.skillTree.pointsPerWin}    Enter: 스킬 트리" :
        Closed == null ? "Enter: 다시 시작"
        : Battle.Outcome == BattleOutcome.Lose ? (CanGiveUp ? "Enter: 다시 싸우기    Esc: 하루 마치기" : "Enter: 다시 싸우기")
        : "Enter: 계속";

    private void OnBackspace()
    {
        if (IsTreeOpen)
        {
            if (Tree.UndoLast())
            {
                Message = "";
                grid.Undo();
            }
            return;
        }

        if (Battle.Command.RemoveLast())
        {
            Message = "";
            grid.Undo();
        }
    }

    private void OnEnter()
    {
        if (IsTreeOpen)
        {
            CloseTree();
            return;
        }

        if (Battle.Outcome != BattleOutcome.Fighting)
        {
            if (Battle.Outcome == BattleOutcome.Win && !treeShownAfterWin)
            {
                treeShownAfterWin = true;
                IsTreeOpen = true;
            }
            else if (Battle.Outcome == BattleOutcome.Lose)
                StartBattle(placements);   // 패배는 그날 밤부터 다시
            else
                Leave();
            return;
        }

        if (Battle.IsExecuting)
        {
            Message = ExecutingMessage;
            EnterRejected?.Invoke();
            return;
        }

        if (Battle.TryExecute())
        {
            Message = "";
            grid.Confirm();
        }
    }

    // 체력 칸과 기력 칸은 상태를 보여 주는 UI이기도 하다 (2장). 스킬 칸은 치는 자리를 함께 보여 준다.
    private void RefreshGauges()
    {
        float hp = (float)Battle.Hp / rules.maxHp;
        grid.SetFill(Key.Q, hp, hp, hpColor);
        grid.SetLabel(Key.Q, $"체력\n{Battle.Hp}");

        float free = Mathf.Max(0f, Battle.Stamina + Battle.Command.Recovery - Battle.Command.Cost);
        grid.SetFill(Key.E, free / rules.maxStamina, Battle.Stamina / rules.maxStamina, staminaColor);
        grid.SetLabel(Key.E, $"기력\n{Mathf.FloorToInt(free)}");

        grid.SetLabel(Key.A, $"{rules.skill1.name}\n{rules.skill1.TargetLabel}");
        grid.SetLabel(Key.D, $"{rules.skill2.name}\n{rules.skill2.TargetLabel}");
    }

    public string NameOf(BattleAction action) => action switch
    {
        BattleAction.Heal => "체력",
        BattleAction.Guard => "가드",
        BattleAction.StaminaSkill => "기력",
        BattleAction.Skill1 => rules.skill1.name,
        BattleAction.Skill2 => rules.skill2.name,
        _ => "이동"
    };
}

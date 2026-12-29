using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 전투 화면의 전장 (밤전투 2장, 3장). 보여 주기만 한다. 정보는 BattleController의 Battle에서 읽는다.
// 플레이어는 언제나 아래 가운데에 있고, 이동하면 적들의 자리가 돌아간다(등 뒤 시점).
// TODO(임시): 회색 임시 UI. 시작할 때 스스로 그린다. 디자인은 HTML 시안으로 고른다.
[RequireComponent(typeof(RectTransform))]
public class BattleView : MonoBehaviour
{
    [SerializeField] private BattleController controller;
    [Tooltip("스킬 트리 화면의 글꼴 (Jua-Regular). 비우면 Unity 기본 글꼴")]
    [SerializeField] private Font font;

    [Header("배치")]
    [Tooltip("전장 중심에서 적 자리까지")]
    [SerializeField] private Vector2 enemyRadius = new Vector2(210f, 105f);
    [Tooltip("전장 중심에서 플레이어 자리까지")]
    [SerializeField] private Vector2 spotRadius = new Vector2(480f, 235f);
    [SerializeField, Min(1)] private int logLines = 8;

    [Header("색과 연출 (입력을 막지 않는다)")]
    [SerializeField] private Color enemyColor = new Color(0.4f, 0.4f, 0.45f);
    [SerializeField] private Color attackGaugeColor = new Color(0.9f, 0.2f, 0.2f);
    [SerializeField] private Color defendGaugeColor = new Color(0.25f, 0.5f, 1f);
    [SerializeField] private Color moveGaugeColor = new Color(0.65f, 0.95f, 0.3f);
    [SerializeField] private Color defendingColor = new Color(0.2f, 0.35f, 0.75f);
    [SerializeField] private Color spotColor = new Color(0.45f, 0.35f, 0.6f, 0.5f);
    [SerializeField] private Color dangerColor = new Color(1f, 0.25f, 0.2f, 0.9f);
    [SerializeField] private Color guardColor = new Color(0.3f, 0.6f, 1f);
    [Tooltip("TODO(임시): 조합 중인 명령이 칠 자리. Enter 전에 적 뒤에 깔린다")]
    [SerializeField] private Color targetColor = new Color(1f, 0.85f, 0.3f, 0.75f);
    [SerializeField, Min(0f)] private float turnSeconds = 0.2f;
    [SerializeField, Min(0f)] private float shakeSeconds = 0.25f;
    [SerializeField, Min(0f)] private float shakePixels = 14f;

    private class EnemyNode
    {
        public BattleEnemy Enemy;
        public RectTransform Rect;
        public Image Body;
        public Image Charge;
        public Image MoveCharge;
        public Text Label;
        public Text Numbers;
        public int ShownSide;
    }

    private readonly List<EnemyNode> enemyNodes = new List<EnemyNode>();
    private readonly List<string> log = new List<string>();
    private Image[] spotImages;   // 플레이어 기준: 0 지금 자리, 1 좌, 2 뒤, 3 우
    private Image[] targetImages; // 플레이어 기준 적 자리: 0 앞, 1 좌, 2 반대편, 3 우. 명령이 칠 자리만 켠다
    private Text playerText;
    private Text commandText;
    private Text messageText;
    private Text logText;
    private Text outcomeText;
    private Battle battle;

    public bool ShowNumbers { get; set; }   // 디버그: 게이지 숫자 표시 (8장)

    private void Awake()
    {
        BuildStaticParts();
        SkillTreeView.Create(GetComponentInParent<Canvas>().rootCanvas.transform, controller, font);
        controller.BattleStarted += OnBattleStarted;
        controller.EnterRejected += ShakeCommand;
    }

    private void OnDestroy()
    {
        if (controller == null)
            return;
        controller.BattleStarted -= OnBattleStarted;
        controller.EnterRejected -= ShakeCommand;
    }

    private void OnBattleStarted()
    {
        battle = controller.Battle;
        battle.Logged += AddLog;
        battle.PlayerDamaged += _ => Shake(spotImages[0].rectTransform);
        battle.EnemyDamaged += (enemy, _) => Shake(enemyNodes.First(n => n.Enemy == enemy).Body.rectTransform);
        battle.EnemyBlocked += enemy => Punch(enemyNodes.First(n => n.Enemy == enemy).Body.rectTransform);

        log.Clear();
        foreach (EnemyNode node in enemyNodes)
        {
            node.Rect.DOKill();
            node.Body.rectTransform.DOKill();
            Destroy(node.Rect.gameObject);
        }
        enemyNodes.Clear();

        foreach (BattleEnemy enemy in battle.Enemies)
            enemyNodes.Add(CreateEnemy(enemy));
    }

    private void Update()
    {
        if (battle == null)
            return;

        foreach (EnemyNode node in enemyNodes)
            RefreshEnemy(node);

        RefreshSpots();
        RefreshTargets();
        RefreshTexts();
    }

    // ---------- 갱신 ----------

    private void RefreshEnemy(EnemyNode node)
    {
        BattleEnemy enemy = node.Enemy;
        node.Rect.gameObject.SetActive(enemy.IsAlive);
        if (!enemy.IsAlive)
            return;

        // 플레이어가 움직였거나 적이 자리를 옮겼으면 새 자리로 미끄러진다.
        int side = RelativeSide(enemy.Seat);
        if (node.ShownSide != side)
        {
            node.ShownSide = side;
            node.Rect.DOKill();
            node.Rect.DOAnchorPos(PositionAt(side, enemyRadius), turnSeconds);
        }

        node.Charge.rectTransform.anchorMax = new Vector2(1f, enemy.ChargeRatio);
        node.MoveCharge.rectTransform.anchorMax = new Vector2(1f, enemy.MoveRatio);
        node.Body.color = enemy.IsAttacking ? dangerColor : enemy.IsDefending ? defendingColor : enemyColor;
        string state = enemy.IsAttacking ? $"공격! {enemy.MotionLeft:F1}초"
            : enemy.IsDefending ? $"방어 중 {enemy.DefendLeft:F1}초"
            : $"거리 {battle.DistanceTo(enemy)}";
        node.Numbers.text = ShowNumbers
            ? $"장비 {enemy.Charge:F1}/{enemy.ChargeSeconds:F1}  이동 {enemy.MoveCharge:F1}/{enemy.Data.MoveChargeSeconds:F1}"
            : "";
        node.Label.text = $"<b>{enemy.Data.DisplayName}</b>\nHP {enemy.Hp}/{enemy.Data.MaxHp}\n{state}";
    }

    // 적이 노리는 자리를 빨갛게. 이동해서 벗어나면 빨간 자리가 옆으로 보인다.
    private void RefreshSpots()
    {
        for (int i = 0; i < spotImages.Length; i++)
            spotImages[i].color = i == 0 && battle.IsGuarding ? guardColor : spotColor;

        foreach (BattleEnemy enemy in battle.Enemies)
            if (enemy.IsAttacking && !(enemy.TargetSpot == battle.Spot && battle.IsGuarding))
                spotImages[RelativeSide(enemy.TargetSpot.Value)].color = dangerColor;
    }

    // 조합 중인 명령이 칠 자리. 빈자리여도 켠다: 치는 것은 적이 아니라 자리다. (4장) 끝난 전투에서는 끈다: 승리 글자를 가린다.
    private void RefreshTargets()
    {
        HashSet<int> seats = battle.PlannedHitSeats();
        for (int seat = 0; seat < targetImages.Length; seat++)
            targetImages[RelativeSide(seat)].enabled = battle.Outcome == BattleOutcome.Fighting && seats.Contains(seat);
    }

    private void RefreshTexts()
    {
        playerText.text = battle.IsGuarding
            ? $"나\n가드 {battle.GuardLeft:F1}초 (흡수 {battle.GuardAbsorbLeft})"
            : ShowNumbers ? $"나\nHP {battle.Hp}  기력 {battle.Stamina:F1}" : "나";

        IReadOnlyList<BattleAction> actions = battle.Command.Actions;
        string command = actions.Count == 0
            ? "-"
            : string.Join(" → ", battle.Command.BuildSteps().Select(NameOf));
        string running = battle.IsExecuting ? $"   <color=#8fd0ff>실행 중: {NameOf(battle.CurrentStep.Value)}</color>" : "";
        commandText.text = $"명령: {command}   (기력 {battle.Command.Cost})   [Enter]{running}";

        messageText.text = controller.Message;
        logText.text = string.Join("\n", log);
        outcomeText.text = battle.Outcome switch
        {
            BattleOutcome.Win => $"승리!\n<size=28>{controller.OutcomeHint}</size>",
            BattleOutcome.Lose => $"패배\n<size=28>{controller.OutcomeHint}</size>",
            BattleOutcome.Retreat => $"후퇴\n<size=28>{controller.OutcomeHint}</size>",
            _ => ""
        };
    }

    private string NameOf(BattleStep step)
    {
        if (step.Action != BattleAction.Move)
            return controller.NameOf(step.Action);
        // 실행 중에 자리가 바뀌어도 방향 이름은 누른 횟수로 정해진다: 1 좌, 2 뒤, 3 우
        string[] directions = { "좌", "뒤", "우" };
        return $"이동({directions[(step.MovePresses - 1) % directions.Length]})";
    }

    private void AddLog(string line)
    {
        log.Add(line);
        if (log.Count > logLines)
            log.RemoveAt(0);
    }

    private void ShakeCommand() => Shake(commandText.rectTransform);

    private void Shake(RectTransform target)
    {
        target.DOKill(true);
        target.DOShakeAnchorPos(shakeSeconds, shakePixels);
    }

    // 방어에 막혔을 때: 흔들리지 않고 살짝 커졌다 돌아온다.
    private void Punch(RectTransform target)
    {
        target.DOKill(true);
        target.DOPunchScale(Vector3.one * 0.15f, shakeSeconds);
    }

    // ---------- 배치 ----------

    // 자리 번호를 플레이어 기준 방향으로: 0 앞(지금 자리), 1 좌, 2 뒤(반대편), 3 우
    private int RelativeSide(int index)
    {
        if (index == battle.Spot)
            return 0;
        return System.Array.IndexOf(battle.Rules.spots[battle.Spot].moveTargets, index) + 1;
    }

    private static Vector2 PositionAt(int side, Vector2 radius) => side switch
    {
        0 => new Vector2(0f, -radius.y),
        1 => new Vector2(-radius.x, 0f),
        2 => new Vector2(0f, radius.y),
        _ => new Vector2(radius.x, 0f)
    };

    private void BuildStaticParts()
    {
        string[] names = { "", "좌", "뒤", "우" };
        spotImages = new Image[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            Image spot = TempUi.CreateImage(transform, $"Spot{i}", PositionAt(i, spotRadius), new Vector2(230f, 64f), spotColor);
            spotImages[i] = spot;
            Text text = TempUi.CreateText(spot.transform, "Text", Vector2.zero, new Vector2(230f, 64f), 20, TextAnchor.MiddleCenter);
            text.text = names[i];
            if (i == 0)
                playerText = text;
        }

        // 적보다 먼저 만들어서 적 뒤에 깔린다. 적 상자와 게이지(폭 212)보다 조금 크게.
        targetImages = new Image[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            targetImages[i] = TempUi.CreateImage(transform, $"Target{i}", PositionAt(i, enemyRadius), new Vector2(228f, 108f), targetColor);
            targetImages[i].enabled = false;
        }

        commandText = TempUi.CreateText(transform, "CommandText", new Vector2(0f, -305f), new Vector2(1300f, 40f), 28, TextAnchor.MiddleCenter);
        messageText = TempUi.CreateText(transform, "MessageText", new Vector2(0f, -345f), new Vector2(1300f, 34f), 22, TextAnchor.MiddleCenter);
        messageText.color = new Color(1f, 0.55f, 0.55f);
        logText = TempUi.CreateText(transform, "LogText", new Vector2(-720f, -190f), new Vector2(440f, 220f), 17, TextAnchor.LowerLeft);
        logText.color = new Color(0.75f, 0.75f, 0.75f);
        outcomeText = TempUi.CreateText(transform, "OutcomeText", Vector2.zero, new Vector2(800f, 200f), 80, TextAnchor.MiddleCenter);
        outcomeText.color = new Color(1f, 0.85f, 0.2f);
    }

    private EnemyNode CreateEnemy(BattleEnemy enemy)
    {
        var go = new GameObject($"Enemy_{enemy.Data.DisplayName}", typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(transform, false);
        rect.anchoredPosition = PositionAt(RelativeSide(enemy.Seat), enemyRadius);

        Image body = TempUi.CreateImage(rect, "Body", Vector2.zero, new Vector2(170f, 92f), enemyColor);
        Text label = TempUi.CreateText(body.transform, "Label", Vector2.zero, new Vector2(170f, 92f), 18, TextAnchor.MiddleCenter);

        // 왼쪽: 장비 게이지(공격 빨강, 방어 파랑), 오른쪽: 이동 게이지(연두). 아래에서 위로 차오른다.
        Image charge = CreateGauge(rect, "Charge", -98f, enemy.Data.CanAttack ? attackGaugeColor : defendGaugeColor);
        Image moveCharge = CreateGauge(rect, "MoveCharge", 98f, moveGaugeColor);
        Text numbers = TempUi.CreateText(rect, "Numbers", new Vector2(0f, -56f), new Vector2(300f, 20f), 15, TextAnchor.MiddleCenter);

        outcomeText.transform.SetAsLastSibling();
        return new EnemyNode
        {
            Enemy = enemy, Rect = rect, Body = body, Charge = charge, MoveCharge = moveCharge,
            Label = label, Numbers = numbers, ShownSide = RelativeSide(enemy.Seat)
        };
    }

    private static Image CreateGauge(Transform parent, string name, float x, Color color)
    {
        Image back = TempUi.CreateImage(parent, name + "Back", new Vector2(x, 0f), new Vector2(16f, 92f), new Color(0f, 0f, 0f, 0.6f));
        Image fill = TempUi.CreateImage(back.transform, name, Vector2.zero, Vector2.zero, color);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(1f, 0f);
        return fill;
    }
}

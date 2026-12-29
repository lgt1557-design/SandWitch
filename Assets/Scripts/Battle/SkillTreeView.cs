using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 스킬 트리 화면 (시안 Docs/UI/스킬트리_시안.html). 보여 주기만 한다.
// 키는 BattleController가 받고, 찍은 스킬은 SkillTree가 가진다. 씬에 놓지 않고 시작할 때 BattleView가 만든다.
// 가운데 원 하나에서 네 가지가 대각선으로 뻗는다: 왼쪽 위 공격(Q), 오른쪽 위 이동(E), 왼쪽 아래 회복(Z), 오른쪽 아래 제어(C).
// 다음에 찍을 수 있는 마디에 그 키가 적혀 있다.
public class SkillTreeView : MonoBehaviour
{
    // 가지의 배치 (1920x1080). 왼쪽 위 가지 기준이고 나머지는 뒤집는다.
    private static readonly Vector2 Direction = new Vector2(0.898f, 0.44f);
    private const float FirstNode = 150f;
    private const float LastNode = 858f;
    private const float TwigLength = 100f;
    private static readonly Vector2 InfoPosition = new Vector2(690f, 95f);
    private static readonly Vector2 InfoSize = new Vector2(430f, 170f);

    private static readonly Color BackColor = new Color32(0x1A, 0x19, 0x24, 0xFA);
    private static readonly Color EmptyColor = new Color32(0x2B, 0x2B, 0x3D, 0xFF);
    private static readonly Color RimColor = new Color32(0x59, 0x57, 0x70, 0xFF);
    private static readonly Color LineColor = new Color32(0x47, 0x45, 0x56, 0xFF);
    private static readonly Color OwnedColor = new Color32(0xD9, 0xA3, 0x49, 0xFF);
    private static readonly Color GoldColor = new Color32(0xFF, 0xD5, 0x7A, 0xFF);
    private static readonly Color KeyColor = new Color32(0xEF, 0xE0, 0xBD, 0xFF);
    private static readonly Color KeyTextColor = new Color32(0x3A, 0x2C, 0x1A, 0xFF);
    private static readonly Color TextColor = new Color32(0xEF, 0xE6, 0xD2, 0xFF);
    private static readonly Color MessageColor = new Color32(0xFF, 0x9D, 0x8C, 0xFF);
    private const string Gold = "#FFD57A";
    private const string Dim = "#9D97A8";

    private readonly struct BranchInfo
    {
        public readonly SkillBranch Branch;
        public readonly string Key, Name;
        public readonly string[] Twigs, Later;   // Later: 이야기를 나아가야 열리는 끝의 두 마디
        public readonly Vector2 Side;            // 어느 구석으로 뻗나

        public BranchInfo(SkillBranch branch, string key, string name, Vector2 side, string[] twigs, string[] later)
        {
            Branch = branch;
            Key = key;
            Name = name;
            Side = side;
            Twigs = twigs;
            Later = later;
        }
    }

    private static readonly BranchInfo[] Infos =
    {
        new BranchInfo(SkillBranch.Attack, "Q", "공격", new Vector2(-1f, 1f), new[] { "방패 깨기", "잇는 망치" }, new[] { "모래 창", "모래 폭풍" }),
        new BranchInfo(SkillBranch.Move, "E", "이동", new Vector2(1f, 1f), new[] { "빈자리의 모래", "달려들기" }, new[] { "모래 사슬", "신기루" }),
        new BranchInfo(SkillBranch.Heal, "Z", "회복", new Vector2(-1f, -1f), new[] { "재생", "긴급 회복" }, new[] { "모래 감싸기", "되살아남" }),
        new BranchInfo(SkillBranch.Control, "C", "제어", new Vector2(1f, -1f), new[] { "되받기", "무거운 모래" }, new[] { "모래 파도", "모래 감옥" }),
    };

    // 원 하나와, 안쪽에서 이 원까지 오는 선
    private class Node
    {
        public Image Line, Rim, Fill;
        public Text Letter;
        public bool WasOwned;
    }

    private class Branch
    {
        public BranchInfo Info;
        public Node[] Nodes;
        public Node[] Twigs;
        public Text Text;
    }

    private readonly List<Branch> branches = new List<Branch>();
    private BattleController controller;
    private Font font;
    private SkillTreeRules growth;
    private GameObject window;
    private Text centerText;
    private Text messageText;
    private Text helpText;

    // font가 비어 있으면 Unity 기본 글꼴로 나온다.
    public static void Create(Transform canvas, BattleController controller, Font font)
    {
        var go = new GameObject("SkillTreeView", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        var view = go.AddComponent<SkillTreeView>();
        view.controller = controller;
        view.growth = controller.Rules.skillTree;
        view.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        view.Build();
    }

    private void OnDestroy()
    {
        foreach (Branch branch in branches)
        {
            foreach (Node node in branch.Nodes)
                node.Rim.rectTransform.DOKill();
            foreach (Node node in branch.Twigs)
                node.Rim.rectTransform.DOKill();
        }
    }

    // ---------- 갱신 ----------

    private void Update()
    {
        bool opened = controller.IsTreeOpen && !window.activeSelf;
        if (window.activeSelf != controller.IsTreeOpen)
        {
            window.SetActive(controller.IsTreeOpen);
            transform.SetAsLastSibling();
        }
        if (!window.activeSelf)
            return;

        centerText.text = $"모래의 힘\n<size=60><color={Gold}>{controller.Tree.Points}</color></size>\n<size=20>남은 포인트</size>";
        messageText.text = controller.Message;
        string enter = controller.Battle.Outcome == BattleOutcome.Win ? "계속" : "출격";
        helpText.text = $"키: 가지 뻗기     Shift + 키: 곁가지 찍기     Backspace: 되돌리기     Enter: {enter}";
        foreach (Branch branch in branches)
            Refresh(branch, !opened);   // 열리는 순간에는 이미 가진 것이 튀지 않게
    }

    private void Refresh(Branch branch, bool animate)
    {
        SkillTree tree = controller.Tree;
        BranchInfo info = branch.Info;
        int nodes = tree.NodesOf(info.Branch);
        int twigs = tree.TwigsOf(info.Branch);
        SkillPickResult nextNode = tree.CheckNode(info.Branch);
        SkillPickResult nextTwig = tree.CheckTwig(info.Branch);

        for (int i = 0; i < branch.Nodes.Length; i++)
            Paint(branch.Nodes[i], i < nodes, i == nodes, nextNode == SkillPickResult.Picked, info.Key, animate);
        for (int i = 0; i < branch.Twigs.Length; i++)
            Paint(branch.Twigs[i], i < twigs, i == twigs && nextTwig != SkillPickResult.NeedsMoreNodes,
                  nextTwig == SkillPickResult.Picked, $"<size=15>Shift</size>\n{info.Key}", animate);

        string nodeLine = nextNode == SkillPickResult.Finished
            ? $"<color={Gold}>끝까지 뻗음</color>"
            : $"{growth.nodeCosts[nodes]}점 · {NodeEffect(info.Branch, nodes + 1)}";
        string twigLines = nextTwig == SkillPickResult.Finished ? $"<color={Gold}>곁가지를 모두 찍음</color>"
            : (nextTwig == SkillPickResult.NeedsMoreNodes
                  ? $"<color={Dim}>{growth.twigNodes[twigs]}마디부터</color>"
                  : $"Shift · {growth.twigCosts[twigs]}점")
              + $"  <color={Gold}>{info.Twigs[twigs]}</color>\n<size=21>{TwigEffect(info.Branch, twigs)}</size>";
        branch.Text.text = $"<size=34>{info.Name}</size>  <color={Dim}>{nodes}/{growth.NodeCount}</color>\n{nodeLine}\n{twigLines}";
    }

    // 찍은 마디는 금빛, 다음 마디에는 키 글자, 지금 찍을 수 있으면 밝게.
    private static void Paint(Node node, bool owned, bool next, bool canPick, string letter, bool animate)
    {
        bool ready = next && canPick;
        node.Fill.color = owned ? OwnedColor : ready ? KeyColor : EmptyColor;
        node.Rim.color = owned || ready ? GoldColor : RimColor;
        node.Line.color = owned ? OwnedColor : LineColor;
        node.Letter.text = next ? letter : "";
        node.Letter.color = ready ? KeyTextColor : TextColor;

        // 찍은 순간 그 원만 살짝 커졌다 돌아온다. 입력은 막지 않는다.
        if (animate && owned && !node.WasOwned)
        {
            node.Rim.rectTransform.DOKill(true);
            node.Rim.rectTransform.DOPunchScale(Vector3.one * 0.3f, 0.25f, 1, 0f);
        }
        node.WasOwned = owned;
    }

    // ---------- 만들기 ----------

    private void Build()
    {
        // 어두운 배경이 뒤쪽(디버그 버튼 등)의 클릭을 막는다.
        Image shade = TempUi.CreateImage(transform, "Window", Vector2.zero, new Vector2(4000f, 4000f), BackColor);
        shade.raycastTarget = true;
        window = shade.gameObject;

        foreach (BranchInfo info in Infos)
            branches.Add(BuildBranch(info));

        Circle(window.transform, "CenterRim", Vector2.zero, 200f, GoldColor);
        Circle(window.transform, "Center", Vector2.zero, 188f, new Color32(0x4A, 0x38, 0x23, 0xFF));
        centerText = Label("CenterText", Vector2.zero, new Vector2(188f, 188f), 25, TextAnchor.MiddleCenter);

        Label("Title", new Vector2(0f, 475f), new Vector2(600f, 60f), 44, TextAnchor.MiddleCenter).text = "스킬 트리";
        messageText = Label("Message", new Vector2(0f, -440f), new Vector2(1000f, 40f), 28, TextAnchor.MiddleCenter);
        messageText.color = MessageColor;
        helpText = Label("Help", new Vector2(0f, -500f), new Vector2(1700f, 40f), 26, TextAnchor.MiddleCenter);
        window.SetActive(false);
    }

    private Branch BuildBranch(BranchInfo info)
    {
        var along = new Vector2(Direction.x * info.Side.x, Direction.y * info.Side.y);
        // 곁가지는 위아래 가운데 쪽으로 돋는다. 좌우 바깥은 설명이 쓴다.
        var across = new Vector2(-Direction.y * info.Side.x, Direction.x * info.Side.y);
        var labelUp = new Vector2(0f, 48f * info.Side.y);
        float gap = (LastNode - FirstNode) / (growth.NodeCount + info.Later.Length - 1);
        Vector2 NodeAt(int index) => along * (FirstNode + gap * index);

        var branch = new Branch { Info = info, Nodes = new Node[growth.NodeCount], Twigs = new Node[SkillTreeRules.TwigCount] };

        // 끝의 잠긴 마디부터 만들어 선이 안쪽 원 밑에 깔리게 한다.
        for (int i = info.Later.Length - 1; i >= 0; i--)
        {
            int index = growth.NodeCount + i;
            CreateNode($"{info.Name}Later{i + 1}", NodeAt(index - 1), NodeAt(index), 46f);
            LabelDim(info.Later[i], NodeAt(index) + labelUp);
        }
        for (int i = 0; i < branch.Twigs.Length; i++)
        {
            Vector2 from = NodeAt(growth.twigNodes[i] - 1);
            Vector2 to = from + across * TwigLength;
            branch.Twigs[i] = CreateNode($"{info.Name}Twig{i + 1}", from, to, 60f);
            Label(info.Twigs[i], to + labelUp, new Vector2(200f, 30f), 21, TextAnchor.MiddleCenter).text = info.Twigs[i];
        }
        for (int i = branch.Nodes.Length - 1; i >= 0; i--)
            branch.Nodes[i] = CreateNode($"{info.Name}{i + 1}", i == 0 ? Vector2.zero : NodeAt(i - 1), NodeAt(i), 64f);

        branch.Text = Label($"{info.Name}Text", new Vector2(InfoPosition.x * info.Side.x, InfoPosition.y * info.Side.y), InfoSize, 24, TextAnchor.MiddleLeft);
        return branch;
    }

    private Node CreateNode(string name, Vector2 from, Vector2 to, float size)
    {
        Vector2 span = to - from;
        Image line = TempUi.CreateImage(window.transform, name + "Line", (from + to) / 2f, new Vector2(span.magnitude, 10f), LineColor);
        line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg);

        Image rim = Circle(window.transform, name, to, size, RimColor);
        Image fill = Circle(rim.transform, "Fill", Vector2.zero, size - 8f, EmptyColor);
        Text letter = TempUi.CreateText(fill.transform, "Letter", Vector2.zero, new Vector2(size, size), size > 60f ? 32 : 22, TextAnchor.MiddleCenter);
        letter.font = font;
        letter.lineSpacing = 0.8f;
        return new Node { Line = line, Rim = rim, Fill = fill, Letter = letter };
    }

    private static Image Circle(Transform parent, string name, Vector2 position, float size, Color color)
    {
        Image image = TempUi.CreateImage(parent, name, position, new Vector2(size, size), color);
        image.sprite = TempUi.Circle;
        return image;
    }

    private void LabelDim(string text, Vector2 position) =>
        Label(text, position, new Vector2(160f, 30f), 20, TextAnchor.MiddleCenter).text = $"<color={Dim}>{text}</color>";

    private Text Label(string name, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        Text text = TempUi.CreateText(window.transform, name, position, size, fontSize, alignment);
        text.font = font;
        text.color = TextColor;
        return text;
    }

    // ---------- 설명 ----------

    // node번째 마디(1부터)를 찍으면 좋아지는 것
    private string NodeEffect(SkillBranch branch, int node) => branch switch
    {
        SkillBranch.Attack => $"스킬1 피해 +{growth.skill1DamagePerNode}, 스킬2 피해 +{growth.skill2DamagePerNode}",
        SkillBranch.Heal => $"회복량 +{growth.healPerNode}, 기력 회복 초당 +{growth.staminaPerSecondPerNode:0.##}",
        SkillBranch.Move => $"이동 기력 -{growth.moveDiscountPerNode}" +
            (System.Array.IndexOf(growth.fasterMoveNodes, node) >= 0 ? $", {growth.fasterMoveSeconds:0.##}초 빨라짐" : ""),
        _ => $"가드가 막는 양 +{growth.guardAbsorbPerNode}"
    };

    private string TwigEffect(SkillBranch branch, int index) => (branch, index) switch
    {
        (SkillBranch.Attack, 0) => $"막는 적에게도 스킬1 피해 {growth.shieldBreakRatio * 100f:0}%, 방어를 끝냄",
        (SkillBranch.Attack, _) => $"스킬2를 이어 넣으면 두 번째부터 기력 -{growth.hammerChainDiscount}",
        (SkillBranch.Heal, 0) => $"초당 HP +{growth.regenPerSecond:0.##}",
        (SkillBranch.Heal, _) => $"기력 칸을 누르면 기력 +{controller.Rules.emergencyRecoveryAmount} (전투마다 {controller.Rules.emergencyRecoveryUses}번)",
        (SkillBranch.Move, 0) => $"적의 공격을 피하면 기력 +{growth.dodgeStamina}",
        (SkillBranch.Move, _) => $"이동 바로 뒤의 공격 스킬은 기력 -{growth.chargeDiscount}",
        (_, 0) => $"가드로 막은 피해의 {growth.reflectRatio * 100f:0}%를 앞의 적에게",
        _ => $"스킬2에 맞은 적의 게이지가 {growth.gaugePushSeconds:0.##}초 밀림"
    };
}

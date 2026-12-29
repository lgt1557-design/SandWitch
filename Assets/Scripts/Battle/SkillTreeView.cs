using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 스킬 트리 화면. 보여 주기만 한다. 키는 BattleController가 받고, 찍은 스킬은 SkillTree가 가진다.
// 줄기의 자리는 전투의 키 칸과 같다: 윗줄 체력·가드·기력, 아랫줄 스킬1·이동·스킬2.
// TODO(임시): 회색 임시 UI. 시작할 때 BattleView가 만든다. 디자인은 HTML 시안으로 고른다.
public class SkillTreeView : MonoBehaviour
{
    private static readonly Vector2 PanelSize = new Vector2(540f, 330f);

    private readonly struct StemInfo
    {
        public readonly SkillStem Stem;
        public readonly string Key, Name, Branch, Later;
        public readonly Vector2 Position;

        public StemInfo(SkillStem stem, string key, string name, string branch, string later, int column, int row)
        {
            Stem = stem;
            Key = key;
            Name = name;
            Branch = branch;
            Later = later;
            Position = new Vector2((column - 1) * 570f, row == 0 ? 170f : -190f);
        }
    }

    private static readonly StemInfo[] Stems =
    {
        new StemInfo(SkillStem.Breath, "Q", "모래 숨결 (체력)", "재생", "모래 감싸기 · 되살아남", 0, 0),
        new StemInfo(SkillStem.Wall, "W", "모래 벽 (가드)", "되받기", "모래 감옥 · 모래 갑옷", 1, 0),
        new StemInfo(SkillStem.Heart, "E", "모래 심장 (기력)", "긴급 회복", "모래 그릇 · 모래 흡수", 2, 0),
        new StemInfo(SkillStem.Blade, "A", "모래 칼날 (스킬1)", "방패 깨기", "모래 창 · 모래 처형", 0, 1),
        new StemInfo(SkillStem.Step, "S", "모래 걸음 (이동)", "빈자리의 모래", "모래 사슬 · 신기루", 1, 1),
        new StemInfo(SkillStem.Hammer, "D", "모래 망치 (스킬2)", "잇는 망치", "모래 파도 · 모래 폭풍", 2, 1),
    };

    private readonly Dictionary<SkillStem, Text> texts = new Dictionary<SkillStem, Text>();
    private BattleController controller;
    private BattleRules rules;
    private GameObject window;
    private Text pointsText;
    private Text messageText;

    public static void Create(Transform canvas, BattleController controller)
    {
        var go = new GameObject("SkillTreeView", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        var view = go.AddComponent<SkillTreeView>();
        view.controller = controller;
        view.Build();
    }

    private void Build()
    {
        // 어두운 배경이 뒤쪽(디버그 버튼 등)의 클릭을 막는다.
        Image shade = TempUi.CreateImage(transform, "Window", Vector2.zero, new Vector2(4000f, 4000f), new Color(0.05f, 0.05f, 0.08f, 0.95f));
        shade.raycastTarget = true;
        window = shade.gameObject;

        pointsText = TempUi.CreateText(window.transform, "Points", new Vector2(0f, 420f), new Vector2(1600f, 60f), 40, TextAnchor.MiddleCenter);
        foreach (StemInfo info in Stems)
        {
            Image panel = TempUi.CreateImage(window.transform, info.Stem.ToString(), info.Position, PanelSize, new Color(0.18f, 0.18f, 0.24f));
            texts[info.Stem] = TempUi.CreateText(panel.transform, "Text", Vector2.zero, PanelSize - new Vector2(40f, 30f), 24, TextAnchor.MiddleLeft);
        }
        messageText = TempUi.CreateText(window.transform, "Message", new Vector2(0f, -395f), new Vector2(1600f, 40f), 26, TextAnchor.MiddleCenter);
        messageText.color = new Color(1f, 0.55f, 0.55f);
        Text help = TempUi.CreateText(window.transform, "Help", new Vector2(0f, -450f), new Vector2(1600f, 40f), 26, TextAnchor.MiddleCenter);
        help.text = "키: 뿌리 올리기    Shift + 키: 가지 찍기    Backspace: 마지막에 찍은 것 되돌리기    Enter: 계속";
        window.SetActive(false);
    }

    private void Update()
    {
        if (window.activeSelf != controller.IsTreeOpen)
        {
            window.SetActive(controller.IsTreeOpen);
            transform.SetAsLastSibling();
        }
        if (!window.activeSelf)
            return;

        rules = controller.Battle.Rules;
        pointsText.text = $"스킬 트리    남은 포인트 {controller.Tree.Points}";
        messageText.text = controller.Message;
        foreach (StemInfo info in Stems)
            texts[info.Stem].text = Describe(info);
    }

    private string Describe(StemInfo info)
    {
        SkillTreeRules growth = rules.skillTree;
        SkillTree tree = controller.Tree;
        int level = tree.LevelOf(info.Stem);

        string root = level >= growth.MaxLevel
            ? "다 키움"
            : $"[{info.Key}] {growth.rootCosts[level]}점: {RootEffect(info.Stem, level + 1)}";
        string branch = tree.HasBranch(info.Stem) ? "<color=#ffd966>가짐</color>"
            : level < growth.branchRootLevel ? $"<color=#999999>레벨 {growth.branchRootLevel}부터</color>"
            : $"[Shift + {info.Key}] {growth.branchCost}점";

        return $"<size=30><b>{info.Name}</b>   레벨 {level}/{growth.MaxLevel}</size>\n{root}\n\n" +
               $"<b>{info.Branch}</b>  {branch}\n{BranchEffect(info.Stem)}\n\n" +
               $"<size=20><color=#777777>이야기를 더 나아가면: {info.Later}</color></size>";
    }

    // 이 레벨이 될 때 좋아지는 것
    private string RootEffect(SkillStem stem, int level)
    {
        SkillTreeRules g = rules.skillTree;
        return stem switch
        {
            SkillStem.Blade => $"피해 +{g.bladeDamagePerLevel}" + (level == g.MaxLevel ? $", 기력 -{g.bladeMaxLevelDiscount}" : ""),
            SkillStem.Hammer => $"피해 +{g.hammerDamagePerLevel}",
            SkillStem.Step => $"기력 -{g.moveDiscountPerLevel}" +
                (System.Array.IndexOf(g.fasterMoveLevels, level) >= 0 ? $", {g.fasterMoveSeconds:0.##}초 빨라짐" : ""),
            SkillStem.Wall => $"막는 양 +{g.guardAbsorbPerLevel}",
            SkillStem.Breath => $"회복량 +{g.healPerLevel}",
            _ => $"기력 회복 초당 +{g.staminaPerSecondPerLevel:0.##}"
        };
    }

    private string BranchEffect(SkillStem stem)
    {
        SkillTreeRules g = rules.skillTree;
        return stem switch
        {
            SkillStem.Blade => $"막는 적에게도 피해 {g.shieldBreakRatio:P0}, 방어를 끝냄",
            SkillStem.Hammer => $"망치를 이어 넣으면 두 번째부터 기력 -{g.hammerChainDiscount}",
            SkillStem.Step => $"적의 공격을 피하면 기력 +{g.dodgeStamina}",
            SkillStem.Wall => $"가드로 막은 피해의 {g.reflectRatio:P0}를 앞의 적에게",
            SkillStem.Breath => $"초당 HP +{g.regenPerSecond:0.##}",
            _ => $"기력 칸을 누르면 기력 +{rules.emergencyRecoveryAmount} (전투마다 {rules.emergencyRecoveryUses}번)"
        };
    }
}

using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 스킬 트리 화면 (시안 1번 "키 칸 그대로", Docs/UI/스킬트리_시안.html). 보여 주기만 한다.
// 키는 BattleController가 받고, 찍은 스킬은 SkillTree가 가진다. 씬에 놓지 않고 시작할 때 BattleView가 만든다.
// 줄기의 자리는 전투의 키 칸과 같다: 윗줄 체력·가드·기력, 아랫줄 스킬1·이동·스킬2.
public class SkillTreeView : MonoBehaviour
{
    private static readonly Vector2 CardSize = new Vector2(574f, 386f);
    private static readonly Vector2 CardStep = new Vector2(600f, 412f);

    private static readonly Color BackColor = new Color32(0x1A, 0x19, 0x24, 0xFA);
    private static readonly Color CardColor = new Color32(0x28, 0x28, 0x3A, 0xFF);
    private static readonly Color BranchColor = new Color32(0x1D, 0x1D, 0x2B, 0xFF);
    private static readonly Color OwnedColor = new Color32(0x5A, 0x44, 0x24, 0xFF);
    private static readonly Color EmptyDotColor = new Color32(0x47, 0x45, 0x56, 0xFF);
    private static readonly Color DotColor = new Color32(0xF2, 0xC0, 0x63, 0xFF);
    private static readonly Color GoldColor = new Color32(0xFF, 0xD5, 0x7A, 0xFF);
    private static readonly Color KeyColor = new Color32(0xEF, 0xE0, 0xBD, 0xFF);
    private static readonly Color KeyTextColor = new Color32(0x3A, 0x2C, 0x1A, 0xFF);
    private static readonly Color TextColor = new Color32(0xEF, 0xE6, 0xD2, 0xFF);
    private static readonly Color MessageColor = new Color32(0xFF, 0x9D, 0x8C, 0xFF);
    private const string Gold = "#FFD57A";
    private const string Dim = "#9D97A8";

    private readonly struct StemInfo
    {
        public readonly SkillStem Stem;
        public readonly string Key, Name, Role, Branch, Later;
        public readonly Vector2 Position;

        public StemInfo(SkillStem stem, string key, string name, string role, string branch, string later, int column, int row)
        {
            Stem = stem;
            Key = key;
            Name = name;
            Role = role;
            Branch = branch;
            Later = later;
            Position = new Vector2((column - 1) * CardStep.x, (0.5f - row) * CardStep.y);
        }
    }

    private static readonly StemInfo[] Stems =
    {
        new StemInfo(SkillStem.Breath, "Q", "모래 숨결", "체력", "재생", "모래 감싸기 · 되살아남", 0, 0),
        new StemInfo(SkillStem.Wall, "W", "모래 벽", "가드", "되받기", "모래 감옥 · 모래 갑옷", 1, 0),
        new StemInfo(SkillStem.Heart, "E", "모래 심장", "기력", "긴급 회복", "모래 그릇 · 모래 흡수", 2, 0),
        new StemInfo(SkillStem.Blade, "A", "모래 칼날", "스킬1", "방패 깨기", "모래 창 · 모래 처형", 0, 1),
        new StemInfo(SkillStem.Step, "S", "모래 걸음", "이동", "빈자리의 모래", "모래 사슬 · 신기루", 1, 1),
        new StemInfo(SkillStem.Hammer, "D", "모래 망치", "스킬2", "잇는 망치", "모래 파도 · 모래 폭풍", 2, 1),
    };

    private class Card
    {
        public StemInfo Info;
        public RectTransform Key;
        public Image KeyFrame;     // 지금 뿌리를 올릴 수 있으면 켜지는 금빛 테두리
        public Image[] Dots;
        public Text Root;
        public RectTransform Branch;
        public Image BranchBack;
        public Text BranchText;
        public int ShownLevel;
        public bool ShownBranch;
    }

    private readonly List<Card> cards = new List<Card>();
    private BattleController controller;
    private Font font;
    private Sprite round;
    private BattleRules rules;
    private GameObject window;
    private Text pointsText;
    private Text messageText;
    private Text helpText;

    // font가 비어 있으면 Unity 기본 글꼴로 나온다.
    public static void Create(Transform canvas, BattleController controller, SkillTreeRules growth, Font font)
    {
        var go = new GameObject("SkillTreeView", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        var view = go.AddComponent<SkillTreeView>();
        view.controller = controller;
        view.font = font;
        view.Build(growth.MaxLevel);
    }

    private void OnDestroy()
    {
        foreach (Card card in cards)
        {
            card.Key.DOKill();
            card.Branch.DOKill();
        }
        if (round != null)
        {
            Destroy(round.texture);
            Destroy(round);
        }
    }

    // ---------- 갱신 ----------

    private void Update()
    {
        if (window.activeSelf != controller.IsTreeOpen)
        {
            window.SetActive(controller.IsTreeOpen);
            transform.SetAsLastSibling();
            foreach (Card card in cards)
                Remember(card);   // 열 때는 이미 가진 것이 튀지 않게
        }
        if (!window.activeSelf)
            return;

        rules = controller.Battle.Rules;
        pointsText.text = $"남은 포인트 <size=52><color={Gold}>{controller.Tree.Points}</color></size>";
        messageText.text = controller.Message;
        string enter = controller.Battle.Outcome == BattleOutcome.Win ? "계속" : "출격";
        helpText.text = $"키: 뿌리 올리기     Shift + 키: 가지 찍기     Backspace: 되돌리기     Enter: {enter}";
        foreach (Card card in cards)
            Refresh(card);
    }

    private void Refresh(Card card)
    {
        SkillTreeRules growth = rules.skillTree;
        SkillTree tree = controller.Tree;
        StemInfo info = card.Info;
        int level = tree.LevelOf(info.Stem);
        bool owned = tree.HasBranch(info.Stem);
        bool maxed = level >= growth.MaxLevel;

        card.KeyFrame.enabled = !maxed && tree.Points >= growth.rootCosts[level];
        for (int i = 0; i < card.Dots.Length; i++)
            card.Dots[i].color = i < level ? DotColor : EmptyDotColor;
        card.Root.text = maxed ? $"<color={Gold}>다 키움</color>" : $"{growth.rootCosts[level]}점 · {RootEffect(info.Stem, level + 1)}";

        bool reachable = level >= growth.branchRootLevel;
        string state = owned ? $"<color={Gold}>가짐</color>"
            : reachable ? $"Shift + {info.Key} · {growth.branchCost}점"
            : $"<color={Dim}>레벨 {growth.branchRootLevel}부터</color>";
        string name = !owned && reachable && tree.Points >= growth.branchCost ? $"<color={Gold}>{info.Branch}</color>" : info.Branch;
        card.BranchBack.color = owned ? OwnedColor : BranchColor;
        card.BranchText.text = $"<size=27>{name}</size>   {state}\n{BranchEffect(info.Stem)}";

        // 찍은 순간 그 자리만 살짝 커졌다 돌아온다. 입력은 막지 않는다.
        if (level > card.ShownLevel)
            Pop(card.Key, 0.18f);
        if (owned && !card.ShownBranch)
            Pop(card.Branch, 0.05f);
        Remember(card);
    }

    private void Remember(Card card)
    {
        card.ShownLevel = controller.Tree.LevelOf(card.Info.Stem);
        card.ShownBranch = controller.Tree.HasBranch(card.Info.Stem);
    }

    private static void Pop(RectTransform target, float amount)
    {
        target.DOKill(true);
        target.DOPunchScale(Vector3.one * amount, 0.22f, 1, 0f);
    }

    // ---------- 만들기 ----------

    private void Build(int maxLevel)
    {
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        round = CreateRoundSprite();

        // 어두운 배경이 뒤쪽(디버그 버튼 등)의 클릭을 막는다.
        Image shade = TempUi.CreateImage(transform, "Window", Vector2.zero, new Vector2(4000f, 4000f), BackColor);
        shade.raycastTarget = true;
        window = shade.gameObject;

        Label(window.transform, "Title", new Vector2(-537f, 457f), new Vector2(700f, 70f), 46, TextAnchor.MiddleLeft).text = "스킬 트리";
        pointsText = Label(window.transform, "Points", new Vector2(537f, 457f), new Vector2(700f, 70f), 34, TextAnchor.MiddleRight);
        messageText = Label(window.transform, "Message", new Vector2(0f, -434f), new Vector2(1700f, 40f), 29, TextAnchor.MiddleCenter);
        messageText.color = MessageColor;
        helpText = Label(window.transform, "Help", new Vector2(0f, -488f), new Vector2(1700f, 40f), 27, TextAnchor.MiddleCenter);

        foreach (StemInfo info in Stems)
            cards.Add(BuildCard(info, maxLevel));
        window.SetActive(false);
    }

    private Card BuildCard(StemInfo info, int maxLevel)
    {
        Transform back = Box(window.transform, info.Stem.ToString(), info.Position, CardSize, CardColor).transform;
        var card = new Card { Info = info, Dots = new Image[maxLevel] };

        card.KeyFrame = Box(back, "KeyFrame", new Vector2(-223f, 134f), new Vector2(80f, 80f), GoldColor);
        Image key = Box(back, "Key", new Vector2(-223f, 134f), new Vector2(70f, 70f), KeyColor);
        card.Key = key.rectTransform;
        Text keyText = Label(key.transform, "Text", Vector2.zero, new Vector2(70f, 70f), 38, TextAnchor.MiddleCenter);
        keyText.text = info.Key;
        keyText.color = KeyTextColor;

        Label(back, "Name", new Vector2(50f, 151f), new Vector2(440f, 44f), 34, TextAnchor.MiddleLeft).text =
            $"{info.Name}  <size=23><color={Dim}>{info.Role}</color></size>";
        for (int i = 0; i < card.Dots.Length; i++)
            card.Dots[i] = Box(back, $"Dot{i + 1}", new Vector2(-152f + i * 43f, 111f), new Vector2(36f, 14f), EmptyDotColor);
        card.Root = Label(back, "Root", new Vector2(0f, 56f), new Vector2(516f, 40f), 27, TextAnchor.MiddleLeft);

        card.BranchBack = Box(back, "Branch", new Vector2(0f, -58f), new Vector2(516f, 112f), BranchColor);
        card.Branch = card.BranchBack.rectTransform;
        card.BranchText = Label(card.Branch, "Text", Vector2.zero, new Vector2(482f, 96f), 23, TextAnchor.MiddleLeft);
        Label(back, "Later", new Vector2(0f, -152f), new Vector2(516f, 36f), 22, TextAnchor.MiddleLeft).text =
            $"<color={Dim}>이야기를 더 나아가면: {info.Later}</color>";
        return card;
    }

    private Image Box(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        Image image = TempUi.CreateImage(parent, name, position, size, color);
        image.sprite = round;
        image.type = Image.Type.Sliced;
        return image;
    }

    private Text Label(Transform parent, string name, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        Text text = TempUi.CreateText(parent, name, position, size, fontSize, alignment);
        text.font = font;
        text.color = TextColor;
        return text;
    }

    // 모서리가 둥근 흰 네모. 9조각으로 늘여 카드와 칸에 함께 쓴다.
    private static Sprite CreateRoundSprite()
    {
        const int size = 48;
        const float radius = 16f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2(x + 0.5f, y + 0.5f);
                var inner = new Vector2(Mathf.Clamp(point.x, radius, size - radius), Mathf.Clamp(point.y, radius, size - radius));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius + 0.5f - Vector2.Distance(point, inner)));
            }
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * radius);
    }

    // ---------- 설명 ----------

    // 이 레벨이 될 때 좋아지는 것
    private string RootEffect(SkillStem stem, int level)
    {
        SkillTreeRules g = rules.skillTree;
        return stem switch
        {
            SkillStem.Blade => $"피해 +{g.bladeDamagePerLevel}" + (level == g.MaxLevel && g.bladeMaxLevelDiscount > 0 ? $", 기력 -{g.bladeMaxLevelDiscount}" : ""),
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

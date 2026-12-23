using UnityEngine;
using UnityEngine.UI;

// 경주가 끝난 뒤 이야기(화풀이 → 도끼 → 산신령 → 안대)의 소품: 도끼, 산신령, 싸움 먼지, 거북이의 안대, 질문.
// 연못 화면(TurtleRaceView)이 만들고 매 프레임 Show를 부른다. 보여 주기만 한다.
// 때리는 장면은 먼지구름과 별이 튀는 만화식이다 (스테이지 기획서 3장).
// TODO(임시): 그림은 동그라미와 네모를 겹친 것.
public class AxeStoryProps
{
    private static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
    private static readonly Color Silver = new Color(0.82f, 0.86f, 0.92f);
    private static readonly Color Iron = new Color(0.45f, 0.47f, 0.5f);
    private static readonly Color Wood = new Color(0.5f, 0.32f, 0.16f);
    private static readonly Color Hair = new Color(0.95f, 0.95f, 0.97f);
    private static readonly Color Skin = new Color(0.94f, 0.78f, 0.62f);
    private static readonly Color Robe = new Color(0.75f, 0.88f, 0.95f);
    private static readonly Color Ink = new Color(0.13f, 0.1f, 0.08f);
    private static readonly Color Cloud = new Color(0.86f, 0.82f, 0.74f);

    // 연못 가운데가 0인 자리
    private static readonly Vector2 AxeHome = new Vector2(95f, -112f);
    private static readonly Vector2 FightHome = new Vector2(-95f, -80f);
    private const float ThrowSeconds = 0.6f;
    private const float MaskAt = 2.5f;       // 복수 장면: 안대를 받아 쓰는 때(초)
    private const float KnockOutAt = 5f;     // 토끼가 뻗는 때(초)

    private readonly RectTransform axe;
    private readonly RectTransform spirit;
    private readonly RectTransform[] offered = new RectTransform[3];   // 금, 은, 쇠
    private readonly RectTransform offeredMask;
    private readonly GameObject turtleMask;
    private readonly RectTransform fight;
    private readonly RectTransform[] puffs = new RectTransform[6];
    private readonly RectTransform[] stars = new RectTransform[4];
    private readonly GameObject question;
    private readonly Text questionText;
    private readonly Text spiritWord;
    private readonly PromptKey throwKey, takeKey, refuseKey;
    private readonly Text throwText;
    private readonly Vector2 throwPosition;
    private float askedFor;    // 지금 질문이 뜬 뒤 지난 시간
    private float axeFor;
    private AxeOffer askedOffer;

    // stage: 연못(장면에서 함께 커진다). screen: 화면 전체. newText: 테두리 있는 글자를 만드는 일은 연못 화면에 맡긴다
    public AxeStoryProps(RectTransform stage, Transform screen, RectTransform turtleBody, Font font, PromptKeyStyle key, Vector2 throwPosition,
                         Vector2 questionPosition, System.Func<string, Transform, Vector2, int, Text> newText)
    {
        this.throwPosition = throwPosition;

        spirit = Group("Spirit", stage);
        Oval(spirit, "HairBack", new Vector2(0f, 62f), new Vector2(50f, 56f), Hair);
        Oval(spirit, "Robe", new Vector2(0f, 14f), new Vector2(66f, 74f), Robe);
        Oval(spirit, "Face", new Vector2(0f, 60f), new Vector2(36f, 38f), Skin);
        Oval(spirit, "Beard", new Vector2(0f, 34f), new Vector2(30f, 48f), Hair);
        Oval(spirit, "EyeLeft", new Vector2(-8f, 64f), new Vector2(5f, 6f), Ink);
        Oval(spirit, "EyeRight", new Vector2(8f, 64f), new Vector2(5f, 6f), Ink);
        Color[] metals = { Gold, Silver, Iron };
        for (int i = 0; i < offered.Length; i++)
            offered[i] = NewAxe($"Offer{i}", spirit, metals[i]);
        offeredMask = Group("OfferedMask", spirit);
        offeredMask.anchoredPosition = new Vector2(50f, 40f);
        BuildMask(offeredMask);
        spiritWord = newText("SpiritWord", spirit, new Vector2(0f, 108f), 26);

        axe = NewAxe("OldAxe", stage, Iron);

        turtleMask = Group("Mask", turtleBody).gameObject;
        ((RectTransform)turtleMask.transform).anchoredPosition = new Vector2(38f, 26f);
        BuildMask(turtleMask.transform);
        Oval(turtleMask.transform, "Eye", new Vector2(5f, 0f), new Vector2(9f, 7f), Color.white);
        Oval(turtleMask.transform, "Pupil", new Vector2(6f, 0f), new Vector2(4f, 5f), Ink);

        fight = Group("Fight", stage);
        for (int i = 0; i < puffs.Length; i++)
            puffs[i] = Oval(fight, "Puff", Vector2.zero, Vector2.one * 44f, Color.Lerp(Cloud, Color.white, i % 3 * 0.3f));
        for (int i = 0; i < stars.Length; i++)
        {
            Text star = newText("Star", fight, Vector2.zero, 30);
            star.text = "★";
            star.color = Gold;
            stars[i] = star.rectTransform;
        }

        Image panel = TempUi.CreateImage(screen, "Question", questionPosition, new Vector2(620f, 168f), new Color(Ink.r, Ink.g, Ink.b, 0.8f));
        question = panel.gameObject;
        questionText = newText("Text", panel.transform, new Vector2(0f, 46f), 34);
        takeKey = PromptKey.Create(panel.transform, PlaytestRun.TakeKey, font, key);
        refuseKey = PromptKey.Create(panel.transform, PlaytestRun.RefuseKey, font, key);
        newText("Take", panel.transform, new Vector2(-105f, -28f), 34).text = "Take";
        newText("Refuse", panel.transform, new Vector2(195f, -28f), 34).text = "Refuse";
        throwKey = PromptKey.Create(screen, PlaytestRun.ThrowKey, font, key);
        throwText = newText("ThrowText", screen, throwPosition + new Vector2(key.Size * 0.5f + 90f, 0f), 34);
        throwText.text = "Throw\n<b>the axe!</b>";
        Hide();
    }

    // 이야기 속에서 싸우는 동물의 자리. 연못 화면이 토끼와 거북이를 여기에 세운다.
    public static Vector2 HareHome => FightHome + new Vector2(-44f, 0f);
    public static Vector2 TurtleHome => FightHome + new Vector2(44f, 0f);
    public static bool HareKnockedOut(TurtleRace race) => race.Phase == RacePhase.Revenge && race.PhaseSeconds >= KnockOutAt;
    // 지금 치고받고 있나. 토끼가 이기고 있나는 안대를 쓰기 전인가와 같다
    public static bool Fighting(TurtleRace race) => race.Phase switch
    {
        RacePhase.Beating or RacePhase.Axe or RacePhase.Spirit or RacePhase.Dust => true,
        RacePhase.Revenge => race.PhaseSeconds >= MaskAt + 0.8f && race.PhaseSeconds < KnockOutAt,
        _ => false
    };
    public static bool Masked(TurtleRace race) =>
        race.Phase == RacePhase.LastSandwich || race.Phase == RacePhase.Feast || (race.Phase == RacePhase.Revenge && race.PhaseSeconds >= MaskAt);

    public static string CaptionOf(TurtleRace race) => race.Phase == RacePhase.Beating ? "<b>The hare is a sore loser!</b>"
        : race.PhaseSeconds < MaskAt ? "<b>\"So honest! Take this mask instead.\"</b>"
        : race.PhaseSeconds < KnockOutAt ? "<b>The turtle strikes back!</b>" : "<b>Rabbit is on the menu!</b>";

    public void Hide()
    {
        foreach (GameObject part in new[] { spirit.gameObject, axe.gameObject, fight.gameObject, turtleMask, question, throwText.gameObject })
            part.SetActive(false);
        throwKey.Hide();
        axeFor = 0f;
    }

    public void Show(TurtleRace race)
    {
        turtleMask.SetActive(Masked(race));
        ShowFight(Fighting(race));
        ShowAxe(race);
        ShowSpirit(race);
        ShowQuestion(race);
    }

    private void ShowAxe(TurtleRace race)
    {
        bool waiting = race.Phase == RacePhase.Axe;
        bool flying = race.Phase == RacePhase.Spirit && race.PhaseSeconds < ThrowSeconds;
        axe.gameObject.SetActive(waiting || flying || race.Phase == RacePhase.Beating);
        float t = flying ? race.PhaseSeconds / ThrowSeconds : 0f;
        axe.anchoredPosition = Vector2.Lerp(AxeHome, new Vector2(0f, -20f), t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 90f;
        axe.localRotation = Quaternion.Euler(0f, 0f, -70f + t * 540f);
        axe.localScale = Vector3.one * (flying ? 1f - t * 0.4f : 1f);

        axeFor = waiting ? axeFor + Time.deltaTime : 0f;
        throwText.gameObject.SetActive(waiting);
        if (waiting)
            throwKey.Show(throwPosition, axeFor);
        else
            throwKey.Hide();
    }

    private void ShowSpirit(TurtleRace race)
    {
        bool giving = race.Phase == RacePhase.Revenge && race.PhaseSeconds < MaskAt;
        bool rising = race.Phase == RacePhase.Spirit && race.PhaseSeconds >= ThrowSeconds;
        bool leaving = race.Phase == RacePhase.Dust && race.PhaseSeconds < 2.5f;
        spirit.gameObject.SetActive(giving || rising || leaving);
        if (!spirit.gameObject.activeSelf)
            return;
        float up = rising ? Mathf.Clamp01((race.PhaseSeconds - ThrowSeconds) / 0.7f) : leaving ? Mathf.Clamp01((2.5f - race.PhaseSeconds) / 0.7f) : 1f;
        spirit.localScale = new Vector3(1f, Mathf.SmoothStep(0f, 1f, up), 1f);   // 물에서 솟아오른다
        spirit.anchoredPosition = new Vector2(0f, Mathf.Sin(Time.time * 2f) * 4f);
        spiritWord.text = leaving ? "Enjoy!" : "";

        bool all = race.Offer == AxeOffer.All;
        for (int i = 0; i < offered.Length; i++)
        {
            offered[i].gameObject.SetActive(!giving && !leaving && (all || i == (int)race.Offer));
            offered[i].anchoredPosition = new Vector2(all ? 48f + i * 26f : 54f, 36f);
        }
        offeredMask.gameObject.SetActive(giving);
    }

    private void ShowQuestion(TurtleRace race)
    {
        question.SetActive(race.Asking);
        if (!race.Asking || race.Offer != askedOffer)
        {
            askedFor = 0f;
            askedOffer = race.Offer;
        }
        if (!race.Asking)
            return;
        askedFor += Time.deltaTime;
        questionText.text = race.Offer switch
        {
            AxeOffer.Gold => "\"Did you drop this <b><color=#ffcc33>GOLDEN</color></b> axe?\"",
            AxeOffer.Silver => "\"Then this <b><color=#d6e0f0>SILVER</color></b> axe?\"",
            _ => "\"How honest! Take <b>ALL THREE</b> axes!\""
        };
        takeKey.Show(new Vector2(-205f, -34f), askedFor, calling: false);
        refuseKey.Show(new Vector2(75f, -34f), askedFor, calling: false);   // 둘 다 가만히 있다. 하나만 꾹꾹 눌리면 답을 알려 주는 셈이다
    }

    private void ShowFight(bool on)
    {
        fight.gameObject.SetActive(on);
        if (!on)
            return;
        fight.SetAsLastSibling();   // 먼지는 동물 앞에
        fight.anchoredPosition = FightHome + new Vector2(0f, 22f);
        for (int i = 0; i < puffs.Length; i++)
        {
            float angle = i * Mathf.PI * 2f / puffs.Length + Time.time * 5f;
            puffs[i].anchoredPosition = new Vector2(Mathf.Cos(angle) * 44f, Mathf.Sin(angle) * 20f - 12f);
            puffs[i].localScale = Vector3.one * (0.75f + 0.25f * Mathf.Sin(Time.time * 17f + i * 2f));
        }
        for (int i = 0; i < stars.Length; i++)
        {
            float life = Mathf.Repeat(Time.time * 1.8f + i * 0.27f, 1f);   // 안에서 밖으로 튀어 나간다
            float angle = i * 1.7f + Mathf.Floor(Time.time * 1.8f + i * 0.27f) * 2.4f;
            stars[i].anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Abs(Mathf.Sin(angle))) * Mathf.Lerp(20f, 84f, life);
            stars[i].localScale = Vector3.one * (1f - life * 0.7f);
        }
    }

    // 검은 띠와 뒤로 날리는 긴 매듭. 원작이 떠오르지 않게 색을 쓰지 않는다.
    private static void BuildMask(Transform parent)
    {
        TempUi.CreateImage(parent, "TailUp", new Vector2(-25f, 3f), new Vector2(26f, 5f), Ink).rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        TempUi.CreateImage(parent, "TailDown", new Vector2(-24f, -5f), new Vector2(24f, 5f), Ink).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 16f);
        TempUi.CreateImage(parent, "Band", Vector2.zero, new Vector2(28f, 10f), Ink);
    }

    private static RectTransform NewAxe(string name, Transform parent, Color metal)
    {
        RectTransform root = Group(name, parent);
        TempUi.CreateImage(root, "Handle", Vector2.zero, new Vector2(7f, 62f), Wood);
        Oval(root, "Blade", new Vector2(9f, 20f), new Vector2(30f, 28f), metal);
        TempUi.CreateImage(root, "Head", new Vector2(0f, 20f), new Vector2(14f, 14f), Color.Lerp(metal, Color.black, 0.2f));
        return root;
    }

    private static RectTransform Oval(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        Image image = TempUi.CreateImage(parent, name, position, size, color);
        image.sprite = TempUi.Circle;
        return image.rectTransform;
    }

    private static RectTransform Group(string name, Transform parent)
    {
        var group = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        group.SetParent(parent, false);
        return group;
    }
}

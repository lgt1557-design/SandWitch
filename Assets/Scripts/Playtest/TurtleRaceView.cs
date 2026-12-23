using UnityEngine;
using UnityEngine.UI;

// 숲 4라운드: 화면 오른쪽 연못을 도는 토끼와 거북이. 보여 주기만 하고 입력을 막지 않는다. 정보는 PlaytestRun의 TurtleRace에서 읽는다.
//  - 장면(입장, 경주가 끝난 뒤)에서는 연못이 화면 가운데로 커지고 뒤가 어두워진다
//  - 경주 중에는 샌드위치 옆에 다음 샌드위치가 갈 곳과 ] 버튼을 보여 준다. 바꾸는 것이 좋을 때 버튼이 꾹꾹 눌린다
//  - 경주가 끝난 뒤의 이야기(도끼, 산신령, 안대)에 나오는 것은 AxeStoryProps가 그린다
//  - 토끼가 자는 동안 코 고는 소리가 나서, 주문서를 보면서도 알 수 있다
// 글자는 영어(itch.io).
// TODO(임시): 그림은 동그라미를 겹친 것, 코 고는 소리는 코드로 만든 것. 재미를 확인한 뒤에 제대로 만든다.
[RequireComponent(typeof(RectTransform), typeof(AudioSource))]
public class TurtleRaceView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private Font font;
    [Tooltip("완성한 샌드위치가 날아가는 도마 (야채 조리대)")]
    [SerializeField] private SandwichBoard board;

    [Header("자리 (화면 가운데가 0)")]
    [SerializeField] private Vector2 pondPosition = new Vector2(690f, 270f);
    [SerializeField] private Vector2 pondRadius = new Vector2(180f, 85f);
    [Tooltip("다음 샌드위치가 갈 곳을 보여 주는 자리: 샌드위치 옆")]
    [SerializeField] private Vector2 targetPosition = new Vector2(270f, 90f);
    [Tooltip("산신령의 질문: 연못 아래")]
    [SerializeField] private Vector2 questionPosition = new Vector2(640f, 40f);
    [Tooltip("장면에서 연못의 자리와 크기(배)")]
    [SerializeField] private Vector2 scenePosition = new Vector2(0f, 90f);
    [SerializeField, Min(1f)] private float sceneScale = 2.4f;
    [SerializeField, Range(0f, 1f)] private float sceneDim = 0.75f;
    [Tooltip("입장: 화면 오른쪽 밖에서 걸어 들어오는 시간(초)")]
    [SerializeField, Min(0.01f)] private float walkInSeconds = 2.5f;

    [Header("모양 (임시)")]
    [SerializeField] private Color grassColor = new Color(0.45f, 0.62f, 0.3f);
    [SerializeField] private Color trackColor = new Color(0.82f, 0.71f, 0.5f);
    [SerializeField] private Color waterColor = new Color(0.36f, 0.66f, 0.82f);
    [SerializeField] private Color hareColor = new Color(0.93f, 0.89f, 0.84f);
    [SerializeField] private Color turtleColor = new Color(0.55f, 0.76f, 0.36f);
    [SerializeField] private Color shellColor = new Color(0.27f, 0.47f, 0.2f);
    [SerializeField] private Color darkColor = new Color(0.13f, 0.1f, 0.08f);
    [SerializeField] private Color witchTargetColor = new Color(0.8f, 0.62f, 0.95f);
    [SerializeField] private Color raceTargetColor = new Color(0.62f, 0.9f, 0.45f);
    [SerializeField] private PromptKeyStyle key = new PromptKeyStyle();
    [SerializeField, Range(0f, 1f)] private float snoreVolume = 0.35f;   // TODO(임시)

    // 화면의 동물 하나. 몸은 가는 쪽으로 뒤집히고 글자는 뒤집히지 않는다.
    private class Animal
    {
        public RectTransform Root;
        public RectTransform Body;
        public Text Word;
        public int ShownEaten;
        public float AteAgo = 99f;
    }

    private Image dim;
    private RectTransform stage;
    private Animal hare;
    private Animal turtle;
    private Text lapText;
    private Text caption;
    private Text target;
    private PromptKey promptKey;
    private AxeStoryProps props;
    private AudioSource snore;
    private AudioClip snoreClip;
    private TurtleRace shown;
    private float zoom;
    private float callingFor;   // ] 버튼이 부르기 시작한 뒤 지난 시간

    private void Awake()
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        dim = TempUi.CreateImage(transform, "Dim", Vector2.zero, new Vector2(4000f, 4000f), Color.clear);
        stage = NewGroup("Pond", transform);
        Oval(stage, "Grass", Vector2.zero, pondRadius * 2f + new Vector2(150f, 120f), grassColor);
        Oval(stage, "Track", Vector2.zero, pondRadius * 2f + new Vector2(70f, 50f), trackColor);
        Oval(stage, "Water", Vector2.zero, pondRadius * 2f - new Vector2(50f, 40f), waterColor);
        TempUi.CreateImage(stage, "Start", new Vector2(0f, -pondRadius.y), new Vector2(6f, 48f), Color.white);
        lapText = NewText("Laps", stage, new Vector2(0f, 12f), 24);

        hare = NewAnimal("Hare");
        Oval(hare.Body, "Tail", new Vector2(-30f, 18f), new Vector2(16f, 16f), Color.white);
        Oval(hare.Body, "EarBack", new Vector2(18f, 60f), new Vector2(13f, 40f), Shade(hareColor));
        Oval(hare.Body, "Body", new Vector2(0f, 20f), new Vector2(60f, 40f), hareColor);
        Oval(hare.Body, "EarFront", new Vector2(29f, 60f), new Vector2(13f, 40f), hareColor);
        Oval(hare.Body, "Head", new Vector2(26f, 36f), new Vector2(34f, 32f), hareColor);
        Oval(hare.Body, "Eye", new Vector2(33f, 40f), new Vector2(7f, 9f), darkColor);

        turtle = NewAnimal("Turtle");
        Oval(turtle.Body, "LegBack", new Vector2(-18f, 4f), new Vector2(18f, 16f), Shade(turtleColor));
        Oval(turtle.Body, "LegFront", new Vector2(18f, 4f), new Vector2(18f, 16f), Shade(turtleColor));
        Oval(turtle.Body, "Head", new Vector2(37f, 22f), new Vector2(28f, 25f), turtleColor);
        Oval(turtle.Body, "Shell", new Vector2(0f, 22f), new Vector2(64f, 46f), shellColor);
        Oval(turtle.Body, "ShellSpot", new Vector2(-2f, 27f), new Vector2(28f, 20f), Color.Lerp(shellColor, turtleColor, 0.4f));
        Oval(turtle.Body, "Eye", new Vector2(43f, 25f), new Vector2(6f, 8f), darkColor);

        caption = NewText("Caption", transform, new Vector2(0f, -350f), 44);
        target = NewText("Target", transform, targetPosition + new Vector2(key.Size * 0.5f + 90f, 0f), 34);
        promptKey = PromptKey.Create(transform, PlaytestRun.SendKey, font, key);

        props = new AxeStoryProps(stage, transform, turtle.Body, font, key, targetPosition, questionPosition, NewText);

        snore = GetComponent<AudioSource>();
        snore.playOnAwake = false;
        snore.loop = true;
        snore.clip = snoreClip = MakeSnore();
        ShowAll(false);
    }

    private void OnDestroy() => Destroy(snoreClip);

    private void Update()
    {
        TurtleRace race = run.Race;
        if (race != shown)
        {
            shown = race;
            zoom = race != null && race.Zoomed ? 1f : 0f;   // 새 이야기는 확대된 입장 장면부터
            callingFor = 0f;
            foreach (Animal animal in new[] { hare, turtle })
            {
                animal.ShownEaten = 0;
                animal.AteAgo = 99f;
            }
            ShowAll(race != null);
        }
        bool running = race != null && race.Phase == RacePhase.Running;
        board.SendOtherWay = running && run.ToRace;
        bool snoring = running && race.HareAsleep && !run.IsPaused;
        snore.volume = snoreVolume;
        if (snoring != snore.isPlaying)
        {
            if (snoring)
                snore.Play();
            else
                snore.Stop();
        }
        if (race == null)
            return;

        zoom = Mathf.MoveTowards(zoom, race.Zoomed ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, race.CloseSeconds));
        float eased = Mathf.SmoothStep(0f, 1f, zoom);
        dim.color = new Color(0f, 0f, 0f, sceneDim * eased);
        stage.anchoredPosition = Vector2.Lerp(pondPosition, scenePosition, eased);
        stage.localScale = Vector3.one * Mathf.Lerp(1f, sceneScale, eased);

        DrawHare(race);
        DrawTurtle(race);
        // 아래쪽(가까운 쪽)에 있는 동물이 앞에 온다. 안대를 쓰면 안대가 보이게 거북이가 앞에 온다
        (turtle.Root.anchoredPosition.y < hare.Root.anchoredPosition.y || AxeStoryProps.Masked(race) ? turtle : hare).Root.SetAsLastSibling();
        props.Show(race);

        lapText.text = $"Hare {Lap(race.Hare, race)}/{race.Laps}\nTurtle {Lap(race.Turtle, race)}/{race.Laps}";
        lapText.gameObject.SetActive(running);
        caption.text = race.Zoomed ? CaptionOf(race) : "";
        ShowTarget(race, running);
    }

    private static int Lap(Racer racer, TurtleRace race) => Mathf.Min(race.Laps, Mathf.FloorToInt(racer.Progress) + (racer.Progress >= race.Laps ? 0 : 1));

    private static string CaptionOf(TurtleRace race) => (race.Phase switch
    {
        RacePhase.Entrance => "<b>The Hare and the Turtle</b>\nHelp the turtle win! Feed the race only while the hare <b>sleeps</b>.\nDon't let the witch starve!",
        RacePhase.TurtleWon => "<b>The turtle wins!</b>",
        RacePhase.HareWon => "<b>The hare wins...</b>",
        _ => AxeStoryProps.CaptionOf(race)
    }) + (race.CanSkip ? "\n<size=30>Press Enter</size>" : "");

    // 다음 샌드위치가 갈 곳. 지금 갈 곳이 손해일 때(자는데 마녀에게, 깨어 있는데 경주에) 버튼이 부른다.
    private void ShowTarget(TurtleRace race, bool running)
    {
        target.gameObject.SetActive(running);
        if (!running)
        {
            promptKey.Hide();
            return;
        }
        bool calling = race.HareAsleep != run.ToRace;
        callingFor = calling ? callingFor + Time.deltaTime : 0f;
        promptKey.Show(targetPosition, callingFor, calling);
        target.text = run.ToRace ? $"Feed\n<b>{(race.HareAsleep ? "Turtle" : "Hare")}</b>" : "Feed\n<b>Witch</b>";
        target.color = !run.ToRace ? witchTargetColor : race.HareAsleep ? raceTargetColor : key.Color;
    }

    private void DrawHare(TurtleRace race)
    {
        bool gone = race.Phase == RacePhase.LastSandwich || race.Phase == RacePhase.Feast;   // 이제 샌드위치 재료다
        hare.Root.gameObject.SetActive(!gone);
        if (gone)
            return;
        if (race.RaceOver)
        {
            bool down = AxeStoryProps.HareKnockedOut(race);
            Stand(hare, AxeStoryProps.HareHome, facing: 1f, shaking: AxeStoryProps.Fighting(race), upsideDown: down);
            hare.Word.text = down ? "@_@" : AxeStoryProps.Masked(race) ? "Uh-oh" : "";
            return;
        }
        bool asleep = race.HareAsleep;
        Place(hare, race, race.Hare, lane: 1.25f, bounce: asleep ? 0f : race.Hare.Boosting ? 16f : 9f, steps: race.Hare.Boosting ? 16f : 10f);
        float breath = asleep ? Mathf.Sin(Time.time * 2.4f) * 0.04f : 0f;
        Squash(hare, asleep ? 0.62f + breath : 1f);
        hare.Body.localRotation = Quaternion.Euler(0f, 0f, asleep && race.HareAboutToChange ? Mathf.Sin(Time.time * 30f) * 5f : 0f);
        hare.Word.text = asleep ? (race.HareAboutToChange ? "Hm?" : "Zzz") : race.HareAboutToChange ? "Yawn~" : race.Hare.Boosting ? "Yum!" : "";
    }

    private void DrawTurtle(TurtleRace race)
    {
        if (race.RaceOver)
        {
            bool alone = race.Phase == RacePhase.LastSandwich || race.Phase == RacePhase.Feast;
            Stand(turtle, AxeStoryProps.TurtleHome, facing: alone ? 1f : -1f, shaking: AxeStoryProps.Fighting(race), upsideDown: false);
            turtle.Word.text = alone ? "Yay!" : AxeStoryProps.Fighting(race) && !AxeStoryProps.Masked(race) ? "Ouch!" : "";
            return;
        }
        bool happy = race.Phase == RacePhase.TurtleWon;
        Place(turtle, race, race.Turtle, lane: 0.88f, bounce: race.Turtle.Boosting || happy ? 12f : 2f, steps: race.Turtle.Boosting || happy ? 14f : 4f);
        Squash(turtle, 1f);
        turtle.Body.localRotation = Quaternion.identity;
        turtle.Word.text = race.Turtle.Boosting && race.Phase == RacePhase.Running ? "Yum!" : happy ? "Yay!" : "";
    }

    // 트랙 위의 자리: 아래 가운데가 출발선이고, 아래쪽을 오른쪽으로 달려 한 바퀴를 돈다.
    private void Place(Animal animal, TurtleRace race, Racer racer, float lane, float bounce, float steps)
    {
        float angle = (racer.Progress - 0.25f) * Mathf.PI * 2f;
        var at = new Vector2(Mathf.Cos(angle) * pondRadius.x, Mathf.Sin(angle) * pondRadius.y) * lane;
        float facing = -Mathf.Sin(angle) >= 0f ? 1f : -1f;
        if (race.Phase == RacePhase.Entrance)
        {
            float away = 1f - Mathf.Clamp01(race.PhaseSeconds / walkInSeconds);
            at += new Vector2(500f * away, 0f);
            facing = away > 0f ? -1f : 1f;
            bounce = away > 0f ? bounce : 0f;
        }
        else if (race.Phase == RacePhase.HareWon && racer == race.Turtle)
            bounce = 0f;

        if (racer.Eaten > animal.ShownEaten)
        {
            animal.ShownEaten = racer.Eaten;
            animal.AteAgo = 0f;
        }
        animal.AteAgo += Time.deltaTime;
        animal.Root.anchoredPosition = at;
        animal.Body.anchoredPosition = new Vector2(0f, Mathf.Abs(Mathf.Sin(Time.time * steps)) * bounce);
        animal.Body.localScale = new Vector3(facing, 1f, 1f);
    }

    // 경주가 끝난 뒤: 연못가 한자리에 서 있거나 치고받는다.
    private static void Stand(Animal animal, Vector2 at, float facing, bool shaking, bool upsideDown)
    {
        animal.Root.anchoredPosition = at;
        animal.Body.anchoredPosition = shaking ? new Vector2(Mathf.Sin(Time.time * 31f) * 7f, Mathf.Abs(Mathf.Sin(Time.time * 23f + facing)) * 9f)
                                               : new Vector2(0f, upsideDown ? 36f : 0f);
        animal.Body.localScale = new Vector3(facing, 1f, 1f);
        animal.Body.localRotation = Quaternion.Euler(0f, 0f, upsideDown ? 180f : 0f);
    }

    // 눌린 정도. 방금 먹었으면 잠깐 통통해진다.
    private static void Squash(Animal animal, float height)
    {
        float full = Mathf.Max(0f, 1f - animal.AteAgo / 0.5f) * 0.4f;
        Vector3 scale = animal.Body.localScale;
        animal.Body.localScale = new Vector3(scale.x * (1f + full), height * (1f + full), 1f);
    }

    private void ShowAll(bool on)
    {
        dim.gameObject.SetActive(on);
        stage.gameObject.SetActive(on);
        caption.gameObject.SetActive(on);
        target.gameObject.SetActive(false);
        promptKey.Hide();
        props.Hide();
    }

    private static Color Shade(Color color) => Color.Lerp(color, Color.black, 0.18f);

    private static void Oval(Transform parent, string ovalName, Vector2 position, Vector2 size, Color color) =>
        TempUi.CreateImage(parent, ovalName, position, size, color).sprite = TempUi.Circle;

    private static RectTransform NewGroup(string groupName, Transform parent)
    {
        var group = (RectTransform)new GameObject(groupName, typeof(RectTransform)).transform;
        group.SetParent(parent, false);
        return group;
    }

    private Animal NewAnimal(string animalName)
    {
        RectTransform root = NewGroup(animalName, stage);
        return new Animal { Root = root, Body = NewGroup("Body", root), Word = NewText("Word", root, new Vector2(0f, 98f), 26) };
    }

    private Text NewText(string textName, Transform parent, Vector2 position, int size)
    {
        Text text = TempUi.CreateText(parent, textName, position, new Vector2(1500f, 60f), size, TextAnchor.MiddleCenter);
        if (font != null)
            text.font = font;
        text.supportRichText = true;
        text.lineSpacing = 1.1f;
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = darkColor;
        outline.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    // 드르렁(들이쉼) - 푸우(내쉼) 한 번을 되풀이한다.
    private static AudioClip MakeSnore()
    {
        const int rate = 22050;
        const float seconds = 2.6f;
        var samples = new float[Mathf.RoundToInt(rate * seconds)];
        var random = new System.Random(1);
        float low = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            low += ((float)random.NextDouble() * 2f - 1f - low) * 0.12f;
            float inhale = t < 1.1f ? Mathf.Sin(t / 1.1f * Mathf.PI) : 0f;
            float exhale = t > 1.4f && t < 2.4f ? Mathf.Sin((t - 1.4f) * Mathf.PI) : 0f;
            float rattle = Mathf.Repeat(t * 38f, 1f);   // 목이 떨리는 드르렁
            samples[i] = Mathf.Clamp(inhale * (low * 1.6f + 0.15f) * (1f - rattle) * 1.4f + exhale * low * 0.5f, -1f, 1f);
        }
        AudioClip clip = AudioClip.Create("Snore", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}

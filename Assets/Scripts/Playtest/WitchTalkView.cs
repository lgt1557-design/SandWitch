using UnityEngine;
using UnityEngine.UI;

// 대화창 (시안 A "마주 보기", Docs/UI/마녀대화창_시안.html). 앉아 있는 마녀에게 다가가고, 아래의 종이 한 장에 대사를 보여 준다.
//  - 주인공은 화면에 나오지 않고 이름표로만 나온다: 마녀는 왼쪽, 주인공은 오른쪽
//  - 이기는 샌드위치를 받을 때부터 다가가서, 먹고 환호하고 대화가 끝날 때까지 그 앞에 머문다
//  - 마음속 생각은 기울인 글씨와 다른 종이색, 해설은 종이 없이 검은 화면에
// 보여 주기만 한다. 어느 줄의 몇 글자까지인지는 PlaytestRun의 Talk에서 읽고, 넘기는 키도 PlaytestRun이 받는다.
[RequireComponent(typeof(RectTransform))]
public class WitchTalkView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private WitchView witch;
    [SerializeField] private WitchMeal meal;
    [Tooltip("다가가는 동안 흐려져 사라지는 게임 화면의 UI. 끄면 먹는 순서가 멈추는 것이 있어 투명하게만 한다")]
    [SerializeField] private GameObject[] fadeWhileClose = new GameObject[0];
    [Tooltip("마녀 모델의 뿌리. 카메라가 이 앞으로 다가간다")]
    [SerializeField] private Transform witchModel;
    [Tooltip("조리대 위에 앉은 동물들. 다가가는 길을 가려 잠깐 숨긴다. 둘에게 말하는 대화에서는 보인다")]
    [SerializeField] private Renderer[] inTheWay = new Renderer[0];
    [Tooltip("조리대. 다 다가가면 카메라가 그 위를 지나와 뒷면의 테두리만 줄로 남아서 숨긴다")]
    [SerializeField] private Renderer[] counters = new Renderer[0];
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("다가간 카메라 (마녀 모델에서, m)")]
    [SerializeField, Min(0.1f)] private float distance = 2.25f;
    [Tooltip("카메라의 높이. 얼굴이 대화창에 가리지 않게 얼굴보다 낮다")]
    [SerializeField] private float height = 1.9f;
    [Tooltip("마녀의 정면에서 옆으로 비켜난 각도. 마녀도 이만큼 돌아 카메라를 마주 본다. 첫 장면에서 방의 벽 밖이 보이지 않게")]
    [SerializeField, Range(-90f, 90f)] private float aside = 15f;
    [SerializeField, Range(10f, 90f)] private float fieldOfView = 30f;
    [SerializeField, Min(0.01f)] private float comeSeconds = 0.8f;    // TODO(임시)
    [Tooltip("대화가 끝나고 게임 화면으로 돌아오는 시간")]
    [SerializeField, Min(0.01f)] private float leaveSeconds = 0.4f;   // TODO(임시)
    [Tooltip("검은 화면이 걷히는 시간")]
    [SerializeField, Min(0.01f)] private float wakeSeconds = 0.8f;    // TODO(임시)

    [Header("눈을 뜨는 장면: 코앞의 마녀 → 놀라 물러선다")]
    [Tooltip("눈을 떴을 때 마녀와의 거리(m)")]
    [SerializeField, Min(0.1f)] private float faceDistance = 1.2f;   // TODO(임시)
    [Tooltip("그때의 높이. 얼굴 높이다")]
    [SerializeField] private float faceHeight = 2.25f;               // TODO(임시)
    [Tooltip("누워서 보듯 기운 각도")]
    [SerializeField] private float faceRoll = 10f;                   // TODO(임시)
    [Tooltip("눈을 뜬 정도 (가로: 장면의 0~1, 세로: 0이면 감음)")]
    [SerializeField] private AnimationCurve eyes = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.12f, 0.22f), new Keyframe(0.22f, 0f), new Keyframe(0.3f, 0f), new Keyframe(0.42f, 0.5f),
        new Keyframe(0.5f, 0.04f), new Keyframe(0.6f, 1f), new Keyframe(1f, 1f));   // TODO(임시)
    [Tooltip("이만큼 지나면 놀라 물러선다")]
    [SerializeField, Range(0f, 0.95f)] private float startleAt = 0.82f;   // TODO(임시)

    [Header("벌레들을 소개할 때: 모자가 다 보이게 물러나 살짝 내려다본다")]
    [SerializeField, Min(0.1f)] private float hatDistance = 2.7f;   // TODO(임시)
    [SerializeField] private float hatHeight = 2.7f;                // TODO(임시)
    [SerializeField, Range(-45f, 45f)] private float hatTilt = 10f; // TODO(임시)

    [Header("토끼와 거북이에게 말할 때: 셋이 함께 보이는 자리로 장면이 바뀐다 (마녀 모델에서, 앞 +z, 위 +y, m)")]
    [SerializeField] private Vector3 guestsFrom = new Vector3(0.63f, 2.25f, 3.45f);   // TODO(임시)
    [SerializeField] private Vector3 guestsLookAt = new Vector3(-0.27f, 1.6f, 0.25f); // TODO(임시)

    [Tooltip("둘이 충격받으면 이 자리로 확 다가간다")]
    [SerializeField] private Vector3 shockFrom = new Vector3(-0.2f, 2f, 2.85f);     // TODO(임시)
    [SerializeField] private Vector3 shockLookAt = new Vector3(-0.38f, 1.84f, 1.1f); // TODO(임시)
    [SerializeField, Min(0.01f)] private float shockComeSeconds = 0.2f;               // TODO(임시)

    [Header("영주의 별장: 뛰어올랐다가 쿵, 옆에 선 경비대장")]
    [Tooltip("영주 앞의 카메라. 마녀보다 커서 더 멀고 높다")]
    [SerializeField, Min(0.1f)] private float lordDistance = 3.3f;               // TODO(임시)
    [SerializeField] private float lordHeight = 2.3f;                            // TODO(임시)
    [Tooltip("별장일 때만 켠다. 말할 때 카메라가 이 사람에게로 옮겨 간다")]
    [SerializeField] private Animator guard;
    [Tooltip("경비대장이 말할 때의 카메라 (경비대장에서, 앞 +z, 위 +y, m)")]
    [SerializeField] private Vector3 guardFrom = new Vector3(0f, 2.1f, 4f);       // TODO(임시)
    [SerializeField] private float guardLookHeight = 2f;                         // TODO(임시)
    [Tooltip("축제의 포르테와 스타카토가 말할 때의 카메라. 경비대장보다 작아서 낮고 가깝다: 얼굴이 대화창 위로 나온다")]
    [SerializeField] private Vector3 fairFrom = new Vector3(0f, 1.3f, 2.9f);     // TODO(임시)
    [SerializeField] private float fairLookHeight = 1.2f;                        // TODO(임시)
    [SerializeField, Min(0.01f)] private float turnSeconds = 0.35f;              // TODO(임시)
    [Tooltip("떨어진 뒤 화면이 흔들리는 시간(초)과 크기(m)")]
    [SerializeField, Min(0.01f)] private float shakeSeconds = 0.6f;              // TODO(임시)
    [SerializeField, Min(0f)] private float shakeSize = 0.12f;                   // TODO(임시)

    [Header("축제: 영주 말고도 포르테와 스타카토가 말한다. 카메라는 경비대장과 같은 거리에서 본다")]
    [Tooltip("비어 있으면 영주 앞에서만 대화한다")]
    [SerializeField] private FairStage fair;
    [Tooltip("영주의 말에 화면이 작게 흔들리는 크기(m). 무너지지는 않는다")]
    [SerializeField, Min(0f)] private float fairShakeSize = 0.05f;               // TODO(임시)

    [Header("모양")]
    [SerializeField] private Color textColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color thinkPaper = new Color(0.8f, 0.86f, 0.93f);
    [SerializeField, Min(1)] private int textSize = 54;

    private Camera view;
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private float homeFov;
    private float homeClip;
    public const float CloseClip = 0.1f;   // 게임 카메라는 1.7m 안쪽을 그리지 않는다. 그대로 두면 마녀의 팔과 샌드위치가 잘린다
    private Quaternion witchHome;   // 마녀가 앉은 방향
    private Vector3 witchSeat;      // 마녀가 앉은 자리
    private float guardShare;       // 1이면 영주 말고 다른 사람(경비대장, 포르테, 스타카토) 앞
    private Transform side;         // 그 사람의 몸
    private Vector3 sideAt, sideAtBefore;            // 그 앞의 카메라. 다른 사람에게로 옮겨 가는 동안은 그 사이다
    private Quaternion sideLook = Quaternion.identity, sideLookBefore = Quaternion.identity;
    private float sideTurn = 1f;
    private Renderer[] guardParts = System.Array.Empty<Renderer>();
    private string guardGesture;
    private bool talking;
    private bool close;       // 마녀 앞에 가 있거나 가는 중
    private CanvasGroup[] faded;
    private float near;       // 0이면 게임 화면, 1이면 마녀 앞
    private float hatShare;   // 1이면 모자가 보이는 자리
    private bool withGuests;  // 셋이 함께 보이는 자리
    private float shockShare; // 1이면 충격받은 둘의 앞
    private float darkness;

    private Image black;
    private EyeLids lids;
    private GameObject box;
    private Image paper;
    private Text body;
    private Text tell;        // 해설
    private RectTransform tag;
    private Text tagText;
    private Text next;
    private Text hint;

    private void Awake()
    {
        view = Camera.main;
        if (guard != null)
        {
            guard.gameObject.SetActive(VillaVisit.AtVilla);
            guardParts = guard.GetComponentsInChildren<Renderer>(true);
        }
        faded = new CanvasGroup[fadeWhileClose.Length];
        for (int i = 0; i < faded.Length; i++)
            if (!fadeWhileClose[i].TryGetComponent(out faded[i]))
                faded[i] = fadeWhileClose[i].AddComponent<CanvasGroup>();
        var rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        black = TempUi.CreateImage(transform, "Black", Vector2.zero, Vector2.zero, Color.black);
        Stretch(black.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        lids = new GameObject("EyeLids", typeof(RectTransform)).AddComponent<EyeLids>();
        lids.transform.SetParent(transform, false);
        lids.color = Color.black;
        lids.raycastTarget = false;
        Stretch(lids.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        lids.Open = 1f;
        tell = NewText(transform, "Tell", textSize, Color.white, TextAnchor.MiddleCenter);
        Stretch(tell.rectTransform, Vector2.zero, Vector2.one, new Vector2(120f, 0f), new Vector2(-120f, 0f));

        var boxRect = new GameObject("Box", typeof(RectTransform)).GetComponent<RectTransform>();
        boxRect.SetParent(transform, false);
        Stretch(boxRect, Vector2.zero, new Vector2(1f, 0f), new Vector2(135f, 33f), new Vector2(-135f, 342f));
        box = boxRect.gameObject;
        paper = TempUi.CreateImage(boxRect, "Paper", Vector2.zero, Vector2.zero, Color.white);
        UiArt.Slice(paper, art.WidePaper);
        Stretch(paper.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        body = NewText(boxRect, "Text", textSize, textColor, TextAnchor.UpperLeft);
        body.lineSpacing = 1.15f;
        Stretch(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(84f, 40f), new Vector2(-84f, -66f));
        next = NewText(boxRect, "Next", 33, new Color(0.54f, 0.35f, 0.2f), TextAnchor.LowerRight);
        next.text = "Enter ▼";
        Stretch(next.rectTransform, Vector2.zero, Vector2.one, new Vector2(84f, 42f), new Vector2(-60f, 0f));

        Image tagImage = TempUi.CreateImage(boxRect, "NameTag", Vector2.zero, new Vector2(240f, 84f), Color.white);
        UiArt.Slice(tagImage, art.Tag);
        tag = tagImage.rectTransform;
        tagText = NewText(tag, "Name", 42, textColor, TextAnchor.MiddleCenter);
        Stretch(tagText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0f), new Vector2(-6f, 0f));

        hint = NewText(transform, "Hint", 30, Color.white, TextAnchor.MiddleRight);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = hint.rectTransform.pivot = Vector2.one;
        hint.rectTransform.anchoredPosition = new Vector2(-30f, -20f);
        hint.rectTransform.sizeDelta = new Vector2(700f, 50f);
        var edge = hint.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(0f, 0f, 0f, 0.8f);
        edge.effectDistance = new Vector2(2f, -2f);

        ShowBox(false);
        black.enabled = false;
    }

    private Text NewText(Transform parent, string textName, int size, Color color, TextAnchor anchor)
    {
        Text text = TempUi.CreateText(parent, textName, Vector2.zero, Vector2.zero, size, anchor);
        text.color = color;
        text.supportRichText = false;   // 이름에 무엇을 적어도 그대로 보인다
        if (font != null)
            text.font = font;
        return text;
    }

    private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    // 게임 카메라를 옮기는 것들보다 나중에
    private void LateUpdate()
    {
        WitchTalk talk = run.Talk;
        bool alone = run.InTutorial;   // 마녀를 만나기 전의 혼잣말은 조리대 앞에서 그대로 한다
        bool shouldClose = talk != null && !alone || run.LastBite && (close || meal.Busy) || close && run.WitchFull;
        if (shouldClose != close)
            SetClose(shouldClose);
        if (talk != null && !talking)
            Begin(talk);
        else if (talk == null && talking)
            Finish();

        if (talk != null)
            Draw(talk);
        else if (darkness > 0f)
            Darken(0f);   // 검은 화면에서 건너뛰었다
        MoveView();
    }

    private void Begin(WitchTalk talk)
    {
        talking = true;
        if (talk.Now.Dark)
            near = darkness = 1f;   // 검은 화면 뒤에서 이미 다가가 있다
        hint.text = GameText.Get("talk.hint");
        if (!run.InTutorial)
            witch.SitForTalk();
    }

    private void Finish()
    {
        talking = false;
        lids.Open = 1f;
        ShowBox(false);
    }

    private void SetClose(bool on)
    {
        close = on;
        if (on && near <= 0f)
        {
            view.transform.GetPositionAndRotation(out homePosition, out homeRotation);
            homeFov = view.fieldOfView;
            homeClip = view.nearClipPlane;
            witchHome = witchModel.rotation;
            witchSeat = witchModel.position;
        }
    }

    private void ShowBox(bool on)
    {
        box.SetActive(on);
        tell.enabled = hint.enabled = on;
    }

    private void Draw(WitchTalk talk)
    {
        WitchTalk.Line line = talk.Now;
        bool told = line.Voice == TalkVoice.Tell;
        bool byWitch = line.Voice is TalkVoice.Witch or TalkVoice.Stranger, byGuard = line.Voice == TalkVoice.Guard;
        bool onLeft = byWitch || byGuard || line.Voice is TalkVoice.Rival or TalkVoice.Chef;
        bool thinking = line.Voice == TalkVoice.Think;
        hint.enabled = !talk.Parting;
        box.SetActive(!told && !talk.Waking && !talk.Parting);
        tell.enabled = told;
        lids.Open = talk.Waking ? Mathf.Clamp01(eyes.Evaluate(talk.WakeShare)) : 1f;
        if (talk.Waking)
            darkness = 0f;   // 검은 화면 대신 눈꺼풀이 덮고 있다
        string shown = line.Text.Substring(0, talk.Letters);
        (told ? tell : body).text = shown;
        body.fontStyle = thinking ? FontStyle.Italic : FontStyle.Normal;
        paper.color = thinking ? thinkPaper : Color.white;
        next.enabled = talk.LineShown;

        tagText.text = line.Voice switch
        {
            TalkVoice.Witch => GameText.Get(run.IsAway ? "talk.name.lord" : "talk.name.witch"),
            TalkVoice.Guard => GameText.Get("story.name.guard"),
            TalkVoice.Rival => GameText.Get("story.name.rival"),
            TalkVoice.Chef => GameText.Get("story.name.chef"),
            TalkVoice.Stranger => GameText.Get("talk.name.stranger"),
            _ => run.IsAway ? GameText.Get("talk.name.witch") : PlayerName.Shown   // 가게에서 떠나온 주인공은 마녀 모래다
        };
        tag.sizeDelta = new Vector2(Mathf.Max(180f, tagText.preferredWidth + 70f), tag.sizeDelta.y);
        tag.anchorMin = tag.anchorMax = tag.pivot = new Vector2(onLeft ? 0f : 1f, 1f);
        tag.anchoredPosition = new Vector2(onLeft ? 60f : -60f, 58f);

        if (byWitch)
            witch.ShowTalkFace(line.Mood);
        if (byGuard && guard != null && line.Gesture != guardGesture)
            TaleActor.Gesture(guard, guardGesture = line.Gesture);
        if (fair != null)
            fair.Talk(line);
        witch.LeanToGuests(talk.Guests);
        Darken(line.Dark ? 1f : 0f);
    }

    private void Darken(float target)
    {
        darkness = Mathf.MoveTowards(darkness, target, Time.deltaTime / wakeSeconds);
        black.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, darkness));
        black.enabled = darkness > 0f;
        tell.color = new Color(1f, 1f, 1f, black.color.a);   // 대화 가운데의 해설은 화면이 까매지는 만큼 떠오른다. 밝은 그림 위에 흰 글씨가 겹치지 않게
    }

    private void MoveView()
    {
        if (!close && near <= 0f)
            return;
        near = Mathf.MoveTowards(near, close ? 1f : 0f, Time.deltaTime / (close ? comeSeconds : leaveSeconds));
        Quaternion facing = Quaternion.Euler(0f, aside, 0f) * witchHome;
        Vector3 ahead = facing * Vector3.forward;
        if (run.Talk != null && run.Talk.BugsCame)
            hatShare = Mathf.MoveTowards(hatShare, 1f, Time.deltaTime / comeSeconds);
        else if (near <= 0f)
            hatShare = 0f;   // 돌아가는 동안은 그 자리에서 이어 간다
        float hat = Mathf.SmoothStep(0f, 1f, hatShare);
        Vector3 at = witchSeat + ahead * Mathf.Lerp(run.IsAway ? lordDistance : distance, hatDistance, hat) + Vector3.up * Mathf.Lerp(run.IsAway ? lordHeight : height, hatHeight, hat);
        Quaternion look = Quaternion.LookRotation(-ahead) * Quaternion.Euler(hatTilt * hat, 0f, 0f);
        // 물러나는 길에 조리대와 둘을 뚫고 지나가지 않게, 움직이지 않고 바로 바뀐다. 돌아갈 때는 그 자리에서 이어 간다
        withGuests = run.Talk != null ? run.Talk.Guests != GuestCue.None : withGuests && near > 0f;
        if (withGuests)
        {
            // 돌아가는 동안은 그 자리에서 이어 간다
            if (run.Talk != null)
                shockShare = run.Talk.Guests == GuestCue.Shocked ? Mathf.MoveTowards(shockShare, 1f, Time.deltaTime / shockComeSeconds) : 0f;
            float shock = Mathf.SmoothStep(0f, 1f, shockShare);
            Vector3 from = Vector3.Lerp(guestsFrom, shockFrom, shock);
            at = witchSeat + facing * from;
            look = Quaternion.LookRotation(facing * (Vector3.Lerp(guestsLookAt, shockLookAt, shock) - from));
        }
        LookAside(ref at, ref look);
        float share = Mathf.SmoothStep(0f, 1f, near);
        if (run.Talk != null && run.Talk.Now.Quake && !run.InFair)
            witch.JumpForTalk(run.Talk.SinceLanding);
        witchModel.rotation = Quaternion.Slerp(witchHome, facing, share);
        foreach (CanvasGroup group in faded)
            group.alpha = 1f - share;
        foreach (Renderer counter in counters)
            counter.forceRenderingOff = near >= 1f && !withGuests;
        foreach (Renderer thing in inTheWay)
            thing.forceRenderingOff = close && !withGuests;
        view.transform.SetPositionAndRotation(Vector3.Lerp(homePosition, at, share), Quaternion.Slerp(homeRotation, look, share));
        view.fieldOfView = Mathf.Lerp(homeFov, fieldOfView, share);
        view.nearClipPlane = near > 0f ? CloseClip : homeClip;
        if (run.Talk != null && run.Talk.Waking)
            LieClose(run.Talk.WakeShare, ahead);
        else if (run.Talk != null && run.Talk.SinceLanding is >= 0f and var since && since < shakeSeconds)
            view.transform.position += (view.transform.right * Mathf.Sin(since * 61f) + view.transform.up * Mathf.Sin(since * 47f + 1f)) * ((run.InFair ? fairShakeSize : shakeSize) * (1f - since / shakeSeconds));
    }

    // 영주가 아닌 사람(별장의 경비대장, 축제의 포르테와 스타카토)이 말하면 그 앞으로 옮겨 가고, 영주가 말하면 돌아온다. 모래가 말하거나 생각할 때는 보던 쪽을 그대로 본다
    private void LookAside(ref Vector3 at, ref Quaternion look)
    {
        if (!run.IsAway)
            return;
        if (run.InFair && fair != null)
            fair.ShowCrowd(near >= 0.5f);   // 겨루는 동안에는 주문서 뒤에 겹쳐 보이므로, 다가가 있을 때만 보인다
        if (run.InVilla)
            foreach (Renderer part in guardParts)
                part.forceRenderingOff = near < 0.5f;   // 먹이는 동안도 같다
        Transform speaker = run.Talk != null ? BodyOf(run.Talk.Now.Voice) : null;
        if (run.Talk == null)
            guardShare = near > 0f ? guardShare : 0f;
        else if (speaker != null)
        {
            if (speaker != side)
            {
                sideTurn = side != null && guardShare > 0f ? 0f : 1f;   // 영주 앞에서 가면 바로 그리로 간다
                sideAtBefore = sideAt;
                sideLookBefore = sideLook;
                side = speaker;
            }
            guardShare = near < 1f ? 1f : Mathf.MoveTowards(guardShare, 1f, Time.deltaTime / turnSeconds);   // 첫 줄이면 곧장 그리로 다가간다
        }
        else if (run.Talk.Now.Voice == TalkVoice.Witch)
            guardShare = Mathf.MoveTowards(guardShare, 0f, Time.deltaTime / turnSeconds);
        if (side == null)
            return;
        sideTurn = Mathf.MoveTowards(sideTurn, 1f, Time.deltaTime / turnSeconds);
        float swapped = Mathf.SmoothStep(0f, 1f, sideTurn), turned = Mathf.SmoothStep(0f, 1f, guardShare);
        Vector3 from = side.position + side.rotation * (run.InFair ? fairFrom : guardFrom);
        sideAt = Vector3.Lerp(sideAtBefore, from, swapped);
        sideLook = Quaternion.Slerp(sideLookBefore, Quaternion.LookRotation(side.position + Vector3.up * (run.InFair ? fairLookHeight : guardLookHeight) - from), swapped);
        at = Vector3.Lerp(at, sideAt, turned);
        look = Quaternion.Slerp(look, sideLook, turned);
    }

    // 영주 옆에서 말하는 사람의 몸. 영주와 모래이거나 모형이 없으면 null
    private Transform BodyOf(TalkVoice voice) =>
        run.InVilla ? voice == TalkVoice.Guard && guard != null ? guard.transform : null
                    : fair != null ? fair.BodyOf(voice) : null;

    // 코앞의 얼굴을 보다가, 놀라 확 물러나 살짝 지나쳤다가 제자리에 선다
    private void LieClose(float share, Vector3 ahead)
    {
        float back = Mathf.Clamp01((share - startleAt) / (1f - startleAt)) - 1f;
        float moved = 1f + 2.7f * back * back * back + 1.7f * back * back;
        Vector3 face = witchModel.position + ahead * faceDistance + Vector3.up * faceHeight;
        view.transform.position = Vector3.LerpUnclamped(face, view.transform.position, moved);
        view.transform.rotation *= Quaternion.Euler(0f, 0f, faceRoll * (1f - moved));
    }
}

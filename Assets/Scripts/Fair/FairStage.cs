using System;
using System.Linq;
using UnityEngine;

// 축제의 무대: 성안의 시장, 내 조리대 바로 뒤에 선 상대 요리사(스타카토)와 그가 만드는 샌드위치, 대화할 때만 보이는 영주 둘. (시안 Docs/UI/축제대결_정한안_시안.html)
// 보여 주기만 한다. 점수는 PlaytestRun의 Duel에서, 대사는 Talk에서 읽는다. 축제가 아니면 아무것도 하지 않는다.
// 모형과 배경의 칸이 비어 있으면 그것만 빼고 돌아간다: 시장이 없으면 숲이 그대로 보인다.
public class FairStage : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;

    [Header("시장")]
    [Tooltip("시장의 배경. 이 오브젝트의 자리에 놓인다. 비우면 숲이 보인다")]
    [SerializeField] private GameObject market;
    [Tooltip("시장이 있으면 숨기는 것들 (숲, 숲의 하늘). 햇살과 잎은 StagePlace가 끈다")]
    [SerializeField] private GameObject[] hiddenByMarket = Array.Empty<GameObject>();

    [Tooltip("상대의 조리대. 비우면 없이 선다")]
    [SerializeField] private GameObject counter;
    [SerializeField] private Transform counterSpot;

    [Header("사람. 자리의 앞쪽을 보고, 자리의 크기만큼 커진다")]
    [Tooltip("상대 요리사 스타카토")]
    [SerializeField] private TaleCast chef = new TaleCast();
    [SerializeField] private Transform chefSpot;
    [Tooltip("다른 성의 영주 포르테. 대화할 때만 보인다")]
    [SerializeField] private TaleCast rival = new TaleCast();
    [SerializeField] private Transform rivalSpot;
    [Tooltip("우리 영주 구스토의 몸이 든 모형(마녀 모델). 대화할 때만 보인다")]
    [SerializeField] private Transform lord;

    [Header("상대가 만드는 샌드위치")]
    [Tooltip("덜 된 것부터 다 된 것까지 차례로. 비우면 보이지 않는다")]
    [SerializeField] private GameObject[] sandwichSteps = Array.Empty<GameObject>();
    [SerializeField] private Transform sandwichSpot;

    private const string WorkGesture = "make";   // 만드는 동작의 꼬리표. 모형에 Make라는 동작이 있으면 겨루는 동안 되풀이한다
    private const string LaughGesture = "laugh"; // 다른 성의 영주가 기쁜 얼굴로 말할 때의 동작. 모형에 Laugh가 있을 때만
    private const float AppearSeconds = 0.25f;

    private TaleActor chefActor, rivalActor;
    private Transform chefBody, rivalBody;
    private Renderer[] crowd = Array.Empty<Renderer>();
    private GameObject[] steps = Array.Empty<GameObject>();
    private bool? crowdShown;
    private bool wasWorking;

    private void Awake()
    {
        if (!VillaVisit.AtFair)
        {
            enabled = false;
            return;
        }
        if (market != null)
        {
            Instantiate(market, transform.position, transform.rotation, transform);
            foreach (GameObject thing in hiddenByMarket)
                thing.SetActive(false);
        }
        if (counter != null)
            Instantiate(counter, counterSpot.position, counterSpot.rotation * counter.transform.rotation, transform);
        (chefActor, chefBody) = Make(chef, chefSpot);
        (rivalActor, rivalBody) = Make(rival, rivalSpot);
        steps = sandwichSteps.Where(step => step != null).Select(step => Instantiate(step, sandwichSpot.position, sandwichSpot.rotation, transform)).ToArray();
        foreach (GameObject step in steps)
            step.SetActive(false);
        crowd = new[] { lord, rivalBody }.Where(body => body != null).SelectMany(body => body.GetComponentsInChildren<Renderer>(true)).ToArray();
        ShowCrowd(false);
    }

    private (TaleActor, Transform) Make(TaleCast cast, Transform spot)
    {
        if (cast.prefab == null)
            return (null, null);
        GameObject body = Instantiate(cast.prefab, spot.position, spot.rotation, transform);
        body.transform.localScale = Vector3.Scale(body.transform.localScale, spot.localScale);
        var actor = new TaleActor(cast, body, 0);
        actor.Arrive();
        return (actor, body.transform);
    }

    // 말하는 사람의 몸. 우리 영주와 모래이거나 모형이 없으면 null (WitchTalkView)
    public Transform BodyOf(TalkVoice voice) => voice == TalkVoice.Chef ? chefBody : voice == TalkVoice.Rival ? rivalBody : null;

    // 두 영주를 보이거나 숨긴다. 끄지 않고 그리지만 않아서 동작은 이어진다
    public void ShowCrowd(bool on)
    {
        if (crowdShown == on)
            return;
        crowdShown = on;
        foreach (Renderer part in crowd)
            part.forceRenderingOff = !on;
    }

    // 지금 대사를 하는 사람의 얼굴. 우리 영주의 얼굴은 WitchView가 바꾼다
    public void Talk(WitchTalk.Line line)
    {
        TaleActor speaker = line.Voice == TalkVoice.Chef ? chefActor : line.Voice == TalkVoice.Rival ? rivalActor : null;
        rivalActor?.Do(line.Voice == TalkVoice.Rival && line.Mood == "happy" ? LaughGesture : null);
        speaker?.Show(line.Mood switch
        {
            "happy" => GuestFigure.Mood.Happy,
            "angry" => GuestFigure.Mood.Angry,
            _ => GuestFigure.Mood.Normal   // 슬프거나 놀란 얼굴은 모형에 없다
        });
    }

    private void Update()
    {
        chefActor?.Tick(1f, 1f, AppearSeconds);
        rivalActor?.Tick(1f, 1f, AppearSeconds);
        FairDuel duel = run.Duel;
        bool working = duel != null && run.State == PlaytestState.Playing;
        if (working != wasWorking)
            chefActor?.Do(working ? WorkGesture : null);
        wasWorking = working;
        if (working)
            chefActor?.Show(duel.RivalScore > duel.MyScore ? GuestFigure.Mood.Happy : GuestFigure.Mood.Normal);

        int shown = working && duel.RivalProgress > 0f ? Mathf.Min(steps.Length - 1, (int)(duel.RivalProgress * (steps.Length + 0.4f))) : -1;   // 다 된 것도 잠깐 보인다 (시안과 같다)
        for (int i = 0; i < steps.Length; i++)
            if (steps[i].activeSelf != (i == shown))
                steps[i].SetActive(i == shown);
    }
}

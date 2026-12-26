using UnityEngine;

// 2~3라운드와 그 뒤의 대화: 조리대 위, 마녀 앞에 앉은 3D 동물 하나 (프리팹 Characters/Hare/HareSitting, Turtle/TurtleSitting).
// 처음 만나면 화면 왼쪽에서 걸어와 앉고, 마녀를 보며 기다리다가, 얻어먹으면 두 손으로 들고 먹는다.
// 언제 무엇을 할지는 TurtleRaceView가(대화에서는 TalkGuests가) 알려 주고, 여기서는 동작만 맡는다. 앉는 자리와 크기는 이 물체의 자리와 크기다.
// 동작은 Animator의 상태 이름으로 고른다. 경주하는 동물은 RaceRunner.
public class CounterAnimal : MonoBehaviour
{
    private enum Doing { Coming, SittingDown, Waiting, Eating, Standing, Shocked }

    private const float WordSeconds = 1f;
    private const float DroolSeconds = 1.6f;
    private const float BlendSeconds = 0.2f;
    private const float TurnSeconds = 0.35f;   // 걸어온 방향에서 마녀 쪽으로 도는 시간
    private static readonly int Walk = Animator.StringToHash("Walk");
    private static readonly int Run = Animator.StringToHash("Run");
    private static readonly int SitDown = Animator.StringToHash("SitDown");
    private static readonly int SitIdle = Animator.StringToHash("SitIdle");
    private static readonly int SitEat = Animator.StringToHash("SitEat");
    private static readonly int ShockId = Animator.StringToHash("Shock");
    private static readonly int FaceId = Shader.PropertyToID("_BaseMap");
    private static readonly int StandUpId = Animator.StringToHash("StandUp");   // 끝나면 서서 들썩이는 동작으로 이어진다 (Animator)

    [SerializeField] private Animator animator;
    [Tooltip("모형을 담은 묶음. 걸어오는 동안 이것이 움직이고 돈다")]
    [SerializeField] private Transform body;
    [Tooltip("머리 위 글자의 높이 (모형 1배에서 m)")]
    [SerializeField, Min(0f)] private float height = 0.9f;

    [Tooltip("군침이 떨어지기 시작하는 곳: 두 손 가운데에서 (화면 자리)")]
    [SerializeField] private Vector2 droolOffset = new Vector2(0f, 34f);

    [Header("충격받은 얼굴 (3라운드 뒤의 대화)")]
    [SerializeField] private Renderer model;
    [Tooltip("모델에서 얼굴 재질이 있는 칸")]
    [SerializeField, Min(0)] private int faceSlot = 1;
    [SerializeField] private Texture2D shockFace;
    [Tooltip("놀라 이쪽으로 홱 도는 시간(초)과 그때 뛰어오르는 높이 (모형 1배에서 m)")]
    [SerializeField, Min(0.01f)] private float startleSeconds = 0.22f; // TODO(임시)
    [SerializeField, Min(0f)] private float startleHeight = 0.22f;     // TODO(임시)

    [Header("걸어오기 (빠르기는 발이 미끄러지지 않는 값. 모형 1배에서 1초에 m)")]
    [Tooltip("걸어오는 시간(초)")]
    [SerializeField, Min(0.1f)] private float comeSeconds = 3.5f;     // TODO(임시)
    [SerializeField, Min(0f)] private float walkSpeed = 0.5f;
    [Tooltip("0보다 크면 달려오다가 마지막에만 걷는다 (토끼)")]
    [SerializeField, Min(0f)] private float runSpeed;
    [SerializeField, Min(0f)] private float lastWalkSeconds = 0.45f;  // TODO(임시)
    [SerializeField, Min(0.1f)] private float sitDownSeconds = 0.8f;

    [Header("먹기")]
    [Tooltip("손에 든 샌드위치")]
    [SerializeField] private Transform food;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;
    [Tooltip("두 손 가운데에서 앞으로, 위로 (모형 1배에서 m)")]
    [SerializeField] private Vector2 foodOffset = new Vector2(0.08f, 0.07f);
    [SerializeField, Min(0.1f)] private float eatSeconds = 3.6f;      // TODO(임시)

    private Doing doing;
    private float seconds;       // 지금 하는 일을 한 시간
    private float ateAgo = 99f;
    private float droolAgo = 99f;
    private float bite;          // 얻어먹은 양 (0~1). 클수록 큰 샌드위치를 든다
    private bool hungry;         // 오는 동안 얻은 것: 앉으면 먹는다
    private Vector3 foodSize;
    private Transform facing;    // 충격받고 돌아보는 쪽

    public bool Drooling => droolAgo < DroolSeconds;
    public Vector2 DroolOffset => droolOffset;
    public float DroolShare => droolAgo / DroolSeconds;
    public string Word => ateAgo < WordSeconds ? "Yum!" : Drooling ? "Drool..." : "";
    public Vector3 WordPosition => body.position + Vector3.up * (height * transform.lossyScale.y);
    public Vector3 HandsPosition => (leftHand.position + rightHand.position) / 2f;

    private void Awake()
    {
        foodSize = food.localScale;
        food.gameObject.SetActive(false);
    }

    public void Hide() => gameObject.SetActive(false);

    // comes: 처음 만나면 걸어온다. 아니면 이미 앉아 있다.
    public void Show(bool comes)
    {
        gameObject.SetActive(true);
        model.SetPropertyBlock(null, faceSlot);   // 충격받은 얼굴이 남지 않게
        ateAgo = droolAgo = 99f;
        hungry = false;
        Begin(comes ? Doing.Coming : Doing.Waiting, comes ? runSpeed > 0f ? Run : Walk : SitIdle, 0f);
        Place();
    }

    // 얻어먹었다. amount: 샌드위치의 얼마만큼 (0~1)
    public void Eat(float amount)
    {
        droolAgo = 99f;
        bite = amount;
        if (doing is Doing.Coming or Doing.SittingDown)
            hungry = true;
        else
            StartEating();
    }

    // 앉은 자리에서 일어나 마녀를 올려다본다
    public void StandUp() => Begin(Doing.Standing, StandUpId, BlendSeconds);

    // 놀라 이쪽(view)으로 홱 돌아서서 바들바들 떤다
    public void Shock(Transform view)
    {
        facing = view;
        var face = new MaterialPropertyBlock();
        face.SetTexture(FaceId, shockFace);
        model.SetPropertyBlock(face, faceSlot);
        Begin(Doing.Shocked, ShockId, startleSeconds / 2f);
    }

    // 남은 것이 없다: 군침만 흘린다
    public void Drool() => droolAgo = 0f;

    // ready: 안내 화면이 떠 있으면 아직 출발하지 않는다
    public void Draw(bool ready)
    {
        if (doing == Doing.Coming && !ready)
            return;
        float before = seconds;
        seconds += Time.deltaTime;
        ateAgo += Time.deltaTime;
        droolAgo += Time.deltaTime;
        switch (doing)
        {
            case Doing.Coming:
                float walkFrom = comeSeconds - lastWalkSeconds;
                if (runSpeed > 0f && before < walkFrom && seconds >= walkFrom)
                    animator.CrossFadeInFixedTime(Walk, BlendSeconds);
                if (seconds >= comeSeconds)
                    Begin(Doing.SittingDown, SitDown, BlendSeconds);
                break;
            case Doing.SittingDown when seconds >= sitDownSeconds:
                if (hungry)
                    StartEating();
                else
                    Begin(Doing.Waiting, SitIdle, BlendSeconds);
                break;
            case Doing.Eating when seconds >= eatSeconds:
                Begin(Doing.Waiting, SitIdle, BlendSeconds);
                break;
        }
        Place();
    }

    private void StartEating()
    {
        hungry = false;
        ateAgo = 0f;
        if (doing == Doing.Eating)
            seconds = 0f;   // 먹던 중에 또 얻으면 새것을 든다. 동작은 이어진다
        else
            Begin(Doing.Eating, SitEat, BlendSeconds);
    }

    private void Begin(Doing next, int state, float blend)
    {
        doing = next;
        seconds = 0f;
        if (blend > 0f)
            animator.CrossFadeInFixedTime(state, blend);
        else
            animator.Play(state, 0, 0f);
        food.gameObject.SetActive(next == Doing.Eating);
    }

    // 자리의 앞(+z)은 마녀 쪽, 왼쪽(-x)에서 온다
    private void Place()
    {
        if (doing == Doing.Shocked)
        {
            float startled = Mathf.Clamp01(seconds / startleSeconds);
            Vector3 toView = Vector3.ProjectOnPlane(facing.position - transform.position, transform.up);
            body.localPosition = Vector3.up * (startleHeight * Mathf.Sin(startled * Mathf.PI));
            body.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toView, transform.up), Mathf.SmoothStep(0f, 1f, startled));
            return;
        }
        float left = doing == Doing.Coming ? comeSeconds - seconds : 0f;
        float running = runSpeed > 0f ? Mathf.Max(0f, left - lastWalkSeconds) : 0f;
        float away = running * runSpeed + (left - running) * walkSpeed;
        float turn = doing == Doing.Coming ? Mathf.Clamp01(left / TurnSeconds) : 0f;
        body.localPosition = Vector3.left * away;
        body.localRotation = Quaternion.Euler(0f, 90f * turn, Drooling ? Mathf.Sin(Time.time * 22f) * 2f : 0f);
    }

    // 손은 Animator가 움직인 뒤에 읽는다
    private void LateUpdate()
    {
        if (doing != Doing.Eating)
            return;
        Vector3 across = Vector3.ProjectOnPlane(rightHand.position - leftHand.position, transform.up).normalized;
        Vector3 ahead = Vector3.Cross(across, transform.up);
        food.position = HandsPosition + (ahead * foodOffset.x + transform.up * foodOffset.y) * transform.lossyScale.x;
        food.rotation = Quaternion.LookRotation(ahead, transform.up);
        float eaten = Mathf.Pow(Mathf.Clamp01(seconds / eatSeconds), 1.5f);
        food.localScale = foodSize * (Mathf.Lerp(0.8f, 1.15f, bite) * (1f - 0.75f * eaten));
    }
}

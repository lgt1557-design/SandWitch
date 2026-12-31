using UnityEngine;

// 손님이나 이웃 모델 하나의 옷, 표정, 동작. 모델에 딸린 값만 가지고, 언제 무엇을 할지는 LunchGuestsView와 VillagerView가 정한다.
public class GuestFigure : MonoBehaviour
{
    public enum Mood { Normal, Happy, Angry, Eat }

    public const string Idle = "Idle", SitDown = "SitDown", SitIdle = "SitIdle", SitEat = "SitEat", StandUp = "StandUp", Angry = "Angry";   // AC_Guest의 상태 이름
    private const string Walk = "Walk";
    private const int FaceSlot = 1;   // 재질 0번은 몸, 1번은 얼굴
    private const float NoCut = -1000f;
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap"), CutHeightId = Shader.PropertyToID("_CutHeight");

    [SerializeField] private Animator moves;
    [SerializeField] private SkinnedMeshRenderer body;
    [Tooltip("갈아입는 옷 (몸 재질)")]
    [SerializeField] private Material[] clothes = new Material[0];
    [Header("표정")]
    [SerializeField] private Texture normal;
    [SerializeField] private Texture happy;
    [SerializeField] private Texture angry;
    [SerializeField] private Texture eat;
    [Header("동작")]
    [Tooltip("앉아 있는 동안 모델을 둘 곳. 앉는 자리(GuestSeats의 sit)에서 잰다. 앞으로 나와 있어야 엉덩이가 의자 가운데에 닿는다")]
    [SerializeField] private Vector3 sitFrom = new Vector3(0f, -0.05f, 0.24f);
    [Tooltip("발이 미끄러지지 않는 걷기 빠르기(m/초)")]
    [SerializeField, Min(0.1f)] private float strideSpeed = 2f;
    [Tooltip("걷는 동작은 이 배까지만 빨라진다. 더 빨리 걸으면 발이 조금 미끄러지지만 다리가 떨려 보이지 않는다")]
    [SerializeField, Min(1f)] private float maxStride = 1.8f;   // TODO(임시)

    private MaterialPropertyBlock paint;
    private MaterialPropertyBlock bodyPaint;
    private Mood? shown;
    private float revealed = 1f;

    public Vector3 SitFrom => sitFrom;

    public void Wear(int number)
    {
        if (clothes.Length == 0)
            return;
        Material[] worn = body.sharedMaterials;
        worn[0] = clothes[number % clothes.Length];
        body.sharedMaterials = worn;
    }

    public void Show(Mood mood)
    {
        if (shown == mood)
            return;
        shown = mood;
        paint ??= new MaterialPropertyBlock();
        paint.SetTexture(BaseMapId, mood == Mood.Happy ? happy : mood == Mood.Angry ? angry : mood == Mood.Eat ? eat : normal);
        body.SetPropertyBlock(paint, FaceSlot);
    }

    // 머리부터 발까지 part(0~1)만큼만 보인다. 문에서 스르르 나타나고 사라질 때. height: 발에서 머리 위까지(m)
    public void Reveal(float part, float height)
    {
        if (revealed == part)
            return;
        revealed = part;
        float cut = part < 1f ? transform.position.y + height * (1f - part) : NoCut;   // 셰이더가 이 높이 아래를 그리지 않는다
        paint ??= new MaterialPropertyBlock();
        paint.SetFloat(CutHeightId, cut);
        body.SetPropertyBlock(paint, FaceSlot);
        bodyPaint ??= new MaterialPropertyBlock();
        bodyPaint.SetFloat(CutHeightId, cut);
        body.SetPropertyBlock(part < 1f ? bodyPaint : null, 0);
    }

    public void PlayWalk(float speed) => Play(Walk, Mathf.Min(speed / strideSpeed, maxStride));

    // 동작을 시작하고, 한 번 하는 데 걸리는 시간(초)을 돌려준다
    public float Play(string state)
    {
        Play(state, 1f);
        foreach (AnimationClip clip in moves.runtimeAnimatorController.animationClips)
            if (clip.name == state)
                return clip.length;
        return 0f;
    }

    private void Play(string state, float speed)
    {
        moves.speed = speed;
        moves.CrossFadeInFixedTime(state, 0.1f);
    }
}

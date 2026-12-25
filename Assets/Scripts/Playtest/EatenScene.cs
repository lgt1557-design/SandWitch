using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public enum EatenSound { HareGasp, Bread, Mayo, Chili, Gulp }

// 먹히는 장면 (스테이지 기획서 3장). 지면 내가, 4라운드에서 거북이가 이기면 토끼가 샌드위치가 되어 마녀에게 먹힌다.
// 라운드가 끝나고 결과 판이 뜨기 전에 보여 주기만 한다. 누가 먹히는지와 지난 시간은 PlaytestRun, 시각은 EatenTimeline에서 읽는다.
//  - 마녀는 조리대 건너편의 그 마녀다. 게임 카메라가 얼굴 앞으로 다가갔다가 입속으로 들어가고, 끝나면 제자리로 돌아온다
//  - 나를 감싼 빵·재료·소스와 토끼는 게임 화면 위에 겹쳐 그리는 카메라 앞에 있다. 조리대나 마녀와 부딪히지 않고, 화면에 붙은 채 함께 들어간다
public class EatenScene : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private WitchView witch;
    [Tooltip("마녀 모델의 뿌리. 아래의 얼굴 자리는 이 모델의 크기로 잰다")]
    [SerializeField] private Animator witchModel;
    [SerializeField] private Texture2D evilFace;
    [Tooltip("눈을 감고 입이 없는 얼굴. 입은 앞에 따로 띄운다")]
    [SerializeField] private Texture2D eatFace;
    [Tooltip("조리대 위에 앉은 동물들. 마녀에게 다가가는 길을 가려 잠깐 숨긴다")]
    [SerializeField] private Renderer[] inTheWay = new Renderer[0];

    [Header("겹쳐 그리는 것")]
    [Tooltip("다른 물체가 보이지 않는 먼 곳에 둔다. 빵·재료·소스와 토끼가 이 카메라 아래에 있다")]
    [SerializeField] private Camera wrapCamera;
    [Tooltip("빵·재료·소스 (Eaten_Wrap.fbx)")]
    [SerializeField] private Animator wrap;
    [Tooltip("위 모형을 담은 묶음. 화면이 넓으면 가로로 늘린다")]
    [SerializeField] private Transform wrapHolder;
    [Tooltip("벌린 입을 담은 묶음. 마녀 모델 아래에 있다")]
    [SerializeField] private Transform mouth;
    [Tooltip("겁먹은 토끼를 담은 묶음")]
    [SerializeField] private Transform hare;
    [SerializeField] private SkinnedMeshRenderer hareBody;
    [SerializeField, Min(0)] private int hareFaceSlot = 1;
    [SerializeField] private Texture2D hareShock;
    [SerializeField] private Texture2D hareTerror;
    [Tooltip("토끼가 나오는 동안 게임 카메라가 볼 숲: 마녀와 조리대가 보이지 않는 자리")]
    [SerializeField] private Vector3 forestViewPosition = new Vector3(-20.2f, 1.1f, -17.4f);
    [SerializeField] private Vector3 forestViewAngles = new Vector3(2f, 180f, 0f);
    [Tooltip("결과 판 바로 뒤의 까만 화면")]
    [SerializeField] private Image black;
    [Tooltip("결과 판이 뜨고 게임 화면이 다시 보이기까지(초)")]
    [SerializeField, Min(0.01f)] private float returnSeconds = 0.4f;   // TODO(임시)

    // 시안(블렌더)의 자리. 마녀 모델의 크기로 재고, 앞이 -y, 위가 z
    private static readonly Vector3 LipTop = new Vector3(0f, -0.1161f, 0.7776f);
    private const float FaceHeight = 0.8f;
    private const float MouthHeight = 0.0245f;
    private const float HatWidth = 0.339f;
    private const float LipToHat = 0.0961f;               // 입술이 모자보다 이만큼 앞에 있다
    private const float LensRatio = 34f / 36f;            // 초점 거리 / 화면 너비
    private const float WitchFov = 33.2f;                 // 위 렌즈의 세로 화각
    private const float HareFov = 22.9f;
    private const float HareHeadHeight = 0.5078f;
    private const float FarShare = 0.66f;                 // 다가갔을 때 모자가 화면 너비에서 차지하는 비율
    private const float SwallowDistance = 0.006f;         // 입 앞에서 여기까지 들어간다
    private const float WrapSeconds = 6.2f;               // Eaten_Wrap.fbx에 든 움직임의 길이
    private const float HareClipStart = 0.58f;            // 토끼 시안에서 놀라는 순간의 시각

    private static readonly int FaceId = Shader.PropertyToID("_BaseMap");

    // 뿌려지는 소스 한 줄. 면이 처음부터 끝까지 차례로 있어, 앞쪽 면만 그리면 거기까지 뿌려진 모습이다
    private class Line
    {
        private readonly Mesh mesh;
        private readonly int count;

        public Line(Transform part)
        {
            mesh = part.GetComponent<MeshFilter>().mesh;   // 이 장면만의 사본
            count = (int)mesh.GetIndexCount(0);
        }

        public void Show(float share)
        {
            Bounds bounds = mesh.bounds;
            mesh.SetSubMesh(0, new UnityEngine.Rendering.SubMeshDescriptor(0, Mathf.FloorToInt(count / 3 * Mathf.Clamp01(share)) * 3));
            mesh.bounds = bounds;
        }

        public void Destroy() => UnityEngine.Object.Destroy(mesh);
    }

    private Camera view;               // 게임 카메라
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private float homeFov, homeNear;
    private Line[] mayo, chili;
    private MaterialPropertyBlock hareFace;
    private bool showing;
    private float shownSeconds;        // 지난 프레임까지 보여 준 시각. 소리는 시각을 지나는 순간 한 번 난다
    private float darkness;

    public event Action<EatenSound> Sounded;   // 소리는 ForestSounds가 낸다

    private void Awake()
    {
        view = Camera.main;
        mayo = LinesOf("Mayo");
        chili = LinesOf("Chili");
        hareFace = new MaterialPropertyBlock();
        ShowStage(false);
        black.enabled = false;
    }

    private Line[] LinesOf(string sauce) => new[] { new Line(wrap.transform.Find(sauce + "_Line")), new Line(wrap.transform.Find(sauce + "_Shine")) };

    private void OnDestroy()
    {
        foreach (Line[] lines in new[] { mayo, chili })
            foreach (Line line in lines)
                line.Destroy();
    }

    // 게임 카메라를 옮기는 것들(ShopCamera, 조리대 뒤집기)보다 나중에
    private void LateUpdate()
    {
        bool on = run.Eaten != EatenVictim.None && !run.ResultReady;
        if (on != showing)
        {
            if (on)
                Begin();
            else
                Finish();
        }
        if (on)
        {
            Draw(run.StateSeconds, run.Eaten == EatenVictim.Hare);
            return;
        }
        if (darkness <= 0f)
            return;
        darkness -= Time.deltaTime / returnSeconds;
        black.color = new Color(0f, 0f, 0f, Mathf.Clamp01(darkness));
        black.enabled = darkness > 0f;
    }

    private void Begin()
    {
        showing = true;
        shownSeconds = -1f;
        view.transform.GetPositionAndRotation(out homePosition, out homeRotation);
        homeFov = view.fieldOfView;
        homeNear = view.nearClipPlane;
        view.GetUniversalAdditionalCameraData().cameraStack.Add(wrapCamera);
        ShowStage(true);
        witch.HoldStill(true);
        // 빵이 화면보다 좁아지지 않게: 시안은 16:9다
        wrapHolder.localScale = new Vector3(Mathf.Max(1f, view.aspect / (16f / 9f)), 1f, 1f);
    }

    private void Finish()
    {
        showing = false;
        view.transform.SetPositionAndRotation(homePosition, homeRotation);
        view.fieldOfView = homeFov;
        view.nearClipPlane = homeNear;
        view.GetUniversalAdditionalCameraData().cameraStack.Remove(wrapCamera);
        ShowStage(false);
        witch.HoldStill(false);
        darkness = 1f;
    }

    private void ShowStage(bool on)
    {
        wrapCamera.gameObject.SetActive(on);
        mouth.gameObject.SetActive(false);
        foreach (Renderer thing in inTheWay)
            thing.forceRenderingOff = on;
    }

    private void Draw(float seconds, bool hareFirst)
    {
        bool hareNow = hareFirst && seconds < EatenTimeline.HareSeconds;
        float t = EatenTimeline.ToEating(seconds, hareFirst);
        hare.gameObject.SetActive(hareNow);
        wrapHolder.gameObject.SetActive(!hareNow);
        if (hareNow)
            DrawHare(seconds);
        else
            DrawEating(t);
        black.enabled = !hareNow && t >= EatenTimeline.Dark;
        black.color = Color.black;

        if (hareFirst)
            Sound(EatenSound.HareGasp, 0f, seconds, shownSeconds);
        float before = shownSeconds < 0f ? -1f : EatenTimeline.ToEating(shownSeconds, hareFirst);
        if (!hareNow)
        {
            Sound(EatenSound.Bread, EatenTimeline.BreadCloses, t, before);
            Sound(EatenSound.Mayo, EatenTimeline.MayoStarts, t, before);
            Sound(EatenSound.Chili, EatenTimeline.ChiliStarts, t, before);
            Sound(EatenSound.Gulp, EatenTimeline.Gulp, t, before);
        }
        shownSeconds = seconds;
    }

    private void Sound(EatenSound sound, float at, float now, float before)
    {
        if (before < at && now >= at)
            Sounded?.Invoke(sound);
    }

    // 펄쩍 뛰어 놀라고, 두 손을 입가에 모은 채 떤다. 그동안 얼굴로 다가간다. 뒤에는 숲만 보인다.
    private void DrawHare(float seconds)
    {
        float t = seconds + HareClipStart;
        bool terror = seconds >= EatenTimeline.HareTerror;
        float hop = 0.1f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.55f) / 0.22f));
        float shake = terror ? 0.005f + 0.004f * Mathf.Clamp01((t - 1.4f) / 0.6f) : 0f;
        float near = 0.55f * Smooth((t - 0.95f) / 0.22f) + 0.1575f * Mathf.Clamp01((t - 1.17f) / 0.9f);
        float distance = 2.3f - 1.35f * near;
        wrapCamera.fieldOfView = HareFov;
        hare.localPosition = new Vector3(Jitter(shake), hop + Jitter(shake * 0.4f) - (HareHeadHeight + 0.13f + 0.02f * (1f - near)), distance);
        hareBody.SetBlendShapeWeight(0, 100f * Smooth((t - 0.62f) / 0.2f));
        hareFace.SetTexture(FaceId, terror ? hareTerror : hareShock);
        hareBody.SetPropertyBlock(hareFace, hareFaceSlot);
        view.transform.SetPositionAndRotation(forestViewPosition, Quaternion.Euler(forestViewAngles));
    }

    private void DrawEating(float t)
    {
        wrapCamera.fieldOfView = WitchFov;
        wrap.speed = 0f;   // 시각을 직접 정한다
        wrap.Play(0, 0, Mathf.Min(t / WrapSeconds, 0.9999f));
        wrap.Update(0f);   // 이번 프레임에 바로 그 모습이 되게
        foreach (Line line in mayo)
            line.Show(Mathf.InverseLerp(EatenTimeline.MayoStarts, EatenTimeline.MayoEnds, t));
        foreach (Line line in chili)
            line.Show(Mathf.InverseLerp(EatenTimeline.ChiliStarts, EatenTimeline.ChiliEnds, t));

        if (t >= EatenTimeline.Evil)
            witch.ShowFace(t < EatenTimeline.MouthOpens ? evilFace : eatFace);
        float open = t < EatenTimeline.MouthOpens ? 0f : Overshoot((t - EatenTimeline.MouthOpens) / 0.28f);
        mouth.gameObject.SetActive(open > 0.05f);
        float chew = 1f + 0.03f * Mathf.Sin(t * 26f) * Mathf.Clamp01((t - 4.95f) * 5f);
        mouth.position = FromWitch(LipTop);
        mouth.localScale = new Vector3(0.55f + 0.45f * open, open * chew, 1f);

        MoveView(t);
    }

    // 게임 화면에서 마녀의 얼굴 앞으로 다가가고(처음 1초쯤), 끝에는 벌린 입속으로 빨려 들어간다.
    private void MoveView(float t)
    {
        float hat = FarShare + 0.05f * Smooth((t - 1.05f) / 3.5f);
        float gap = HatWidth / hat * LensRatio - LipToHat;   // 입술에서 카메라까지
        float suck = Mathf.Pow(Mathf.Clamp01((t - EatenTimeline.SuckStarts) / 0.97f), 1.5f);
        gap *= Mathf.Pow(SwallowDistance / gap, suck);
        float height = Mathf.Lerp(FaceHeight, LipTop.z - MouthHeight * 0.34f, Smooth((t - 4.6f) / 1.1f));

        float shake = t >= EatenTimeline.BreadCloses ? 0.01f * Mathf.Exp(-(t - EatenTimeline.BreadCloses) * 9f) : 0f;
        Vector3 at = FromWitch(new Vector3(Jitter(shake), LipTop.y - gap, height + Jitter(shake)));
        Quaternion look = Quaternion.LookRotation(FromWitch(Vector3.up) - FromWitch(Vector3.zero), Vector3.up);   // 시안의 +y: 마녀를 마주 본다

        float near = Smooth((t - 0.2f) / 0.85f);
        view.transform.SetPositionAndRotation(Vector3.Lerp(homePosition, at, near), Quaternion.Slerp(homeRotation, look, near));
        view.fieldOfView = Mathf.Lerp(homeFov, WitchFov, near);
        float toMouth = Vector3.Distance(view.transform.position, mouth.position);
        view.nearClipPlane = Mathf.Clamp(toMouth * 0.4f, 0.005f, homeNear);
    }

    // 시안의 자리(앞이 -y, 위가 z) → 월드. 모델을 가져올 때 (x, y, z)가 (-x, z, -y)로 바뀐다
    private Vector3 FromWitch(Vector3 at) => witchModel.transform.TransformPoint(new Vector3(-at.x, at.z, -at.y));

    private static float Jitter(float size) => UnityEngine.Random.Range(-size, size);
    private static float Smooth(float share) => Mathf.SmoothStep(0f, 1f, share);

    // 조금 지나쳤다가 제자리로 온다
    private static float Overshoot(float share)
    {
        float left = Mathf.Clamp01(share) - 1f;
        return 1f + 2.7f * left * left * left + 1.7f * left * left;
    }
}

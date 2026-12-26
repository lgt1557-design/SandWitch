using UnityEngine;
using UnityEngine.UI;

// 튜토리얼이 끝나고 주인공이 어지러워하다 쓰러지는 장면: 화면이 점점 크게 휘청거리며 어두워지고, 끝에 옆으로 넘어간다.
// 보여 주기만 한다. 언제 시작하고 끝나는지는 PlaytestRun이 정한다. 끝나면 첫 대화(WitchTalkView)가 검은 화면을 이어받는다.
[DefaultExecutionOrder(-10)]   // 카메라를 제자리에 돌려놓은 다음에 대화창이 그 자리를 기억하게
[RequireComponent(typeof(RectTransform))]
public class FaintScene : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;

    [Header("휘청거리기")]
    [Tooltip("좌우로 기우는 각도")]
    [SerializeField] private float roll = 8f;                  // TODO(임시)
    [Tooltip("고개가 도는 각도: 위아래, 좌우")]
    [SerializeField] private Vector2 turn = new Vector2(1f, 4f);   // TODO(임시)
    [Tooltip("몸이 옆으로 밀리는 거리(m)")]
    [SerializeField] private float drift = 0.25f;              // TODO(임시)
    [Tooltip("이만큼 당겨 본다(시야각). 기울어도 방 바깥이 보이지 않게")]
    [SerializeField] private float zoom = 6f;
    [Tooltip("한 번 휘청하는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.1f)] private float swaySeconds = 2.2f;   // TODO(임시)

    [Header("쓰러지기")]
    [Tooltip("전체에서 이만큼 지나면 쓰러지기 시작한다")]
    [SerializeField, Range(0f, 0.95f)] private float fallsAt = 0.68f;
    [SerializeField] private float fallRoll = 50f;
    [SerializeField] private float fallDrop = 0.5f;

    private Camera view;
    private Image black;
    private bool showing;
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private float homeFov;

    private void Awake()
    {
        view = Camera.main;
        var rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        black = TempUi.CreateImage(transform, "Black", Vector2.zero, Vector2.zero, Color.black);
        black.rectTransform.anchorMin = Vector2.zero;
        black.rectTransform.anchorMax = Vector2.one;
        black.enabled = false;
    }

    private void LateUpdate()
    {
        bool on = run.State == PlaytestState.Fainting;
        if (on && !showing)
        {
            view.transform.GetPositionAndRotation(out homePosition, out homeRotation);
            homeFov = view.fieldOfView;
        }
        if (on)
            Draw(run.StateSeconds, Mathf.Clamp01(run.StateSeconds / run.Rules.FaintSeconds));
        else if (showing)
        {
            view.transform.SetPositionAndRotation(homePosition, homeRotation);
            view.fieldOfView = homeFov;
        }
        showing = black.enabled = on;
    }

    private void Draw(float seconds, float share)
    {
        float dizzy = Mathf.SmoothStep(0f, 1f, share / 0.55f);
        float wave = seconds * 2f * Mathf.PI / swaySeconds;
        float fall = Mathf.Clamp01((share - fallsAt) / (0.95f - fallsAt));
        fall *= fall;

        Vector3 aside = homeRotation * Vector3.right * (Mathf.Sin(wave) * drift * dizzy);
        view.transform.position = homePosition + aside + Vector3.down * (fallDrop * fall + 0.06f * dizzy * Mathf.Abs(Mathf.Sin(wave)));
        view.transform.rotation = homeRotation * Quaternion.Euler(
            Mathf.Sin(wave * 0.73f) * turn.x * dizzy,
            Mathf.Sin(wave * 0.6f) * turn.y * dizzy,
            Mathf.Sin(wave) * -roll * dizzy - fallRoll * fall);
        view.fieldOfView = homeFov - dizzy * (zoom + 1.5f * Mathf.Sin(wave * 0.5f));

        // 눈이 감겼다 떠지듯 출렁이며 어두워지다가, 쓰러지며 완전히 깜깜해진다
        float dark = 0.95f * share + 0.14f * dizzy * Mathf.Sin(wave * 1.3f);
        black.color = new Color(0f, 0f, 0f, Mathf.Clamp01(Mathf.Max(dark, Mathf.SmoothStep(0f, 1f, (share - fallsAt) / (0.93f - fallsAt)))));
    }
}

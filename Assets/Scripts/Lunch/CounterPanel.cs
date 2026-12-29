using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// 조리대가 화면 왼쪽에서 밀려 나온다. 조리대에 서 있는 동안만 나와 있다. 보여 주기만 하고, 키는 다 나오기를 기다리지 않는다.
// 조리대는 매장에서 멀리 떨어진 곳에 따로 있고, 전용 카메라가 배경이 투명한 그림에 그려 화면 왼쪽에 얹는다.
// 그래서 주문서와 조리대 사이로는 뒤의 매장이 그대로 보인다.
public class CounterPanel : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private Camera view;
    [Tooltip("조리대 그림. 통의 글자보다 뒤, 매장의 손님 표시보다 앞에 있어야 한다")]
    [SerializeField] private RawImage picture;
    [Tooltip("주문서와 인내심처럼 함께 밀려 나오는 UI")]
    [SerializeField] private RectTransform content;
    [Tooltip("화면 너비에서 조리대가 차지하는 만큼")]
    [SerializeField, Range(0.1f, 0.5f)] private float width = 0.25f;   // 사용자가 정함(2026-12-29): 사분의 일 정도
    [SerializeField, Min(0.01f)] private float slideSeconds = 0.22f;   // TODO(임시)

    private RenderTexture drawn;
    private float slid;   // 0 숨음, 1 다 나옴

    private void Awake()
    {
        Fill(content);
        Fill(picture.rectTransform);
        picture.raycastTarget = false;
        view.allowHDR = false;   // HDR 그림에는 투명도를 담을 자리가 없다
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = Color.clear;
        Place();
    }

    private void OnDestroy() => Release();

    private void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(width, 1f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // 통의 글자(LateUpdate)보다 먼저 움직인다
    private void Update()
    {
        slid = Mathf.MoveTowards(slid, run.IsWorking && run.AtCounter ? 1f : 0f, Time.deltaTime / slideSeconds);
        Place();
    }

    private void Place()
    {
        float shown = 1f - (1f - slid) * (1f - slid);   // 처음에 확 나오고 끝에서 느려진다
        content.anchoredPosition = new Vector2((shown - 1f) * content.rect.width, 0f);
        picture.enabled = view.enabled = shown > 0f;
        if (!view.enabled)
            return;

        Fit();
        // 그림은 제자리에 두고 그 안의 조리대를 왼쪽으로 민다. 통의 글자가 카메라에게 자리를 물으므로 함께 밀린다.
        Matrix4x4 slide = Matrix4x4.Translate(new Vector3(-2f * (1f - shown), 0f, 0f));
        view.projectionMatrix = slide * Matrix4x4.Perspective(view.fieldOfView, (float)drawn.width / drawn.height, view.nearClipPlane, view.farClipPlane);
    }

    // 그림의 한 점이 화면의 한 점이 되게 크기를 맞춘다
    private void Fit()
    {
        int wide = Mathf.Max(1, Mathf.RoundToInt(width * Screen.width)), high = Mathf.Max(1, Screen.height);
        if (drawn != null && drawn.width == wide && drawn.height == high)
            return;
        Release();
        drawn = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32) { name = "Counter", antiAliasing = Mathf.Max(1, UniversalRenderPipeline.asset.msaaSampleCount) };
        view.targetTexture = drawn;
        picture.texture = drawn;
    }

    private void Release()
    {
        if (drawn == null)
            return;
        if (view != null)
            view.targetTexture = null;
        drawn.Release();
        Destroy(drawn);
        drawn = null;
    }
}

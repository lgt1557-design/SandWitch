using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 주문서를 가리는 벌레의 그림. 보여 주기만 한다. 무엇을 가리는지는 PlaytestRun의 TicketBug에서, 자리는 TicketView에서 읽는다.
// 키를 가리면 동그란 벌레 한 마리, 개수를 가리면 줄 끝까지 덮는 애벌레. 길이로 개수를 알 수 없게 한다.
// 주문서 옆에는 내쫓는 키가 꾹꾹 눌리는 노란 버튼으로 뜬다. 재료 키(갈색)와 헷갈리지 않게 색이 다르다. (구현 중 결정 2026-12-23)
// TODO(임시): 그림은 코드로 그린 동그라미. 재미를 확인한 뒤에 제대로 만든다.
[RequireComponent(typeof(RectTransform))]
public class TicketBugView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private TicketView ticket;
    [SerializeField] private Font font;

    [Header("모양 (임시)")]
    [SerializeField] private Color bodyColor = new Color(0.45f, 0.68f, 0.22f);
    [SerializeField] private Color otherBodyColor = new Color(0.36f, 0.57f, 0.18f);
    [Tooltip("가릴 자리보다 얼마나 크게 그리나 (배)")]
    [SerializeField, Min(1f)] private float cover = 1.35f;
    [Tooltip("기어 오고 달아나는 시간(초)")]
    [SerializeField, Min(0.01f)] private float moveSeconds = 0.25f;
    [SerializeField, Min(0f)] private float moveDistance = 220f;
    [SerializeField, Min(0f)] private float wiggle = 2f;

    [SerializeField] private PromptKeyStyle key = new PromptKeyStyle();

    private readonly List<Image> parts = new List<Image>();   // 몸통 마디들. 모자라면 더 만들고 남으면 끈다
    private readonly Vector3[] corners = new Vector3[4];
    private Sprite bodySprite;
    private Sprite headSprite;
    private PromptKey promptKey;   // 내쫓는 키
    private TicketBug shown;
    private float sinceShown;
    private float sinceChased;
    private int used;
    private float keyY;    // 내쫓는 키 버튼의 높이: 벌레가 있는 줄

    // 안내: 벌레가 와서 첫 재료의 키를, 다음에는 개수를 가리고, [ 에 달아나는 시범을 되풀이한다 (초)
    private const float LessonSeconds = 3.2f;
    private const float LessonChaseAt = 2.3f;

    public bool LessonChasing { get; private set; }   // 시범에서 [ 가 눌린 순간. 안내 화면 제목의 키가 같이 눌린다
    // 주문서 오른쪽에 뜨는 내쫓는 키가 차지하는 너비
    public float KeyRoom => key.Size * 1.5f;

    private void Awake()
    {
        bodySprite = MakeCircle(false);
        headSprite = MakeCircle(true);
        promptKey = PromptKey.Create(transform, TicketBug.ChaseKey, font, key);
    }

    // 주문서가 그 프레임의 배치를 마친 뒤에 자리를 읽는다. 먼저 읽으면 다시 그린 주문서에서 한 프레임 어긋난다.
    private void OnEnable() => Canvas.willRenderCanvases += Draw;
    private void OnDisable() => Canvas.willRenderCanvases -= Draw;

    private void OnDestroy()
    {
        foreach (Sprite made in new[] { bodySprite, headSprite })
        {
            Destroy(made.texture);
            Destroy(made);
        }
    }

    private void Draw()
    {
        if (run.Guide == PlaytestGuide.Bugs)
        {
            DrawLesson();
            return;
        }
        LessonChasing = false;
        TicketBug bug = run.Bug;
        if (bug != shown)
        {
            shown = bug;
            sinceShown = sinceChased = 0f;
        }
        bool here = bug != null && bug.Appeared && sinceChased < moveSeconds;
        if (here)
        {
            sinceShown += Time.deltaTime;
            if (bug.Chased)
                sinceChased += Time.deltaTime;
        }
        DrawOn(here, here ? bug.Line : 0, here && bug.HidesCount, here && bug.Chased);
    }

    private void DrawLesson()
    {
        float passed = run.LessonSeconds;
        sinceShown = Mathf.Repeat(passed, LessonSeconds);
        LessonChasing = sinceShown >= LessonChaseAt;
        sinceChased = Mathf.Max(0f, sinceShown - LessonChaseAt);
        DrawOn(sinceChased < moveSeconds, 0, Mathf.FloorToInt(passed / LessonSeconds) % 2 == 1, LessonChasing);
    }

    private void DrawOn(bool here, int line, bool hidesCount, bool chased)
    {
        used = 0;
        if (here)
        {
            float away = Mathf.Max(1f - sinceShown / moveSeconds, sinceChased / moveSeconds);   // 1이면 멀리, 0이면 제자리
            Vector2 offset = new Vector2(moveDistance, 0f) * (Mathf.Clamp01(away) * Mathf.Clamp01(away));
            foreach (RectTransform spot in ticket.SpotsOf(line, hidesCount))
                if (spot != null)
                {
                    Rect rect = LocalRect(spot);
                    DrawBug(rect, offset, 1f - Mathf.Clamp01(away));
                    keyY = rect.center.y;
                }
        }
        for (int i = used; i < parts.Count; i++)
            parts[i].gameObject.SetActive(false);

        if (used > 0)
            promptKey.Show(new Vector2(LocalRect(ticket.Paper).xMax + key.Size * 0.75f, keyY), sinceShown, held: chased, alpha: 1f - Mathf.Clamp01(sinceChased / moveSeconds));
        else
            promptKey.Hide();
    }

    // 자리를 왼쪽에서 오른쪽까지 마디로 덮는다. 마디끼리 겹쳐서 틈이 없다.
    private void DrawBug(Rect rect, Vector2 offset, float alpha)
    {
        float size = rect.height * cover;
        int count = Mathf.Max(1, Mathf.CeilToInt(rect.width / (rect.height * 0.6f)));
        // 긴 자리(개수)는 왼쪽 끝을 넘지 않게: 바로 왼쪽에 있는 키까지 가리지 않으려고
        float first = rect.xMin + (rect.width > size ? size * 0.5f : rect.height * 0.3f);
        for (int i = 0; i < count; i++)
        {
            if (used == parts.Count)
                parts.Add(TempUi.CreateImage(transform, "Part", Vector2.zero, Vector2.zero, Color.white));
            Image part = parts[used++];
            part.gameObject.SetActive(true);
            part.sprite = i == 0 ? headSprite : bodySprite;
            Color color = i % 2 == 0 ? bodyColor : otherBodyColor;
            color.a = alpha;
            part.color = color;
            part.rectTransform.sizeDelta = new Vector2(size, size);
            float x = count == 1 ? rect.center.x : Mathf.Lerp(first, rect.xMax - rect.height * 0.3f, (float)i / (count - 1));
            float y = rect.center.y + Mathf.Sin(Time.time * 7f + i * 0.9f) * wiggle;
            part.rectTransform.anchoredPosition = new Vector2(x, y) + offset;
            part.transform.SetSiblingIndex(Mathf.Max(0, count - 1 - i));   // 머리가 맨 위
        }
    }

    private Rect LocalRect(RectTransform target)
    {
        target.GetWorldCorners(corners);
        Vector2 min = transform.InverseTransformPoint(corners[0]);
        Vector2 max = min;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 corner = transform.InverseTransformPoint(corners[i]);
            min = Vector2.Min(min, corner);
            max = Vector2.Max(max, corner);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // 테두리가 어두운 흰 동그라미. 머리에는 눈이 있다. 색은 Image가 입힌다.
    private static Sprite MakeCircle(bool eyes)
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Vector2.Distance(p, Vector2.one * size / 2f);
                float shade = d > 57f ? 0.45f : 1f;
                if (eyes)
                    foreach (float eyeX in new[] { 42f, 82f })
                    {
                        float e = Vector2.Distance(p, new Vector2(eyeX, 74f));
                        shade = e < 15f ? 0.05f : shade;
                    }
                pixels[y * size + x] = new Color(shade, shade, shade, Mathf.Clamp01(63f - d));
            }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}

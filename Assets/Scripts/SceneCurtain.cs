using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 화면을 까맣게 덮고 다른 씬으로 넘어간 뒤 다시 걷는다. 씬을 넘어 살아 있다가 스스로 사라진다. 씬에 미리 둘 것이 없다.
public class SceneCurtain : MonoBehaviour
{
    private const float OpenSeconds = 0.6f;   // TODO(임시)
    private const float LongestStep = 0.05f;  // 씬을 여느라 멈춘 시간을 한 번에 세지 않게(초)

    private Image black;

    // closeSeconds: 까매지는 시간(초). 0이면 바로 까맣다
    public static void Go(string scene, float closeSeconds)
    {
        var go = new GameObject("SceneCurtain", typeof(Canvas));
        DontDestroyOnLoad(go);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        var curtain = go.AddComponent<SceneCurtain>();
        curtain.black = TempUi.CreateImage(go.transform, "Black", Vector2.zero, Vector2.zero, Color.clear);
        curtain.black.rectTransform.anchorMin = Vector2.zero;
        curtain.black.rectTransform.anchorMax = Vector2.one;
        curtain.StartCoroutine(curtain.Move(scene, closeSeconds));
    }

    private IEnumerator Move(string scene, float closeSeconds)
    {
        yield return Fade(0f, 1f, closeSeconds);
        SceneManager.LoadScene(scene);
        yield return null;   // 씬은 다음 프레임에 열린다
        yield return null;   // 새 씬의 카메라와 방이 제 모습을 잡는 프레임
        yield return Fade(1f, 0f, OpenSeconds);
        Destroy(gameObject);
    }

    // 일시정지로 시간이 멈춰 있어도 움직인다
    private IEnumerator Fade(float from, float to, float seconds)
    {
        for (float passed = 0f; passed < seconds; passed += Mathf.Min(Time.unscaledDeltaTime, LongestStep))
        {
            black.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, passed / seconds));
            yield return null;
        }
        black.color = new Color(0f, 0f, 0f, to);
    }
}

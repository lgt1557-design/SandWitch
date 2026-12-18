using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

// 영상 장면 (프롤로그처럼 인게임으로 보여 주기 어려운 장면, AI 영상). (기획서 3.0)
// 화면 전체를 검게 덮고 영상을 튼다. Tab으로 건너뛴다.
// 영상이 아직 없으면 검은 화면 위에 글 노드를 대화창으로 보여 준다(대화창이 이 화면보다 앞에 그려져야 한다).
public class VideoBeatView : MonoBehaviour
{
    [SerializeField] private StoryDialogue dialogue;
    [Tooltip("화면 전체를 덮는 검은 판")]
    [SerializeField] private GameObject screen;
    [SerializeField] private RawImage videoImage;
    [SerializeField] private VideoPlayer player;

    private InputAction skipAction;
    private bool skipped;
    private bool clipFailed;

    private void Awake()
    {
        skipAction = new InputAction("VideoSkip", InputActionType.Button, "<Keyboard>/tab");
        skipAction.performed += _ => skipped = true;
        screen.SetActive(false);
    }

    private void OnDestroy() => skipAction.Dispose();

    public IEnumerator Play(VideoClip clip, string fallbackNode)
    {
        screen.SetActive(true);
        clipFailed = false;
        if (clip != null)
            yield return PlayClip(clip);
        if (clip == null || clipFailed)   // 영상이 없거나 틀 수 없으면 글로 대신한다
        {
            videoImage.enabled = false;
            dialogue.Play(fallbackNode);
            yield return new WaitWhile(() => dialogue.IsTalking);
        }
        screen.SetActive(false);
    }

    private void OnVideoError(VideoPlayer _, string message)
    {
        Debug.LogError($"[영상] 틀 수 없습니다: {message}", this);
        clipFailed = true;
    }

    private IEnumerator PlayClip(VideoClip clip)
    {
        player.errorReceived += OnVideoError;
        var texture = new RenderTexture((int)clip.width, (int)clip.height, 0);
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = texture;
        player.clip = clip;
        player.isLooping = false;
        videoImage.texture = texture;
        videoImage.enabled = true;

        player.Prepare();
        yield return new WaitUntil(() => player.isPrepared || clipFailed);
        if (!clipFailed)
        {
            bool finished = false;
            void OnFinished(VideoPlayer _) => finished = true;
            player.loopPointReached += OnFinished;
            skipped = false;
            skipAction.Enable();
            player.Play();
            yield return new WaitUntil(() => skipped || finished || clipFailed);
            skipAction.Disable();
            player.loopPointReached -= OnFinished;
        }

        player.errorReceived -= OnVideoError;
        player.Stop();
        player.targetTexture = null;
        videoImage.texture = null;
        texture.Release();
        Destroy(texture);
    }
}

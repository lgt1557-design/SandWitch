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
        if (clip == null)
        {
            videoImage.enabled = false;
            dialogue.Play(fallbackNode);
            yield return new WaitWhile(() => dialogue.IsTalking);
        }
        else
        {
            yield return PlayClip(clip);
        }
        screen.SetActive(false);
    }

    private IEnumerator PlayClip(VideoClip clip)
    {
        var texture = new RenderTexture((int)clip.width, (int)clip.height, 0);
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = texture;
        player.clip = clip;
        player.isLooping = false;
        videoImage.texture = texture;
        videoImage.enabled = true;

        player.Prepare();
        yield return new WaitUntil(() => player.isPrepared);
        bool finished = false;
        void OnFinished(VideoPlayer _) => finished = true;
        player.loopPointReached += OnFinished;
        skipped = false;
        skipAction.Enable();
        player.Play();
        yield return new WaitUntil(() => skipped || finished);
        skipAction.Disable();
        player.loopPointReached -= OnFinished;

        player.Stop();
        player.targetTexture = null;
        videoImage.texture = null;
        texture.Release();
        Destroy(texture);
    }
}

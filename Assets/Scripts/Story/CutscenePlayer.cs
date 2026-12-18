using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// 컷신을 트는 사람: 필요하면 컷신 씬을 겹쳐 불러오고(밤 전투와 같은 방식), 매장 카메라를 끄고, 컷신이 끝나면 되돌린다.
// 컷신 안의 움직임과 대사 시점은 Cutscene(Timeline)이 정한다.
public class CutscenePlayer : MonoBehaviour
{
    [SerializeField] private StoryDialogue dialogue;
    [Tooltip("컷신 동안 끄는 매장 카메라")]
    [SerializeField] private Camera dayCamera;

    public IEnumerator Play(string sceneName, string cutsceneId)
    {
        bool loadScene = !string.IsNullOrEmpty(sceneName);
        if (loadScene)
        {
            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (!SceneManager.GetSceneByName(sceneName).isLoaded)
            {
                // 이름이 틀렸거나 Build Settings에 없는 씬: 이 장면만 건너뛰고 이야기를 이어 간다
                Debug.LogError($"[컷신] 씬 '{sceneName}'을 불러오지 못했습니다. 이름과 Build Settings를 확인하세요.", this);
                yield break;
            }
        }

        Cutscene cutscene = FindObjectsByType<Cutscene>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(found => found.Id == cutsceneId);
        if (cutscene == null)
        {
            Debug.LogError($"[컷신] id가 '{cutsceneId}'인 컷신을 찾지 못했습니다.", this);
        }
        else
        {
            cutscene.gameObject.SetActive(true);
            dayCamera.enabled = false;
            cutscene.Begin(dialogue);
            yield return new WaitWhile(() => cutscene.IsPlaying);
            dayCamera.enabled = true;
            if (!loadScene)
                cutscene.gameObject.SetActive(false);   // 매장 안 컷신의 대역(캡슐)은 끝나면 숨긴다
        }

        if (loadScene)
            yield return SceneManager.UnloadSceneAsync(sceneName);
    }
}

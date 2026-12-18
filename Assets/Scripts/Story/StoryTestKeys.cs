using UnityEngine;
using UnityEngine.InputSystem;

// TODO(임시): 대화창 시험용. 1장 사건 순서표가 생기면 지운다. 출시 빌드에서는 동작하지 않는다.
// 시작할 때 시험 대화 한 번, F7 = 시험 대화 다시, F8 = 일하는 중 안내 한 번.
public class StoryTestKeys : MonoBehaviour
{
    [SerializeField] private StoryDialogue story;
    [SerializeField] private string storyNode = "Test";
    [SerializeField] private string tipNode = "Tip_Test";
    [SerializeField] private bool playOnStart = true;

    private void Start()
    {
        if (playOnStart && Debug.isDebugBuild)
            story.Play(storyNode);
    }

    private void Update()
    {
        if (!Debug.isDebugBuild || Keyboard.current == null)
            return;
        if (Keyboard.current.f7Key.wasPressedThisFrame)
            story.Play(storyNode);
        if (Keyboard.current.f8Key.wasPressedThisFrame)
            story.ShowTip(tipNode);
    }
}

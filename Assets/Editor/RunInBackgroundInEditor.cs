using UnityEngine;

// 에디터에서 Play 중일 때, Unity 창이 뒤에 있거나 내려가 있어도 게임이 멈추지 않게 한다.
// Claude가 Unity MCP로 확인하는 동안 작업이 끊기지 않게 하려는 것이다.
// Editor 폴더에 있어 출시 빌드에는 들어가지 않는다. 빌드의 동작은 Player Settings의 Run In Background가 정한다.
internal static class RunInBackgroundInEditor
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply() => Application.runInBackground = true;
}

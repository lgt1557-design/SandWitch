using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 화면 가운데의 조리대에 필요한 연결을 씬 Lunch에 넣는다(메뉴 Sandwich > 가운데 조리대를 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/가게_초안.md 7장)
// 연결만 고치고 Inspector에서 바꾼 값과 조리대 모델은 그대로 둔다. 여러 번 눌러도 결과가 같다. 조리대 모델을 바꾼 뒤에도 다시 누른다.
public static class CounterCenterSetup
{
    [MenuItem("Sandwich/가운데 조리대를 씬에 넣기")]
    private static void AddToScene()
    {
        var panel = Object.FindFirstObjectByType<CounterPanel>();
        var areas = Object.FindFirstObjectByType<AreaCamera>();
        var signs = Object.FindFirstObjectByType<GuestSignView>(FindObjectsInactive.Include);
        var todoSign = Object.FindFirstObjectByType<TodoSignView>(FindObjectsInactive.Include);
        CounterKeyGrid[] counters = Object.FindObjectsByType<CounterKeyGrid>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(each => each.Zone).ToArray();
        SandwichBoard board = Object.FindObjectsByType<SandwichBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(IsPlayersMeat);
        if (panel == null || areas == null || signs == null || todoSign == null || counters.Length == 0 || board == null)
        {
            Debug.LogError("[가운데 조리대] Lunch 씬을 먼저 열어 주세요. 열려 있다면 \"구역 카메라를 씬에 넣기\"를 먼저 눌러 주세요.");
            return;
        }

        using (var edit = new SerializedObject(panel))
        {
            SerializedProperty list = edit.FindProperty("counters");
            list.arraySize = counters.Length;
            for (int i = 0; i < counters.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = counters[i];
            edit.FindProperty("bread").objectReferenceValue = board.transform;
            edit.ApplyModifiedProperties();
        }
        Link(signs, ("panel", panel), ("areas", areas));
        Link(todoSign, ("panel", panel));
        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Debug.Log("[가운데 조리대] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // 플레이어가 고기를 쌓는 도마. 야채 도마도 같은 자리에 겹쳐 있다
    private static bool IsPlayersMeat(SandwichBoard board)
    {
        using var read = new SerializedObject(board);
        return read.FindProperty("maker").objectReferenceValue != null && read.FindProperty("zone").intValue == (int)ZoneType.Meat;
    }

    private static void Link(Object target, params (string field, Object value)[] links)
    {
        using var edit = new SerializedObject(target);
        foreach ((string field, Object value) in links)
            edit.FindProperty(field).objectReferenceValue = value;
        edit.ApplyModifiedProperties();
    }
}

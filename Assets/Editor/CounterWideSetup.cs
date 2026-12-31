using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게의 조리대를 15칸으로 넓힌다(메뉴 Sandwich > 15칸 조리대를 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/레시피와_칸_제안.md 4장)
// 몸통을 넓은 모형으로 바꾸고, 꺼 두었던 T G B 통과 뚜껑의 그림을 켜고, 빵과 카메라를 새 가운데로 옮긴다. 통의 자리는 그대로다. 여러 번 눌러도 결과가 같다.
public static class CounterWideSetup
{
    private const string UndoName = "15칸 조리대";
    private const string Art = "Assets/_Project/Art/Props/Counter_15Low/";
    private const string RulesPath = "Assets/_Project/Data/Lunch/LunchRules.asset";
    private const int Bins = 15;
    private const float BreadX = 0.6955f;       // 새 몸통의 가운데(조리대 안에서의 자리). counter_low_export.py가 알려 준 값
    private const float PanelWidth = 0.305f;    // TODO(임시): 화면에서 차지하는 너비. 12칸의 0.25를 몸통의 폭만큼 늘리고 외곽선이 잘리지 않게 조금 더했다

    [MenuItem("Sandwich/15칸 조리대를 씬에 넣기")]
    private static void AddToScene()
    {
        var panel = Object.FindFirstObjectByType<CounterPanel>();
        CounterKeyGrid[] counters = Object.FindObjectsByType<CounterKeyGrid>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (panel == null || counters.Length == 0)
        {
            Debug.LogError("[15칸 조리대] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        // 바꾸기 전에 다 있는지 본다. 반만 넣은 씬을 남기지 않는다
        PlaytestLevel level = AssetDatabase.LoadAssetAtPath<LunchRules>(RulesPath).Level;
        if (level.BinCount != Bins)
        {
            Debug.LogError($"[15칸 조리대] 가게가 아직 {level.BinCount}칸 판을 씁니다. LunchRules의 Orders > Bins를 \"가게 15칸\" 판의 번호로 바꿔 주세요.");
            return;
        }
        Mesh body = AssetDatabase.LoadAllAssetsAtPath(Art + "Prop_Counter15Low.fbx").OfType<Mesh>().FirstOrDefault();
        var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "M_Counter15Low.mat");
        using var panelEdit = new SerializedObject(panel);
        var view = panelEdit.FindProperty("view").objectReferenceValue as Camera;
        Transform[] boards = counters.Select(counter => counter.transform.Find("Board")).ToArray();
        MeshFilter[] bodies = counters.Select(counter => counter.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(part => part.name == "Body")).ToArray();
        if (body == null || material == null || view == null || boards.Contains(null) || bodies.Contains(null))
        {
            Debug.LogError($"[15칸 조리대] 모형({Art}), 조리대 카메라, 조리대의 Body와 Board 가운데 없는 것이 있습니다.");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();
        HashSet<string> open = level.Keys.Select(key => key.ToString()).ToHashSet();
        for (int i = 0; i < counters.Length; i++)
        {
            MeshFilter filter = bodies[i];
            Change(filter, () => filter.sharedMesh = body);
            var shape = filter.GetComponent<MeshRenderer>();
            Change(shape, () => shape.sharedMaterials = new[] { material });
            foreach (Renderer part in counters[i].GetComponentsInChildren<Renderer>(true).Where(part => part.name.StartsWith("Bin_") || part.name.StartsWith("Lid_")))
                Change(part, () => part.enabled = open.Contains(part.name.Split('_').Last()));
            Transform board = boards[i];
            Change(board, () => board.localPosition = new Vector3(BreadX, board.localPosition.y, board.localPosition.z));
        }
        // 카메라는 빵과 나란히 서서 넓어진 조리대의 가운데를 본다
        Change(view.transform, () => view.transform.position = new Vector3(boards[0].position.x, view.transform.position.y, view.transform.position.z));
        panelEdit.FindProperty("width").floatValue = PanelWidth;
        panelEdit.ApplyModifiedProperties();
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Debug.Log("[15칸 조리대] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static void Change(Object target, System.Action change)
    {
        Undo.RecordObject(target, UndoName);
        change();
        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
}

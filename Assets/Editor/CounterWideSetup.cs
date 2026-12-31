using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 가게의 조리대를 재료를 따라 넓어지는 것으로 바꾼다(메뉴 Sandwich > 넓어지는 조리대를 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/조리대와_메뉴_계획.md)
// 몸통을 이어 붙이는 조각으로 바꾸고 CounterRows를 잇는다. 몇 칸을 보일지는 게임을 켰을 때 CounterRows가 정하므로, 에디터에서는 오른쪽 끝이 없는 9칸으로 보인다. 여러 번 눌러도 결과가 같다.
public static class CounterWideSetup
{
    private const string UndoName = "넓어지는 조리대";
    private const string Art = "Assets/_Project/Art/Props/Counter_Rows/";
    private const string RulesPath = "Assets/_Project/Data/Lunch/LunchRules.asset";
    private const int Columns = 6;              // 다 열렸을 때 한 줄의 칸
    private const float PanelWidth = 0.36f;     // TODO(임시): 18칸이 화면에서 차지하는 너비. CounterPanel이 CounterRows.ScreenWidth를 따라가게 되면 그것이 정한다

    [MenuItem("Sandwich/넓어지는 조리대를 씬에 넣기")]
    private static void AddToScene()
    {
        var panel = Object.FindFirstObjectByType<CounterPanel>();
        var run = Object.FindFirstObjectByType<LunchRun>();
        CounterKeyGrid[] counters = Object.FindObjectsByType<CounterKeyGrid>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(each => each.Zone).ToArray();
        if (panel == null || run == null || counters.Length == 0)
        {
            Debug.LogError("[넓어지는 조리대] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        // 바꾸기 전에 다 있는지 본다. 반만 넣은 씬을 남기지 않는다
        PlaytestLevel level = AssetDatabase.LoadAssetAtPath<LunchRules>(RulesPath).Level;
        if (level.BinCount != Columns * 3)
        {
            Debug.LogError($"[넓어지는 조리대] 가게가 아직 {level.BinCount}칸 판을 씁니다. LunchRules의 Orders > Bins를 \"가게 18칸\" 판의 번호로 바꿔 주세요.");
            return;
        }
        Dictionary<string, Mesh> meshes = AssetDatabase.LoadAllAssetsAtPath(Art + "Prop_CounterRows.fbx").OfType<Mesh>().ToDictionary(mesh => mesh.name);
        Mesh Piece(string name) => meshes.TryGetValue("Counter_" + name, out Mesh mesh) ? mesh : null;
        Mesh start = Piece("Start"), end = Piece("End");
        Mesh[] rows = Enumerable.Range(4, Columns - 3).Select(n => Piece("Row" + n)).ToArray();
        var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "M_CounterRows.mat");
        using var panelEdit = new SerializedObject(panel);
        var view = panelEdit.FindProperty("view").objectReferenceValue as Camera;
        Transform[] boards = counters.Select(counter => counter.transform.Find("Board")).ToArray();
        MeshFilter[] bodies = counters.Select(counter => counter.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(part => part.name == "Body")).ToArray();
        if (start == null || end == null || rows.Contains(null) || material == null || view == null || boards.Contains(null) || bodies.Contains(null))
        {
            Debug.LogError($"[넓어지는 조리대] 모형({Art}), 조리대 카메라, 조리대의 Body와 Board 가운데 없는 것이 있습니다.");
            return;
        }
        if (!start.isReadable || !end.isReadable || rows.Any(row => !row.isReadable))
        {
            Debug.LogError("[넓어지는 조리대] Prop_CounterRows.fbx의 Read/Write를 켜 주세요. 게임 중에 조각을 이어 붙이려면 필요합니다.");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();
        HashSet<string> keys = level.Keys.Select(key => key.ToString()).ToHashSet();
        for (int i = 0; i < counters.Length; i++)
        {
            MeshFilter filter = bodies[i];
            Change(filter, () => filter.sharedMesh = start);
            var shape = filter.GetComponent<MeshRenderer>();
            Change(shape, () => shape.sharedMaterials = new[] { material });
            // 18칸까지는 다 켜 둔다. 게임을 켜면 CounterRows가 안 열린 줄을 끈다
            foreach (Renderer part in counters[i].GetComponentsInChildren<Renderer>(true).Where(part => part.name.StartsWith("Bin_") || part.name.StartsWith("Lid_")))
                Change(part, () => part.enabled = keys.Contains(part.name.Split('_').Last()));
        }
        CounterRows wide = panel.GetComponent<CounterRows>();
        if (wide == null)
            wide = Undo.AddComponent<CounterRows>(panel.gameObject);
        Link(wide, ("run", run), ("view", view), ("start", start), ("end", end));
        using (var edit = new SerializedObject(wide))
        {
            Fill(edit.FindProperty("counters"), counters);
            Fill(edit.FindProperty("bodies"), bodies);
            Fill(edit.FindProperty("boards"), boards);
            Fill(edit.FindProperty("rows"), rows);
            edit.ApplyModifiedProperties();
        }
        panelEdit.FindProperty("width").floatValue = PanelWidth;
        panelEdit.ApplyModifiedProperties();
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Debug.Log("[넓어지는 조리대] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static void Fill(SerializedProperty list, Object[] values)
    {
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static void Change(Object target, System.Action change)
    {
        Undo.RecordObject(target, UndoName);
        change();
        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
}

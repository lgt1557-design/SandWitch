using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 맵 끝의 농담 말풍선(MapEdgeView)을 씬 Lunch에 넣는다(메뉴 Sandwich > 맵 끝의 농담을 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 이미 있으면 연결만 고친다. 마을을 다시 만들면 벽도 새로 생겨서 VillageSetup이 여기를 다시 부른다.
public static class MapEdgeSetup
{
    private static readonly string[] Walls = { "Wall_Left", "Wall_Right", "Wall_Front" };   // 뒤쪽 벽은 건물 앞이라 뺀다

    [MenuItem("Sandwich/맵 끝의 농담을 씬에 넣기")]
    internal static void AddToScene()
    {
        var talk = Find<VillageTalkView>();
        var trip = Find<VillageTrip>();
        Collider[] edges = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(wall => Walls.Contains(wall.name)).ToArray();
        if (talk == null || trip == null || edges.Length != Walls.Length)
        {
            Debug.LogError($"[맵 끝] Lunch 씬을 먼저 열어 주세요. 찾은 벽 {edges.Length}개");
            return;
        }
        var view = Find<MapEdgeView>();
        if (view == null)
        {
            var made = new GameObject("MapEdgeView", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(made, "MapEdgeView");
            made.transform.SetParent(talk.transform.parent, false);
            made.transform.SetSiblingIndex(talk.transform.GetSiblingIndex());   // 마을 대화창의 바로 뒤
            view = made.AddComponent<MapEdgeView>();
        }
        using (var read = new SerializedObject(talk))
            Link(view, ("trip", trip), ("player", Find<PlayerMover>()), ("font", read.FindProperty("font").objectReferenceValue));
        using (var edit = new SerializedObject(view))
        {
            SerializedProperty list = edit.FindProperty("edges");
            list.arraySize = edges.Length;
            for (int i = 0; i < edges.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = edges[i];
            edit.ApplyModifiedProperties();
        }
        EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        Debug.Log("[맵 끝] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
}

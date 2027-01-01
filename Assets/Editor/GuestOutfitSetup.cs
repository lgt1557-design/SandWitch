using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 다람쥐와 두더지 손님의 옷을 씬 Lunch에 넣는다(메뉴 Sandwich > 동물 손님의 옷을 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 모양이 다른 옷의 프리팹을 LunchGuestsView의 겉모습에 더한다. 이미 들어 있으면 그대로 둔다. 여러 번 눌러도 결과가 같다.
// 색만 다른 옷은 Guest_Squirrel과 Guest_Mole 프리팹이 이미 가지고 있어서 여기서 할 일이 없다.
public static class GuestOutfitSetup
{
    private const string Guests = "Assets/_Project/Art/Characters/Guests/";

    private static readonly (string id, string[] prefabs)[] Outfits =
    {
        ("squirrel", new[] { "Guest_Squirrel_Apron", "Guest_Squirrel_Knit" }),
        ("mole", new[] { "Guest_Mole_Miner", "Guest_Mole_Coat" }),
    };

    [MenuItem("Sandwich/동물 손님의 옷을 씬에 넣기")]
    private static void AddToScene()
    {
        var view = UnityEngine.Object.FindFirstObjectByType<LunchGuestsView>(FindObjectsInactive.Include);
        if (view == null)
        {
            Debug.LogError("[동물 옷] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        int added = 0;
        using (var edit = new SerializedObject(view))
        {
            SerializedProperty looks = edit.FindProperty("looks");
            foreach ((string id, string[] prefabs) in Outfits)
            {
                SerializedProperty look = Enumerable.Range(0, looks.arraySize).Select(looks.GetArrayElementAtIndex).FirstOrDefault(each => each.FindPropertyRelative("id").stringValue == id);
                GuestFigure[] figures = prefabs.Select(name => AssetDatabase.LoadAssetAtPath<GuestFigure>($"{Guests}{name}.prefab")).ToArray();
                if (look == null || Array.Exists(figures, figure => figure == null))
                {
                    Debug.LogError($"[동물 옷] {id}의 겉모습이나 프리팹을 찾지 못했습니다. 아무것도 바꾸지 않았습니다.");
                    return;
                }
                added += AddMissing(look.FindPropertyRelative("prefabs"), figures);
            }
            edit.ApplyModifiedProperties();
        }
        if (added > 0)
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        Debug.Log($"[동물 옷] 프리팹 {added}개를 더했습니다. 씬을 저장하세요.");
    }

    private static int AddMissing(SerializedProperty list, GuestFigure[] figures)
    {
        int before = list.arraySize;
        foreach (GuestFigure figure in figures)
        {
            if (Enumerable.Range(0, list.arraySize).Any(i => list.GetArrayElementAtIndex(i).objectReferenceValue == figure))
                continue;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = figure;
        }
        return list.arraySize - before;
    }
}

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 직원의 색을 씬 Lunch에 넣는다(메뉴 Sandwich > 직원의 색을 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 색마다 재질을 만들어 서빙 직원과 조리 직원에 잇고, 채용창의 얼굴도 색 번호 차례로 잇는다. 여러 번 눌러도 결과가 같다.
// 그림은 Docs/Art/모델/만들기/직원색/colors.py와 Docs/UI/만들기/직원_얼굴.py가 만든다.
public static class StaffColorSetup
{
    private const string Characters = "Assets/_Project/Art/Characters/", Faces = "Assets/_Project/Art/UI/Staff/";
    private const string Hare = "Hare", Turtle = "Turtle";
    private const int Colors = 4;
    private static readonly (string slot, string picture)[] Parts = { ("Body", "Color"), ("Face", "Face") };   // 재질의 이름과 그림의 이름

    [MenuItem("Sandwich/직원의 색을 씬에 넣기")]
    private static void AddToScene()
    {
        var servers = Object.FindObjectsByType<StaffServer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var cooks = Object.FindObjectsByType<StaffCook>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var hiring = Object.FindFirstObjectByType<HiringBoardView>(FindObjectsInactive.Include);
        if (servers.Length == 0 || cooks.Length == 0 || hiring == null)
        {
            Debug.LogError("[직원의 색] Lunch 씬을 먼저 열어 주세요. 열려 있다면 \"조리 직원을 씬에 넣기\"를 먼저 눌러 주세요.");
            return;
        }
        string[] missing = new[] { Hare, Turtle }.SelectMany(NeededFiles).Where(path => AssetDatabase.LoadMainAssetAtPath(path) == null).ToArray();
        if (missing.Length > 0)   // 반만 이은 씬을 남기지 않는다
        {
            Debug.LogError($"[직원의 색] 없는 파일이 있습니다: {string.Join(", ", missing)}");
            return;
        }

        Material[][] hare = LooksOf(Hare), turtle = LooksOf(Turtle);
        foreach (StaffServer server in servers)
            LinkLooks(server, hare);
        foreach (StaffCook cook in cooks)
            LinkLooks(cook, turtle);
        using (var edit = new SerializedObject(hiring))
        {
            Fill(edit.FindProperty("faces"), Numbers.Select(color => AssetDatabase.LoadAssetAtPath<Sprite>(FacePath(Hare, color))).ToArray());
            Fill(edit.FindProperty("cookFaces"), Numbers.Select(color => AssetDatabase.LoadAssetAtPath<Sprite>(FacePath(Turtle, color))).ToArray());
            edit.ApplyModifiedProperties();
        }
        EditorSceneManager.MarkSceneDirty(hiring.gameObject.scene);
        Debug.Log($"[직원의 색] 서빙 직원 {servers.Length}명, 조리 직원 {cooks.Length}명의 자리에 넣었습니다. 씬을 저장하세요.");
    }

    private static int[] Numbers => Enumerable.Range(0, Colors).ToArray();
    private static string ModelPath(string animal) => $"{Characters}{animal}/Char_{animal}.fbx";
    private static string PicturePath(string animal, string picture, int color) => $"{Characters}{animal}/T_Staff_{animal}_{picture}_{color}.png";
    private static string FacePath(string animal, int color) => $"{Faces}Staff_{animal}_{color}.png";

    private static string[] NeededFiles(string animal) =>
        Numbers.SelectMany(color => Parts.Select(part => PicturePath(animal, part.picture, color)).Append(FacePath(animal, color))).Append(ModelPath(animal)).ToArray();

    // 색마다의 재질. 모형의 재질 칸 차례를 그대로 따르고, 그림만 바꾼다
    private static Material[][] LooksOf(string animal)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(animal));
        Material[] slots = model.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterials;
        return Numbers.Select(color => slots.Select(slot => Paint(animal, slot, color)).ToArray()).ToArray();
    }

    private static Material Paint(string animal, Material slot, int color)
    {
        (string slotName, string picture) = Parts.First(part => slot.name.EndsWith(part.slot));
        string path = $"{Characters}{animal}/Materials/M_Staff_{animal}_{slotName}_{color}.mat";
        var paint = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (paint == null)
            AssetDatabase.CreateAsset(paint = new Material(slot), path);
        paint.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath(animal, picture, color)));
        EditorUtility.SetDirty(paint);
        AssetDatabase.SaveAssetIfDirty(paint);
        return paint;
    }

    private static void LinkLooks(Object staff, Material[][] materials)
    {
        using var edit = new SerializedObject(staff);
        SerializedProperty looks = edit.FindProperty("colors.looks");
        looks.arraySize = materials.Length;
        for (int i = 0; i < materials.Length; i++)
            Fill(looks.GetArrayElementAtIndex(i).FindPropertyRelative("materials"), materials[i]);
        edit.ApplyModifiedProperties();
    }

    private static void Fill(SerializedProperty list, Object[] values)
    {
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 샌드위치를 나무 쟁반에 얹어 매장에 잇는다(메뉴 Sandwich > 샌드위치 쟁반을 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 재질과 프리팹을 만들고, 씬 Lunch의 SandwichesView에 잇는다. 여러 번 눌러도 결과가 같다.
// 쟁반은 Docs/Art/모델/만들기/물과빵/tray_export.py가 만들고, 샌드위치는 Sandwich_Temp를 그대로 품는다. 샌드위치의 모양을 바꾸면 쟁반 위의 것도 바뀐다.
public static class SandwichTraySetup
{
    private const string Art = "Assets/_Project/Art/Food/SandwichTray/";
    private const string ModelPath = Art + "Prop_SandwichTray.fbx", PicturePath = Art + "T_Food_SandwichTray_Color.png", PaintPath = Art + "M_Food_SandwichTray.mat";
    private const string SourcePaintPath = "Assets/_Project/Art/Env/Shop/Materials/M_Shop_MeatPrep.mat";   // 빛과 외곽선은 손질대와 같다
    private const string SandwichPath = "Assets/_Project/Prefabs/Sandwich_Temp.prefab", PrefabPath = "Assets/_Project/Prefabs/SandwichOnTray.prefab";

    private const float SandwichSize = 1.12f;   // 쟁반이 없을 때는 1.35였다(사용자가 정함, 2026-12-31)
    private const float TrayFloor = 0.022f;     // 쟁반 바닥의 윗면

    [MenuItem("Sandwich/샌드위치 쟁반을 씬에 넣기")]
    private static void AddToScene()
    {
        var view = Object.FindFirstObjectByType<SandwichesView>(FindObjectsInactive.Include);
        var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath);
        var source = AssetDatabase.LoadAssetAtPath<Material>(SourcePaintPath);
        var sandwich = AssetDatabase.LoadAssetAtPath<GameObject>(SandwichPath);
        Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().FirstOrDefault(each => each.name == SandwichesView.TrayPart);
        if (view == null || picture == null || source == null || sandwich == null || mesh == null)
        {
            Debug.LogError($"[샌드위치 쟁반] Lunch 씬을 먼저 열어 주세요. 열려 있다면 {ModelPath}, {PicturePath}, {SourcePaintPath}, {SandwichPath}가 있는지 봐 주세요.");
            return;
        }

        var paint = AssetDatabase.LoadAssetAtPath<Material>(PaintPath);
        if (paint == null)
            AssetDatabase.CreateAsset(paint = new Material(source), PaintPath);
        paint.SetTexture("_BaseMap", picture);
        EditorUtility.SetDirty(paint);
        AssetDatabase.SaveAssetIfDirty(paint);

        var root = new GameObject("SandwichOnTray");
        var tray = new GameObject(SandwichesView.TrayPart, typeof(MeshFilter), typeof(MeshRenderer));
        tray.transform.SetParent(root.transform, false);
        tray.GetComponent<MeshFilter>().sharedMesh = mesh;
        tray.GetComponent<MeshRenderer>().sharedMaterial = paint;
        Transform eaten = new GameObject(SandwichesView.EatenPart).transform;   // 먹는 동안 이것의 길이가 줄어서 크기는 1로 두고 안의 샌드위치를 줄인다
        eaten.SetParent(root.transform, false);
        eaten.localPosition = Vector3.up * TrayFloor;
        var food = (GameObject)PrefabUtility.InstantiatePrefab(sandwich, eaten);
        food.transform.localPosition = Vector3.zero;
        food.transform.localScale = Vector3.one * SandwichSize;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        using (var edit = new SerializedObject(view))
        {
            edit.FindProperty("prefab").objectReferenceValue = prefab;
            edit.ApplyModifiedProperties();
        }
        EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        Debug.Log("[샌드위치 쟁반] 씬에 넣었습니다. 씬을 저장하세요.");
    }
}

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 물과 빵의 모형(나무 쟁반, 식빵, 물컵)을 매장에 잇는다(메뉴 Sandwich > 물과 빵을 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 재질과 프리팹을 만들고, 씬 Lunch의 SandwichesView에 잇는다. 여러 번 눌러도 결과가 같다.
// 모형은 Docs/Art/모델/만들기/물과빵/waterbread.py가 만든다.
public static class WaterBreadSetup
{
    private const string Art = "Assets/_Project/Art/Food/WaterBread/";
    private const string ModelPath = Art + "Prop_WaterBread.fbx", PicturePath = Art + "T_Food_WaterBread_Color.png", PaintPath = Art + "M_Food_WaterBread.mat";
    private const string SourcePaintPath = "Assets/_Project/Art/Env/Shop/Materials/M_Shop_MeatPrep.mat";   // 빛과 외곽선은 손질대와 같다
    private const string PrefabPath = "Assets/_Project/Prefabs/WaterBread.prefab";

    // 쟁반의 긴 쪽이 바를 따라 놓이고 식빵의 위가 화면 위를 본다. 바의 놓는 자리가 옆으로 돌아 있어 여기서 되돌린다
    private static readonly Quaternion Turn = Quaternion.Euler(0f, -90f, 0f);
    private static readonly Vector3 BreadSpot = new Vector3(-0.07f, 0.018f, 0f);   // 쟁반 위, 물컵의 반대쪽

    [MenuItem("Sandwich/물과 빵을 씬에 넣기")]
    private static void AddToScene()
    {
        var view = Object.FindFirstObjectByType<SandwichesView>(FindObjectsInactive.Include);
        var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath);
        var source = AssetDatabase.LoadAssetAtPath<Material>(SourcePaintPath);
        Mesh[] meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToArray();
        Mesh bread = meshes.FirstOrDefault(mesh => mesh.name == "Bread"), tray = meshes.FirstOrDefault(mesh => mesh.name == "Tray");
        if (view == null || picture == null || source == null || bread == null || tray == null)
        {
            Debug.LogError($"[물과 빵] Lunch 씬을 먼저 열어 주세요. 열려 있다면 {ModelPath}, {PicturePath}, {SourcePaintPath}가 있는지 봐 주세요.");
            return;
        }

        var paint = AssetDatabase.LoadAssetAtPath<Material>(PaintPath);
        if (paint == null)
            AssetDatabase.CreateAsset(paint = new Material(source), PaintPath);
        paint.SetTexture("_BaseMap", picture);
        EditorUtility.SetDirty(paint);
        AssetDatabase.SaveAssetIfDirty(paint);

        var root = new GameObject("WaterBread");
        AddPart(root.transform, "Tray", tray, Vector3.zero, paint);
        AddPart(root.transform, "Bread", bread, Turn * BreadSpot, paint);   // 이름은 SandwichesView가 찾는다
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        using (var edit = new SerializedObject(view))
        {
            edit.FindProperty("waterBread").objectReferenceValue = prefab;
            edit.ApplyModifiedProperties();
        }
        EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        Debug.Log("[물과 빵] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static void AddPart(Transform root, string name, Mesh mesh, Vector3 spot, Material paint)
    {
        var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(root, false);
        part.transform.localPosition = spot;
        part.transform.localRotation = Turn;
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.GetComponent<MeshRenderer>().sharedMaterial = paint;
    }
}

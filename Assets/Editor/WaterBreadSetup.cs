using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 물과 빵의 모형(나무 쟁반에 물컵과 작은 바게트)을 매장에 잇는다(메뉴 Sandwich > 물과 빵을 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 재질과 프리팹을 만들고, 씬 Lunch의 SandwichesView에 잇는다. 여러 번 눌러도 결과가 같다.
// 쟁반과 물컵은 Docs/Art/모델/만들기/물과빵/waterbread.py가 만들고, 빵은 샌드위치의 바게트를 속 없이 덮어 크기만 줄인다.
public static class WaterBreadSetup
{
    private const string Art = "Assets/_Project/Art/Food/WaterBread/";
    private const string ModelPath = Art + "Prop_WaterBread.fbx", PicturePath = Art + "T_Food_WaterBread_Color.png", PaintPath = Art + "M_Food_WaterBread.mat";
    private const string BaguettePath = "Assets/_Project/Art/Food/Sandwich_Baguette/Sandwich_Baguette.fbx", BaguettePaintPath = "Assets/_Project/Art/Food/Sandwich_Baguette/Sandwich_Toasted.mat";
    private const string SourcePaintPath = "Assets/_Project/Art/Env/Shop/Materials/M_Shop_MeatPrep.mat";   // 빛과 외곽선은 손질대와 같다
    private const string PrefabPath = "Assets/_Project/Prefabs/WaterBread.prefab";

    // 쟁반의 긴 쪽이 바를 따라 놓이고 물컵이 빵의 뒤에 선다. 바의 놓는 자리가 옆으로 돌아 있어 여기서 되돌린다
    private static readonly Quaternion Turn = Quaternion.Euler(0f, -90f, 0f);
    private static readonly Vector3 BreadSpot = new Vector3(0f, 0.018f, -0.048f);   // 쟁반 위, 물컵의 앞
    private const float BreadSize = 0.58f;      // 샌드위치의 빵에 견준 크기
    private const float ClosedHeight = 0.05f;   // 속이 없을 때 위쪽 빵이 덮이는 높이(줄이기 전)

    [MenuItem("Sandwich/물과 빵을 씬에 넣기")]
    private static void AddToScene()
    {
        var view = Object.FindFirstObjectByType<SandwichesView>(FindObjectsInactive.Include);
        var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath);
        var source = AssetDatabase.LoadAssetAtPath<Material>(SourcePaintPath);
        var crust = AssetDatabase.LoadAssetAtPath<Material>(BaguettePaintPath);
        Mesh tray = MeshOf(ModelPath, "Tray"), bottom = MeshOf(BaguettePath, "BreadBottom"), top = MeshOf(BaguettePath, "BreadTop");
        if (view == null || picture == null || source == null || crust == null || tray == null || bottom == null || top == null)
        {
            Debug.LogError($"[물과 빵] Lunch 씬을 먼저 열어 주세요. 열려 있다면 {ModelPath}, {PicturePath}, {SourcePaintPath}, {BaguettePath}, {BaguettePaintPath}가 있는지 봐 주세요.");
            return;
        }

        var paint = AssetDatabase.LoadAssetAtPath<Material>(PaintPath);
        if (paint == null)
            AssetDatabase.CreateAsset(paint = new Material(source), PaintPath);
        paint.SetTexture("_BaseMap", picture);
        EditorUtility.SetDirty(paint);
        AssetDatabase.SaveAssetIfDirty(paint);

        var root = new GameObject("WaterBread");
        AddPart(root.transform, "Tray", tray, Vector3.zero, Turn, 1f, paint);
        var bread = new GameObject("Bread").transform;   // 이름은 SandwichesView가 찾는다. 먹는 동안 이것의 길이가 줄어서 크기는 1로 두고 조각을 줄인다
        bread.SetParent(root.transform, false);
        bread.localPosition = Turn * BreadSpot;
        bread.localRotation = Turn;
        AddPart(bread, "BreadBottom", bottom, Vector3.zero, Quaternion.identity, BreadSize, crust);
        AddPart(bread, "BreadTop", top, Vector3.up * (ClosedHeight * BreadSize), Quaternion.Euler(180f, 0f, 0f), BreadSize, crust);   // 뒤집어 덮는다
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

    private static void AddPart(Transform parent, string name, Mesh mesh, Vector3 spot, Quaternion turn, float size, Material paint)
    {
        var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localPosition = spot;
        part.transform.localRotation = turn;
        part.transform.localScale = Vector3.one * size;
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.GetComponent<MeshRenderer>().sharedMaterial = paint;
    }

    private static Mesh MeshOf(string path, string name)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault(mesh => mesh.name.Split('.')[0] == name);   // Blender가 뒤에 .001을 붙이기도 한다
    }
}

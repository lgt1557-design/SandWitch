using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 고른 그릇, 소스 병, 재료 덩어리를 손질하는 모습에 잇는다(메뉴 Sandwich > 손질 소품을 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 재질을 만들고, 씬 Lunch의 PrepWorkView와 재료의 생김새(BinFoodLook)에 모형을 잇는다. 여러 번 눌러도 결과가 같다. 모형을 다시 뽑거나 덩어리를 더한 뒤에도 다시 누른다.
// 모형은 Docs/Art/모델/만들기/손질/props_export.py가 만든다. 덩어리의 이름은 Chunk_<재료 에셋 이름>이다.
public static class PrepWareSetup
{
    private const string Art = "Assets/_Project/Art/Env/Shop/";
    private const string WarePath = Art + "Prop_PrepWare.fbx", ChunkPath = Art + "Prop_PrepChunks.fbx", PicturePath = Art + "T_Shop_PrepWare_Color.png";
    private const string PaintPath = Art + "Materials/M_Shop_PrepWare.mat", SourcePaintPath = Art + "Materials/M_Shop_MeatPrep.mat";   // 빛과 외곽선은 손질대와 같다
    private const string LookPath = "Assets/_Project/Data/BinFoodLook.asset";
    private const string ChunkPrefix = "Chunk_";

    // PrepWorkView의 칸과 모형의 이름
    private static readonly (string field, string mesh)[] Wares =
    {
        ("dish", "Dish_Meat"), ("vegetableDish", "Dish_Vegetable"), ("bowl", "Bowl_Meat"), ("vegetableBowl", "Bowl_Vegetable"), ("jar", "JarSauce"), ("jarCap", "JarBody")
    };

    [MenuItem("Sandwich/손질 소품을 씬에 넣기")]
    private static void AddToScene()
    {
        var view = Object.FindFirstObjectByType<PrepWorkView>(FindObjectsInactive.Include);
        var look = AssetDatabase.LoadAssetAtPath<BinFoodLook>(LookPath);
        var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath);
        var source = AssetDatabase.LoadAssetAtPath<Material>(SourcePaintPath);
        if (view == null || look == null || picture == null || source == null)
        {
            Debug.LogError($"[손질 소품] Lunch 씬을 먼저 열어 주세요. 열려 있다면 {LookPath}, {PicturePath}, {SourcePaintPath}가 있는지 봐 주세요.");
            return;
        }
        Dictionary<string, Mesh> wares = Meshes(WarePath), chunks = Meshes(ChunkPath);
        string[] missing = Wares.Select(ware => ware.mesh).Where(mesh => !wares.ContainsKey(mesh)).ToArray();
        if (missing.Length > 0 || chunks.Count == 0)   // 반만 이은 씬을 남기지 않는다
        {
            Debug.LogError($"[손질 소품] 모형이 없습니다. {WarePath}: {string.Join(", ", missing)} / {ChunkPath}: {chunks.Count}개");
            return;
        }

        Material paint = PaintOf(picture, source);
        using (var edit = new SerializedObject(view))
        {
            foreach ((string field, string mesh) in Wares)
                edit.FindProperty(field).objectReferenceValue = wares[mesh];
            edit.FindProperty("wareMaterial").objectReferenceValue = paint;
            edit.ApplyModifiedProperties();
        }
        LinkChunks(look, chunks, paint);
        EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        Debug.Log("[손질 소품] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // 모형이 없는 재료의 칸은 건드리지 않는다. 그 재료는 게임에서 둥근 덩어리로 보인다
    private static void LinkChunks(BinFoodLook look, Dictionary<string, Mesh> chunks, Material paint)
    {
        var unused = new HashSet<string>(chunks.Keys);
        using (var edit = new SerializedObject(look))
        {
            edit.FindProperty("chunkMaterial").objectReferenceValue = paint;
            SerializedProperty entries = edit.FindProperty("entries");
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                Object ingredient = entry.FindPropertyRelative("ingredient").objectReferenceValue;
                if (ingredient == null || !chunks.TryGetValue(ChunkPrefix + ingredient.name, out Mesh mesh))
                    continue;
                entry.FindPropertyRelative("chunkMesh").objectReferenceValue = mesh;
                unused.Remove(mesh.name);
            }
            edit.ApplyModifiedProperties();
        }
        AssetDatabase.SaveAssetIfDirty(look);
        Debug.Log($"[손질 소품] 재료 {chunks.Count - unused.Count}개에 덩어리를 이었습니다.");
        if (unused.Count > 0)
            Debug.LogWarning($"[손질 소품] 짝이 되는 재료가 없는 덩어리: {string.Join(", ", unused)}");
    }

    private static Material PaintOf(Texture2D picture, Material source)
    {
        var paint = AssetDatabase.LoadAssetAtPath<Material>(PaintPath);
        if (paint == null)
            AssetDatabase.CreateAsset(paint = new Material(source), PaintPath);
        paint.SetTexture("_BaseMap", picture);
        EditorUtility.SetDirty(paint);
        AssetDatabase.SaveAssetIfDirty(paint);
        return paint;
    }

    // 모형 파일 안의 모양들. 재질은 위에서 따로 만들므로 파일의 것은 가져오지 않는다
    private static Dictionary<string, Mesh> Meshes(string path)
    {
        if (AssetImporter.GetAtPath(path) is ModelImporter importer && importer.materialImportMode != ModelImporterMaterialImportMode.None)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(mesh => mesh.name);
    }
}

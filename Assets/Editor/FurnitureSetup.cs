using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 탁자 천, 황금 샌드위치, 마녀의 방의 가구와 달 깔개를 씬 Lunch에 넣고 천, 깔개, 황금 샌드위치를 목수가 팔게 한다(메뉴 Sandwich > 가구를 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/이어하기/가구_넘겨주기.md)
// 여러 번 눌러도 둘이 생기지 않고, 씬에서 옮긴 자리는 그대로 둔다. 모형과 무늬는 Docs/Art/모델/만들기/가구/export.py가 만든다. 다른 안으로 다시 뽑으면 씬을 고치지 않아도 바뀐다.
public static class FurnitureSetup
{
    private const string UndoName = "가구", RootName = "Furniture", CoverName = "TableCloth", GoldName = "GoldSandwich", RugName = "MoonRug";
    private const string Art = "Assets/_Project/Art/Env/Shop/", Data = "Assets/_Project/Data/Lunch/";

    private static readonly Vector3 GoldSpot = new Vector3(-18f, 1.4f, -14f);   // TODO(임시): 바 뒤 칸막이의 덮개 판 위

    private static readonly Vector3 RugSpot = new Vector3(-8.6f, 0f, -8.9f);

    // 마녀의 방에 처음부터 있는 것: 이름, 자리, 도는 각도, 막는 상자들(가운데와 크기. 모형을 따라 돈다). 자리는 12/30의 후보 A와 같고, 책상만 할 일 판에 가려서 아래로 옮겼다
    private static readonly (string name, Vector3 at, float turn, Bounds[] blocks)[] Room =
    {
        ("Cauldron", new Vector3(-10.6f, 0f, -7.4f), 0f, new[] { Block(0f, 0f, 1.05f, 1.05f) }),
        ("WitchShelf", new Vector3(-10.9f, 0f, -4.5f), 0f, new[] { Block(0f, 0f, 1.6f, 0.48f) }),
        ("WitchDesk", new Vector3(-6.65f, 0f, -11.6f), 90f, new[] { Block(0f, 0f, 1.5f, 0.75f), Block(-0.1f, -0.78f, 0.42f, 0.42f) })
    };

    [MenuItem("Sandwich/가구를 씬에 넣기")]
    private static void AddToScene()
    {
        var day = Object.FindFirstObjectByType<ShopDay>();
        var seats = Object.FindFirstObjectByType<GuestSeats>();
        Transform shop = GameObject.Find("Shop")?.transform;
        ItemShop carpenter = shop != null ? shop.Find("CarpenterShop")?.GetComponent<ItemShop>() : null;
        if (day == null || seats == null || carpenter == null)
        {
            Debug.LogError("[가구] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        var cloth = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Prop_TableCloth.fbx");
        var gold = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Prop_GoldSandwich.fbx");
        var rug = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Prop_MoonRug.fbx");
        var book = Object.FindFirstObjectByType<ShopSkillBook>(FindObjectsInactive.Include);
        var stockPanel = Object.FindFirstObjectByType<StockDeskView>(FindObjectsInactive.Include);
        GameObject[] roomModels = Room.Select(each => AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}Prop_{each.name}.fbx")).ToArray();
        var plain = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/M_Shop_TableCloth.mat");
        var flower = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/M_Shop_TableClothFlower.mat");
        ShopItem[] items = new[] { "Item_Cloth", "Item_ClothFlower", "Item_MoonRug", "Item_GoldSandwich" }.Select(name => AssetDatabase.LoadAssetAtPath<ShopItem>($"{Data}{name}.asset")).ToArray();
        if (rug == null || book == null || stockPanel == null || roomModels.Any(model => model == null) || cloth == null || gold == null || plain == null || flower == null || items.Any(item => item == null))
        {
            Debug.LogError($"[가구] {Art}의 Prop_TableCloth, Prop_GoldSandwich, Prop_MoonRug, 방의 가구 셋과 재질 둘, {Data}의 물건 넷, 스킬 수첩이 있는지 봐 주세요. 씬은 바꾸지 않았습니다.");
            return;
        }
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();

        Transform root = shop.Find(RootName);
        if (root == null)
        {
            root = new GameObject(RootName).transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject, UndoName);
            root.SetParent(shop, false);
        }
        if (!root.TryGetComponent(out FurnitureView view))
            view = Undo.AddComponent<FurnitureView>(root.gameObject);

        Renderer[] covers = PutCovers(seats, cloth, plain);
        Transform shine = root.Find(GoldName);
        if (shine == null)
        {
            shine = Place(gold, root, GoldName);
            shine.position = GoldSpot;
        }
        Transform carpet = root.Find(RugName);
        if (carpet == null)
        {
            carpet = Place(rug, root, RugName);
            carpet.position = RugSpot;
        }
        for (int i = 0; i < Room.Length; i++)
            PutInRoom(roomModels[i], root, Room[i].name, Room[i].at, Room[i].turn, Room[i].blocks);
        foreach ((Object target, string field, Object value) in new (Object, string, Object)[] { (book, "cauldron", root.Find("Cauldron")), (stockPanel, "skillBook", book) })
        {
            using var edit = new SerializedObject(target);
            edit.FindProperty(field).objectReferenceValue = value;
            edit.ApplyModifiedProperties();
        }

        using (var edit = new SerializedObject(view))
        {
            edit.FindProperty("day").objectReferenceValue = day;
            Fill(edit.FindProperty("covers"), covers);
            SerializedProperty cloths = edit.FindProperty("cloths"), ornaments = edit.FindProperty("ornaments");
            cloths.arraySize = 2;
            Pair(cloths.GetArrayElementAtIndex(0), items[0], "pattern", plain);
            Pair(cloths.GetArrayElementAtIndex(1), items[1], "pattern", flower);
            ornaments.arraySize = 2;
            Pair(ornaments.GetArrayElementAtIndex(0), items[2], "shape", carpet.gameObject);
            Pair(ornaments.GetArrayElementAtIndex(1), items[3], "shape", shine.gameObject);
            edit.ApplyModifiedProperties();
        }
        using (var edit = new SerializedObject(carpenter))   // 목수의 줄 맨 뒤에 잇는다
        {
            Fill(edit.FindProperty("items"), carpenter.Items.Where(item => item != null && !items.Contains(item)).Concat(items).ToArray());
            edit.ApplyModifiedProperties();
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
        Debug.Log($"[가구] 천 {covers.Length}장, 황금 샌드위치, 달 깔개, 방의 가구를 넣고 목수의 줄 맨 뒤에 이었습니다. 씬을 저장하세요.");
    }

    // 천은 자리(Seat)의 자식이다. 자리의 가운데가 탁자의 가운데와 같다. GuestSeats의 가구 목록에도 넣어, 안 산 탁자와 함께 숨는다
    private static Renderer[] PutCovers(GuestSeats seats, GameObject cloth, Material plain)
    {
        var covers = new List<Renderer>();
        using var edit = new SerializedObject(seats);
        SerializedProperty all = edit.FindProperty("seats");
        for (int i = 0; i < all.arraySize; i++)
        {
            Transform seat = seats.At(i).sit.parent;
            Transform cover = seat.Find(CoverName);
            if (cover == null)
                cover = Place(cloth, seat, CoverName);
            var shape = cover.GetComponentInChildren<Renderer>(true);
            Undo.RecordObject(shape, UndoName);
            shape.sharedMaterial = plain;
            PrefabUtility.RecordPrefabInstancePropertyModifications(shape);
            covers.Add(shape);

            SerializedProperty furniture = all.GetArrayElementAtIndex(i).FindPropertyRelative("furniture");
            GameObject[] pieces = Enumerable.Range(0, furniture.arraySize).Select(k => furniture.GetArrayElementAtIndex(k).objectReferenceValue).OfType<GameObject>().Where(piece => piece != cover.gameObject).Append(cover.gameObject).ToArray();
            Fill(furniture, pieces);
        }
        edit.ApplyModifiedProperties();
        return covers.ToArray();
    }

    private static void PutInRoom(GameObject model, Transform root, string name, Vector3 at, float turn, Bounds[] blocks)
    {
        if (root.Find(name) != null)
            return;
        Transform thing = Place(model, root, name);
        thing.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        foreach (Bounds block in blocks)
        {
            var box = Undo.AddComponent<BoxCollider>(thing.gameObject);
            box.center = block.center;
            box.size = block.size;
        }
    }

    private static Bounds Block(float x, float z, float width, float depth) => new Bounds(new Vector3(x, 0.5f, z), new Vector3(width, 1f, depth));

    private static Transform Place(GameObject model, Transform parent, string name)
    {
        Transform thing = ((GameObject)PrefabUtility.InstantiatePrefab(model, parent)).transform;
        Undo.RegisterCreatedObjectUndo(thing.gameObject, UndoName);
        thing.name = name;
        thing.localPosition = Vector3.zero;
        return thing;
    }

    private static void Pair(SerializedProperty pair, ShopItem item, string field, Object value)
    {
        pair.FindPropertyRelative("item").objectReferenceValue = item;
        pair.FindPropertyRelative(field).objectReferenceValue = value;
    }

    private static void Fill(SerializedProperty list, IReadOnlyList<Object> values)
    {
        list.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}

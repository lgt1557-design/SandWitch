using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 세 가지 가게 크기를 씬 Lunch에 넣는다(메뉴 Sandwich > 가게 크기를 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/가게_초안.md 9장)
// 가장 큰 크기는 지금 있는 벽이고, 작은 두 크기는 Prop_ShopWalls_1, 2다. 상자는 보이지 않고 막기만 한다. 고치기 전의 낡은 재질을 잇고, 목수가 파는 "고치기"와 "넓히기"도 만든다. 여러 번 눌러도 결과가 같다.
// 크기를 바꾸려면 아래의 숫자와 벽을 뽑는 스크립트(Docs/Art/모델/만들기/뒤쪽건물/small_walls.py)의 숫자를 함께 바꾸고, 벽을 다시 뽑은 뒤 누른다.
public static class ShopSizeSetup
{
    // 벽의 가운데 선(월드): 왼쪽, 오른쪽, 앞. 문의 가운데는 옆벽에서 DoorFromWall만큼 안쪽
    private static readonly Vector3 Small = new Vector3(-20.4f, -7.6f, -22.4f), Middle = new Vector3(-20.4f, -7.6f, -24.3f);   // 2026-12-30 사용자가 확정
    private const float DoorFromWall = 1.7f, DoorHalf = 0.75f, PorchDepth = 0.85f;   // 지금 문과 거의 같은 크기(폭 1.5m)
    private const float BigLeft = -22f, BigRight = -6f, BigFront = -24.3f, BackZ = -3.9f, SplitZ = -14.1f;   // 지금 벽의 가운데 선과, 앞뒤를 나누는 칸막이
    private const float WallHeight = 1.4f, FrontHeight = 0.4f, BlockHeight = 3f, Thick = 0.2f, FrontThick = 0.3f;
    private const float BigDoor = 5.7f;       // 가장 큰 가게의 문. 가운데(-14)에서 잰 x
    private const float LampX = 0.12f;        // 벽의 가운데 선에서 벽등까지

    private static readonly Color Plaster = new Color32(189, 181, 163, 255), Timber = new Color32(126, 88, 58, 255), Rug = new Color32(150, 62, 48, 255);
    private const string Folder = "Assets/_Project/Art/Env/Shop_Temp", Items = "Assets/_Project/Data/Lunch";
    private const string UndoName = "가게 크기";

    [MenuItem("Sandwich/가게 크기를 씬에 넣기")]
    private static void AddToScene()
    {
        var day = Object.FindFirstObjectByType<ShopDay>();
        var guests = Object.FindFirstObjectByType<LunchGuestsView>();
        Transform shop = day != null ? GameObject.Find("Shop")?.transform : null;
        ItemShop carpenter = shop != null ? shop.Find("CarpenterShop")?.GetComponent<ItemShop>() : null;
        if (carpenter == null || guests == null)
        {
            Debug.LogError("[가게 크기] Lunch 씬을 열고 눌러 주세요.");
            return;
        }
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();

        Transform old = shop.Find("ShopSizes");
        if (old != null)
            Undo.DestroyObjectImmediate(old.gameObject);
        var root = new GameObject("ShopSizes").transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, UndoName);
        root.SetParent(shop, false);

        Transform small = BuildSize(root, 1, Small), middle = BuildSize(root, 2, Middle);
        Transform night = shop.Find("Night");
        GameObject[] lamps = PutLamps(night, root);
        GameObject[] wallLamps = night.Cast<Transform>().Where(each => each.name == "Prop_WallLamp" && IsHallLamp(each.position)).Select(each => each.gameObject).ToArray();
        GameObject[] big = new[] { "Prop_ShopWalls/Prop_ShopWalls", "ShopEntry", "EntryWalls" }.Select(path => Find(shop, path)).Concat(wallLamps).Concat(wallLamps.Select(lamp => BulbOf(night, lamp.transform))).ToArray();

        var layout = root.gameObject.AddComponent<ShopLayout>();
        var data = new SerializedObject(layout);
        SetSizes(data.FindProperty("sizes"), ("처음", lamps.Append(small.gameObject).ToArray()), ("한 번 넓힘", lamps.Append(middle.gameObject).ToArray()), ("두 번 넓힘", big));
        SetMovers(data.FindProperty("movers"), shop, guests);
        SetSurfaces(data.FindProperty("surfaces"), shop, small);
        data.ApplyModifiedPropertiesWithoutUndo();
        SetRef(day, "layout", layout);
        SetGoods(carpenter);
        layout.SetSize(layout.Largest);   // 편집할 때는 가장 크고 고친 가게로 둔다
        layout.SetMended(ShopPart.Floor | ShopPart.Walls);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
        Debug.Log("[가게 크기] 넣었습니다. Ctrl+S로 저장해 주세요.");
    }

    private static bool IsHallLamp(Vector3 at) => at.z < -16f && at.z > -20f && (at.x < -21f || at.x > -7f);

    private static GameObject Find(Transform shop, string path)
    {
        Transform found = shop.Find(path);
        if (found == null)
            throw new System.InvalidOperationException($"[가게 크기] 씬에 {path}가 없다");
        return found.gameObject;
    }

    // ---- 작은 두 크기의 벽

    private static Transform BuildSize(Transform root, int number, Vector3 walls)
    {
        Transform size = new GameObject($"Size_{number}").transform;
        size.SetParent(root, false);
        float left = walls.x, right = walls.y, front = walls.z;
        // 앞쪽 홀의 옆벽. 뒤쪽은 어느 크기에서나 지금 자리다
        Wall(size, "Hall_Left", left, front, SplitZ);
        Wall(size, "Hall_Right", right, front, SplitZ);
        Wall(size, "Back_Left", BigLeft, SplitZ, BackZ);
        Wall(size, "Back_Right", BigRight, SplitZ, BackZ);
        Box(size, "Back_Wall", BigLeft, BigRight, 0f, WallHeight, BackZ - Thick / 2f, BackZ + Thick / 2f, Plaster, true);
        Box(size, "Back_Cap", BigLeft - 0.18f, BigRight + 0.18f, WallHeight - 0.07f, WallHeight + 0.02f, BackZ - 0.18f, BackZ + 0.18f, Timber, false);

        // 앞의 낮은 테두리. 문 두 곳이 뚫려 있다
        float doorLeft = left + DoorFromWall, doorRight = right - DoorFromWall;
        float near = front - FrontThick / 2f, far = front + FrontThick / 2f;
        Border(size, left, doorLeft - DoorHalf, near, far);
        Border(size, doorLeft + DoorHalf, doorRight - DoorHalf, near, far);
        Border(size, doorRight + DoorHalf, right, near, far);
        foreach (float door in new[] { doorLeft, doorRight })
        {
            Border(size, door - DoorHalf - FrontThick, door - DoorHalf, near - PorchDepth, near);
            Border(size, door + DoorHalf, door + DoorHalf + FrontThick, near - PorchDepth, near);
            Box(size, "Porch_Block", door - DoorHalf, door + DoorHalf, 0f, BlockHeight, near - PorchDepth - Thick, near - PorchDepth, Timber, true).GetComponent<Renderer>().enabled = false;
            Box(size, "Rug", door - 0.6f, door + 0.6f, 0.012f, 0.03f, near - PorchDepth + 0.1f, near + 2.3f, Rug, false);
        }

        // 벽 바깥의 바닥을 가린다
        Cover(size, BigLeft - 0.5f, left, BigFront - 0.5f, SplitZ);
        Cover(size, right, BigRight + 0.5f, BigFront - 0.5f, SplitZ);
        if (front > BigFront)
        {
            Cover(size, left, doorLeft - DoorHalf, BigFront - 0.5f, front);
            Cover(size, doorLeft + DoorHalf, doorRight - DoorHalf, BigFront - 0.5f, front);
            Cover(size, doorRight + DoorHalf, right, BigFront - 0.5f, front);
            foreach (float door in new[] { doorLeft, doorRight })
                Cover(size, door - DoorHalf, door + DoorHalf, BigFront - 0.5f, near - PorchDepth);
        }
        else   // 문 앞은 지금 바닥보다 밖이라 새로 깐다
            foreach (float door in new[] { doorLeft, doorRight })
                Box(size, "Porch_Floor", door - DoorHalf, door + DoorHalf, -0.05f, 0f, near - PorchDepth, near + 0.1f, Timber, false);

        foreach (Renderer box in size.GetComponentsInChildren<Renderer>())
            if (box.name != "Dark")
                box.enabled = false;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(WallModel(number), size);
        model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);   // 자리는 모델 안에 들어 있다
        return size;
    }

    // 벽 모델. 처음 한 번 재질을 만들어 잇는다
    private static GameObject WallModel(int number)
    {
        const string Art = "Assets/_Project/Art/Env/Shop";
        string name = $"ShopWalls_{number}", paintPath = $"{Art}/Materials/M_Shop_{name}.mat", picturePath = $"{Art}/T_Shop_{name}_Color.png", modelPath = $"{Art}/Prop_{name}.fbx";
        if (AssetDatabase.LoadAssetAtPath<Material>(paintPath) == null)
        {
            var picture = (TextureImporter)AssetImporter.GetAtPath(picturePath);
            picture.maxTextureSize = 4096;   // 큰 벽과 같다
            picture.SaveAndReimport();
            var paint = new Material(AssetDatabase.LoadAssetAtPath<Material>($"{Art}/Materials/M_Shop_ShopWalls.mat"));
            paint.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(picturePath));
            AssetDatabase.CreateAsset(paint, paintPath);
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            foreach (string each in new[] { $"M_Shop_{name}", "M_Shop_Wall_Front", "M_Shop_Rug", "M_Shop_Floor_Hall" })
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), each), AssetDatabase.LoadAssetAtPath<Material>($"{Art}/Materials/{each}.mat"));
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
    }

    private static void Wall(Transform size, string name, float x, float from, float to)
    {
        Box(size, name, x - Thick / 2f, x + Thick / 2f, 0f, WallHeight, from, to, Plaster, true);
        Box(size, name + "_Cap", x - 0.18f, x + 0.18f, WallHeight - 0.07f, WallHeight + 0.02f, from - 0.1f, to + 0.1f, Timber, false);
    }

    private static void Border(Transform size, float x0, float x1, float z0, float z1) => Box(size, "Front", x0, x1, 0f, FrontHeight, z0, z1, Timber, true);
    private static void Cover(Transform size, float x0, float x1, float z0, float z1) => Box(size, "Dark", x0, x1, 0f, 0.01f, z0, z1, Color.black, false);

    // blocks: 주인공이 못 지나간다. 막는 상자는 보이는 것보다 높다
    private static GameObject Box(Transform size, string name, float x0, float x1, float y0, float y1, float z0, float z1, Color color, bool blocks)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(size, false);
        box.transform.position = new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f;
        box.transform.localScale = new Vector3(x1 - x0, y1 - y0, z1 - z0);
        box.GetComponent<Renderer>().sharedMaterial = Paint(color);
        var block = box.GetComponent<BoxCollider>();
        if (!blocks)
        {
            Object.DestroyImmediate(block);
            return box;
        }
        float tall = BlockHeight / (y1 - y0);
        block.size = new Vector3(1f, tall, 1f);
        block.center = new Vector3(0f, (tall - 1f) / 2f, 0f);
        return box;
    }

    private static Material Paint(Color color)
    {
        string path = $"{Folder}/M_Temp_Shop_{ColorUtility.ToHtmlStringRGB(color)}.mat";
        var paint = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (paint != null)
            return paint;
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_Project/Art/Env", "Shop_Temp");
        paint = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Env/Shop/Materials/M_Shop_ShopWalls.mat"));
        paint.SetTexture("_BaseMap", null);
        paint.SetColor("_BaseColor", color);
        if (color == Color.black)
            paint.SetFloat("_OutlineWidth", 0f);
        AssetDatabase.CreateAsset(paint, path);
        return paint;
    }

    // ---- 벽등: 좁은 홀의 벽에 하나씩 더 걸고, 그 빛은 그 벽등이 보일 때만 켠다

    private static GameObject[] PutLamps(Transform night, Transform root)
    {
        Transform[] hall = night.Cast<Transform>().Where(each => each.name == "Prop_WallLamp" && IsHallLamp(each.position)).OrderBy(each => each.position.x).ToArray();
        if (hall.Length != 2)
            throw new System.InvalidOperationException($"[가게 크기] 홀의 벽등이 둘이 아니다: {hall.Length}");
        Transform holder = new GameObject("NarrowLamps").transform;
        holder.SetParent(root, false);
        float[] shift = { Small.x - BigLeft, Small.y - BigRight };

        Transform glows = night.Find("Glows");
        foreach (Transform bulb in glows.Cast<Transform>().Where(each => each.name == "Bulb_Narrow").ToArray())
            Undo.DestroyObjectImmediate(bulb.gameObject);

        var data = new SerializedObject(night.GetComponent<NightView>());
        SerializedProperty spots = data.FindProperty("lamps");
        for (int i = spots.arraySize - 1; i >= 0; i--)   // 다시 누르면 전에 더한 빛은 지운다. 그 벽등은 이미 없다
            if (spots.GetArrayElementAtIndex(i).FindPropertyRelative("source").objectReferenceValue == null && IsNarrow(spots.GetArrayElementAtIndex(i)))
                spots.DeleteArrayElementAtIndex(i);

        var shown = new System.Collections.Generic.List<GameObject> { holder.gameObject };
        int count = spots.arraySize;
        for (int side = 0; side < 2; side++)
        {
            Vector3 move = Vector3.right * shift[side];
            Transform lamp = Object.Instantiate(hall[side], hall[side].position + move, hall[side].rotation, holder);
            lamp.name = "Prop_WallLamp";
            Transform bulb = BulbOf(night, hall[side]).transform;
            Transform newBulb = Object.Instantiate(bulb, bulb.position + move, bulb.rotation, glows);
            newBulb.name = "Bulb_Narrow";
            Undo.RegisterCreatedObjectUndo(newBulb.gameObject, UndoName);
            shown.Add(newBulb.gameObject);
            for (int i = 0; i < count; i++)
            {
                Vector3 at = spots.GetArrayElementAtIndex(i).FindPropertyRelative("at").vector3Value;
                if (!IsHallLamp(night.TransformPoint(at)) || Mathf.Sign(at.x + 14f) != Mathf.Sign(hall[side].position.x + 14f))
                    continue;
                spots.GetArrayElementAtIndex(i).FindPropertyRelative("source").objectReferenceValue = hall[side].gameObject;
                spots.InsertArrayElementAtIndex(spots.arraySize);
                SerializedProperty added = spots.GetArrayElementAtIndex(spots.arraySize - 1);
                SerializedProperty from = spots.GetArrayElementAtIndex(i);
                added.FindPropertyRelative("at").vector3Value = at + move;
                added.FindPropertyRelative("radius").floatValue = from.FindPropertyRelative("radius").floatValue;
                added.FindPropertyRelative("strength").floatValue = from.FindPropertyRelative("strength").floatValue;
                added.FindPropertyRelative("source").objectReferenceValue = lamp.gameObject;
            }
        }
        data.ApplyModifiedProperties();
        return shown.ToArray();

        bool IsNarrow(SerializedProperty spot)
        {
            Vector3 at = night.TransformPoint(spot.FindPropertyRelative("at").vector3Value);
            return at.z < -16f && at.z > -20f && !IsHallLamp(at) && (at.x < -18.6f || at.x > -9.4f);
        }
    }

    // 벽등에서 가장 가까운 불빛
    private static GameObject BulbOf(Transform night, Transform lamp) =>
        night.Find("Glows").Cast<Transform>().Where(each => each.name == "Bulb").OrderBy(each => Flat(each.position - lamp.position)).First().gameObject;

    private static float Flat(Vector3 gap) => gap.x * gap.x + gap.z * gap.z;

    // ---- 이어 주기

    private static void SetSizes(SerializedProperty list, params (string name, GameObject[] shown)[] sizes)
    {
        list.arraySize = sizes.Length;
        for (int i = 0; i < sizes.Length; i++)
        {
            SerializedProperty size = list.GetArrayElementAtIndex(i), shown = size.FindPropertyRelative("shown");
            size.FindPropertyRelative("name").stringValue = sizes[i].name;
            shown.arraySize = sizes[i].shown.Length;
            for (int j = 0; j < sizes[i].shown.Length; j++)
                shown.GetArrayElementAtIndex(j).objectReferenceValue = sizes[i].shown[j];
        }
    }

    // 고치기 전에 낡아 보이는 것. 재질의 이름으로 짝을 찾는다. 바닥은 어느 크기에서나 같은 것을 함께 쓴다
    private static void SetSurfaces(SerializedProperty list, Transform shop, Transform small)
    {
        var parts = new (ShopPart part, string paint)[]
        {
            (ShopPart.Floor, "Floor_Hall"), (ShopPart.Floor, "Rug"),
            (ShopPart.Walls, "ShopWalls_1"), (ShopPart.Walls, "BackSplit"), (ShopPart.Walls, "Wall_Front"),
        };
        Renderer[] shapes = small.GetComponentsInChildren<Renderer>(true).Concat(new[]
        {
            "Prop_BackSplit", "Prop_ShopWalls/Floor_Hall_Low", "ShopBuilding/Env_Shop/Floor_Kitchen", "ShopBuilding/Env_Shop/Floor_Back"
        }.Select(path => Find(shop, path).GetComponent<Renderer>())).ToArray();
        list.arraySize = 0;
        foreach (var (part, paint) in parts)
        {
            Material mended = Load(paint), worn = Load("Old_" + paint);
            Renderer[] found = shapes.Where(shape => shape.sharedMaterial == mended || shape.sharedMaterial == worn).ToArray();
            if (mended == null || worn == null || found.Length == 0)
                throw new System.InvalidOperationException($"[가게 크기] {paint}의 재질이나 모델이 없다");
            foreach (Renderer shape in found)
            {
                list.arraySize++;
                SerializedProperty surface = list.GetArrayElementAtIndex(list.arraySize - 1);
                surface.FindPropertyRelative("part").intValue = (int)part;
                surface.FindPropertyRelative("shape").objectReferenceValue = shape;
                surface.FindPropertyRelative("mended").objectReferenceValue = mended;
                surface.FindPropertyRelative("worn").objectReferenceValue = worn;
            }
        }

        Material Load(string paint) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Art/Env/Shop/Materials/M_Shop_{paint}.mat");
    }

    // 문과 손님의 길. 가장 큰 가게의 값은 지금 자리와 같다
    private static void SetMovers(SerializedProperty list, Transform shop, LunchGuestsView guests)
    {
        var way = new SerializedObject(guests);
        Transform Way(string side, int i) => (Transform)way.FindProperty(side).GetArrayElementAtIndex(i).objectReferenceValue;
        var movers = new (Transform what, float bigX, float bigZ, bool isLeft, float fromFront)[]
        {
            (shop.Find("VillageDoor_Left"), -14f - BigDoor, -24.2f, true, 0.1f),
            (shop.Find("VillageDoor_Right"), -14f + BigDoor, -24.2f, false, 0.1f),
            (Way("wayIn", 0), -14f - BigDoor, -26.8f, true, -2.5f),
            (Way("wayIn", 1), -19.4f, -21.6f, true, float.NaN),     // 탁자 두 줄 사이의 통로는 어느 크기에서나 같은 z다
            (Way("wayOut", 0), -9f, -21.6f, false, float.NaN),
            (Way("wayOut", 1), -14f + BigDoor, -26.8f, false, -2.5f),
        };
        list.arraySize = movers.Length;
        for (int i = 0; i < movers.Length; i++)
        {
            var (what, bigX, bigZ, isLeft, fromFront) = movers[i];
            SerializedProperty mover = list.GetArrayElementAtIndex(i), at = mover.FindPropertyRelative("at");
            mover.FindPropertyRelative("what").objectReferenceValue = what;
            at.arraySize = 3;
            Vector3[] walls = { Small, Middle };
            for (int size = 0; size < 2; size++)
            {
                float x = isLeft ? walls[size].x + DoorFromWall : walls[size].y - DoorFromWall;
                at.GetArrayElementAtIndex(size).vector3Value = new Vector3(x, 0.05f, float.IsNaN(fromFront) ? bigZ : walls[size].z + fromFront);
            }
            at.GetArrayElementAtIndex(2).vector3Value = new Vector3(bigX, 0.05f, bigZ);
        }
    }

    private static void SetRef(Object target, string field, Object value)
    {
        var data = new SerializedObject(target);
        data.FindProperty(field).objectReferenceValue = value;
        data.ApplyModifiedProperties();
    }

    // 목수가 한 줄로 차례대로, 하루에 하나씩 판다. 그래서 탁자가 가게에 들어가는 만큼만 팔린다
    private static void SetGoods(ItemShop carpenter)
    {
        ShopItem Table(int number) => AssetDatabase.LoadAssetAtPath<ShopItem>($"{Items}/Item_Table{number}.asset");
        ShopItem[] goods = { Table(3), Repair("Floor", 400, ShopPart.Floor), Repair("Wall", 600, ShopPart.Walls), Widen(1, 2500), Table(4), Table(5), Widen(2, 6000), Table(6) };   // 값은 Docs/가게_값_제안.md
        var data = new SerializedObject(carpenter);
        SerializedProperty list = data.FindProperty("items");
        list.arraySize = goods.Length;
        for (int i = 0; i < goods.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = goods[i];
        data.FindProperty("oneADay").boolValue = true;
        data.ApplyModifiedProperties();
    }

    private static ShopItem Widen(int number, int price) => Good($"Item_Widen{number}", $"widen_{number}", price, "UI_WidenIcon", data =>
    {
        data.FindProperty("wider").intValue = 1;
        data.FindProperty("extraTip").floatValue = 0.2f;   // Docs/가게_효과_제안.md
    });

    private static ShopItem Repair(string name, int price, ShopPart part) =>
        Good($"Item_Repair{name}", $"repair_{name.ToLowerInvariant()}", price, $"UI_Repair{name}Icon", data =>
        {
            data.FindProperty("repairs").intValue = (int)part;
            data.FindProperty("extraReputation").floatValue = 0.2f;
        });

    private static ShopItem Good(string file, string id, int price, string picture, System.Action<SerializedObject> setEffect)
    {
        string path = $"{Items}/{file}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ShopItem>(path);
        if (item != null)   // 값은 에셋에서 바꾼다
            return item;
        item = ScriptableObject.CreateInstance<ShopItem>();
        var data = new SerializedObject(item);
        data.FindProperty("id").stringValue = id;
        data.FindProperty("price").intValue = price;
        setEffect(data);
        data.FindProperty("picture").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/UI/Shop/{picture}.png");
        data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(item, path);
        return item;
    }
}

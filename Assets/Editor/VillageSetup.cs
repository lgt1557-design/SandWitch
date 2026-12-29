using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 우물 광장 마을을 씬 Lunch에 넣고(메뉴 Sandwich > 마을을 씬에 넣기), 시간표와 대사가 맞는지 확인한다(메뉴 Sandwich > 마을 검사). 게임 중에는 쓰이지 않는다.
// 우물과 진열대는 확정한 모델이고, 나머지 건물과 이웃은 자리를 보려는 임시 도형이다. 배치는 시안 Docs/UI/마을_시안.html의 1번.
public static class VillageSetup
{
    private const string MaterialFolder = "Assets/_Project/Art/Env/Village_Temp";
    private const string ArtFolder = "Assets/_Project/Art/Env/Village";
    private const string DataFolder = "Assets/_Project/Data/Village";
    private const string UndoName = "마을";
    private const float CameraDistance = 27f;                                   // 광장 폭 약 30m가 한 화면에 들어온다
    private const float WalkSpeed = 2f;                                         // Villager의 기본값
    private static readonly Vector3 VillageAt = new Vector3(0f, 0f, -200f);     // 가게(z -30 ~ -5)의 카메라에 보이지 않는 먼 자리
    private static readonly Vector3 CameraTarget = new Vector3(0f, 0f, 1.3f);
    private static readonly Vector3 ShopDoorAt = new Vector3(-4.2f, 0.05f, 4.1f);

    private class PlaceSpec
    {
        public string Name;
        public Vector2 At;       // 마을 안의 x, z
        public bool Outside;     // 여기 닿으면 사라진다
    }

    private class VillagerSpec
    {
        public string Id;
        public Color Clothes;
        public Color Hair;
        public DaySchedule[] Days;
    }

    private static readonly PlaceSpec[] Places =
    {
        Place("왼쪽 집", -12.8f, 5.5f, true), Place("오른쪽 집", 14f, 5.5f, true),
        Place("왼쪽 길 끝", -19f, -0.9f, true), Place("오른쪽 길 끝", 19f, -0.9f, true),
        Place("모루 옆", -9.6f, -3f), Place("꽃수레 옆", 7f, -3f), Place("꽃수레 앞", 5.2f, -3.4f),
        Place("장터 자리", 9.9f, 0.3f), Place("벤치", -7.4f, 3.2f),
        Place("우물 왼쪽", -1.8f, -1.9f), Place("우물 오른쪽", 2.6f, -1.6f),
        Place("가게 앞", -1.4f, 2.8f), Place("물건 가게 앞", 4.4f, 2.4f)
    };

    // TODO(임시): 이웃과 성격은 사용자가 고름(2026-12-30). 시각은 임시
    private static readonly VillagerSpec[] Neighbors =
    {
        new VillagerSpec { Id = "bruno", Clothes = new Color(0.45f, 0.3f, 0.2f), Hair = new Color(0.2f, 0.15f, 0.12f), Days = new[]
        {
            Day("쉬는 날", Weekday.Sunday, Stop(6, 0, "왼쪽 집"), Stop(10, 0, "벤치"), Stop(15, 0, "우물 왼쪽"), Stop(19, 0, "왼쪽 집")),
            Day("일하는 날", Weekday.None, Stop(6, 0, "왼쪽 집"), Stop(8, 0, "모루 옆"), Stop(12, 0, "벤치"), Stop(13, 0, "모루 옆"), Stop(18, 0, "우물 왼쪽"), Stop(21, 0, "왼쪽 집"))
        } },
        new VillagerSpec { Id = "lily", Clothes = new Color(0.93f, 0.72f, 0.3f), Hair = new Color(0.75f, 0.35f, 0.2f), Days = new[]
        {
            Day("날마다", Weekday.None, Stop(6, 0, "오른쪽 집"), Stop(7, 0, "우물 오른쪽"), Stop(8, 30, "꽃수레 옆"), Stop(14, 0, "물건 가게 앞"), Stop(15, 0, "꽃수레 옆"), Stop(19, 0, "오른쪽 집"))
        } },
        new VillagerSpec { Id = "pip", Clothes = new Color(0.3f, 0.5f, 0.75f), Hair = new Color(0.85f, 0.7f, 0.4f), Days = new[]
        {
            Day("편지가 없는 날", Weekday.Sunday, Stop(6, 0, "왼쪽 길 끝"), Stop(13, 0, "가게 앞"), Stop(17, 0, "왼쪽 길 끝")),
            Day("편지 도는 날", Weekday.None, Stop(6, 0, "왼쪽 길 끝"), Stop(8, 0, "가게 앞"), Stop(9, 30, "물건 가게 앞"), Stop(11, 0, "꽃수레 앞"), Stop(13, 0, "우물 왼쪽"), Stop(15, 30, "벤치"), Stop(17, 0, "왼쪽 길 끝"))
        } },
        new VillagerSpec { Id = "marta", Clothes = new Color(0.52f, 0.34f, 0.6f), Hair = new Color(0.35f, 0.33f, 0.35f), Days = new[]
        {
            Day("장이 서는 날", Weekday.Monday | Weekday.Thursday, Stop(6, 0, "오른쪽 길 끝"), Stop(9, 0, "장터 자리"), Stop(18, 0, "우물 오른쪽"), Stop(20, 0, "오른쪽 길 끝")),
            Day("없는 날", Weekday.None, Stop(6, 0, "오른쪽 길 끝"))
        } }
    };

    private static PlaceSpec Place(string name, float x, float z, bool outside = false) => new PlaceSpec { Name = name, At = new Vector2(x, z), Outside = outside };
    private static DaySchedule Day(string name, Weekday days, params ScheduleStop[] stops) => new DaySchedule { name = name, days = days, stops = stops.ToList() };
    private static ScheduleStop Stop(int hour, int minute, string place) => new ScheduleStop { hour = hour, minute = minute, place = place, facing = Facing.South };   // 카메라 쪽을 본다

    // 이웃은 장소 사이를 곧게 걷는다. 자리나 물건을 옮기면 걷는 길이 물건을 뚫지 않는지 함께 본다
    // Lunch 씬을 열고 한 번 누른다. 이미 있는 것은 다시 만들지 않고 연결만 고친다. 새로 만들려면 씬의 Village를 지우고 누른다.
    [MenuItem("Sandwich/마을을 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Object.FindFirstObjectByType<LunchRun>();
        var day = Object.FindFirstObjectByType<ShopDay>();
        var player = Object.FindFirstObjectByType<PlayerMover>();
        var hud = Object.FindFirstObjectByType<LunchHudView>();
        var counter = Object.FindFirstObjectByType<CounterSpot>();
        var shadows = Object.FindFirstObjectByType<FootShadowsView>();
        var market = Object.FindFirstObjectByType<IngredientMarket>();
        var stockPanel = Object.FindFirstObjectByType<StockDeskView>();
        if (run == null || day == null || player == null || hud == null || counter == null || shadows == null || market == null || stockPanel == null)
        {
            Debug.LogError("[마을] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        using var from = new SerializedObject(hud);
        var shopCamera = (Camera)from.FindProperty("view").objectReferenceValue;
        Object font = from.FindProperty("font").objectReferenceValue;

        var village = Object.FindFirstObjectByType<Village>(FindObjectsInactive.Include);
        if (village == null)
            village = Build(shopCamera, shadows);
        var villageCamera = village.GetComponentInChildren<Camera>(true);
        var talk = village.GetComponent<VillageTalk>();
        Link(talk, ("village", village), ("player", player));

        // 물건을 파는 자리와 진열대 위의 팁 항아리
        var itemShop = Object.FindFirstObjectByType<ItemShop>();
        if (itemShop == null)
            itemShop = NewObject("ItemShop", market.transform.parent).AddComponent<ItemShop>();
        itemShop.transform.position = VillageAt + new Vector3(3.9f, 0.05f, 3f);
        Link(itemShop, ("run", run), ("day", day), ("player", player));
        Transform scenery = village.transform.Find("Scenery_Temp");
        Transform jar = scenery.Find("Shelf_TipJar");
        if (jar == null)
            jar = BuildTipJar(scenery);
        var itemPanel = Object.FindFirstObjectByType<ItemShopView>();
        Link(itemPanel, ("shop", itemShop), ("day", day), ("onShelf", jar.gameObject));

        // 가게의 문은 손님이 드나드는 두 곳. 벽에 닿기 전에 누를 수 있게 문에서 안쪽으로 들어온 자리다
        Transform shop = counter.transform.parent;
        Transform right = Spot(shop, "VillageDoor_Right", new Vector3(-8.3f, 0.05f, -24.2f), 0f);
        Transform left = Spot(shop, "VillageDoor_Left", new Vector3(-19.7f, 0.05f, -24.2f), 0f);
        var trip = Object.FindFirstObjectByType<VillageTrip>();
        if (trip == null)
            trip = NewObject("VillageTrip", null).AddComponent<VillageTrip>();
        Link(trip, ("run", run), ("day", day), ("player", player), ("village", village), ("talk", talk), ("market", market), ("shopCamera", shopCamera),
             ("villageCamera", villageCamera), ("villageDoor", village.transform.Find("ShopDoor")), ("morningSpot", counter.transform));
        LinkAll(trip, "shopDoors", right, left);
        LinkAll(trip, "shopScreens", ScreenOf<GuestSignView>(), ScreenOf<ShopDoorButton>(), ScreenOf<TipJarView>());

        var talkView = View<VillageTalkView>(hud.transform, false);
        string art = AssetDatabase.FindAssets("t:UiArt").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
        Link(talkView, ("talk", talk), ("view", villageCamera), ("font", font), ("art", AssetDatabase.LoadAssetAtPath<UiArt>(art)));
        var tripView = View<VillageTripView>(hud.transform, true);
        Link(tripView, ("trip", trip), ("run", run), ("stockPanel", stockPanel), ("itemPanel", itemPanel), ("font", font));

        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[마을] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // ---------- 마을 ----------

    private static Village Build(Camera shopCamera, FootShadowsView shadows)
    {
        GameObject root = NewObject("Village", null);
        root.transform.position = VillageAt;
        var village = root.AddComponent<Village>();
        root.AddComponent<VillageTalk>();
        Spot(root.transform, "ShopDoor", VillageAt + ShopDoorAt, 180f);   // 나오면 카메라 쪽을 본다

        BuildCamera(root.transform, shopCamera);
        BuildScenery(Group(root.transform, "Scenery_Temp"));

        Transform places = Group(root.transform, "Places");
        foreach (PlaceSpec spec in Places)
        {
            var place = NewObject(spec.Name, places).AddComponent<VillagePlace>();
            place.transform.localPosition = new Vector3(spec.At.x, 0f, spec.At.y);
            using var edit = new SerializedObject(place);
            edit.FindProperty("placeName").stringValue = spec.Name;
            edit.FindProperty("outside").boolValue = spec.Outside;
            edit.ApplyModifiedProperties();
        }

        Transform people = Group(root.transform, "Villagers");
        foreach (VillagerSpec spec in Neighbors)
            BuildVillager(people, spec, shadows);
        return village;
    }

    // 가게 카메라와 같은 각도에서 조금 더 멀리
    private static void BuildCamera(Transform root, Camera shopCamera)
    {
        var camera = NewObject("VillageCamera", root).AddComponent<Camera>();
        EditorUtility.CopySerialized(shopCamera, camera);
        EditorUtility.CopySerialized(shopCamera.GetUniversalAdditionalCameraData(), camera.GetUniversalAdditionalCameraData());
        camera.backgroundColor = new Color(0.45f, 0.62f, 0.3f);
        camera.enabled = false;
        camera.transform.rotation = shopCamera.transform.rotation;
        camera.transform.localPosition = CameraTarget - camera.transform.forward * CameraDistance;
    }

    private static void BuildVillager(Transform parent, VillagerSpec spec, FootShadowsView shadows)
    {
        var villager = NewObject(spec.Id, parent).AddComponent<Villager>();
        Link(villager, ("data", DataOf(spec)));
        var body = villager.gameObject.AddComponent<CapsuleCollider>();
        body.center = Vector3.up * 0.8f;
        body.height = 1.6f;
        body.radius = 0.35f;

        // 키는 가게의 캐릭터와 같은 약 1.56m
        Transform t = villager.transform;
        Shape(t, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.5f, 0.6f), spec.Clothes, false);
        Shape(t, PrimitiveType.Sphere, "Hair", new Vector3(0f, 1.2f, -0.06f), Vector3.one * 0.72f, spec.Hair, false);
        Shape(t, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.1f, 0.06f), Vector3.one * 0.67f, new Color(0.96f, 0.82f, 0.68f), false);
        foreach (float side in new[] { -0.14f, 0.14f })   // 어느 쪽을 보는지 알아보게
            Shape(t, PrimitiveType.Sphere, "Eye", new Vector3(side, 1.15f, 0.375f), Vector3.one * 0.09f, new Color(0.17f, 0.1f, 0.06f), false);

        // 발밑 자국은 가게의 것과 같은 그림과 색. 이웃과 함께 움직이고 함께 사라진다
        using var look = new SerializedObject(shadows);
        Vector2 size = look.FindProperty("size").vector2Value;
        var mark = NewObject("FootShadow", t).AddComponent<SpriteRenderer>();
        mark.sprite = (Sprite)look.FindProperty("shape").objectReferenceValue;
        mark.color = look.FindProperty("color").colorValue;
        mark.transform.localPosition = Vector3.up * look.FindProperty("lift").floatValue;
        mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        mark.transform.localScale = new Vector3(size.y, size.y, 1f);   // 몸이 돌아도 모양이 같게 둥글게
    }

    // 이미 있는 시간표는 고치지 않는다. 손으로 바꾼 것이 사라지지 않게
    private static VillagerData DataOf(VillagerSpec spec)
    {
        string path = $"{DataFolder}/Villager_{spec.Id}.asset";
        var data = AssetDatabase.LoadAssetAtPath<VillagerData>(path);
        if (data != null)
            return data;
        MakeFolder(DataFolder);
        data = ScriptableObject.CreateInstance<VillagerData>();
        data.id = spec.Id;
        data.schedules = spec.Days.ToList();
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    // TODO(임시): 아트가 정해지면 통째로 바꾼다
    private static void BuildScenery(Transform parent)
    {
        Color grass = new Color(0.55f, 0.73f, 0.32f), dirt = new Color(0.86f, 0.72f, 0.48f), stone = new Color(0.79f, 0.74f, 0.66f),
              wood = new Color(0.66f, 0.4f, 0.18f), darkWood = new Color(0.42f, 0.25f, 0.13f),
              leaf = new Color(0.36f, 0.6f, 0.26f), iron = new Color(0.3f, 0.3f, 0.33f);

        // 바닥. 발밑 자국(5cm)보다 낮게 겹친다
        Box("Ground", 0f, 4f, 70f, 50f, -1f, 0f, grass, true);
        Flat(PrimitiveType.Cube, "Road", 0f, -0.9f, 60f, 3.4f, 0.01f, dirt);
        Flat(PrimitiveType.Cylinder, "Plaza", 0f, -0.7f, 24.4f, 12.6f, 0.02f, stone);

        House("House_Left", -12.8f, 5.6f, 6f, new Color(0.94f, 0.86f, 0.68f), new Color(0.36f, 0.45f, 0.53f));
        House("House_Shop", -4.2f, 8.8f, 5f, new Color(0.95f, 0.9f, 0.8f), new Color(0.76f, 0.38f, 0.25f));
        House("House_Right", 14f, 6f, 6f, new Color(0.87f, 0.9f, 0.9f), new Color(0.7f, 0.33f, 0.23f));
        Box("ShopSign", -4.2f, 4.7f, 5f, 0.2f, 2.8f, 3.9f, new Color(0.76f, 0.23f, 0.17f), false);

        // 막는 크기는 모델을 잰 값이다 (Docs/이어하기/마을아트_넘겨주기.md)
        var well = Model("Prop_Well", 0.4f, -0.6f).AddComponent<CapsuleCollider>();
        well.center = Vector3.up;
        well.radius = 1.21f;
        well.height = 5f;
        var stall = Model("Prop_Stall", 5.6f, 4.2f).AddComponent<BoxCollider>();   // 오른쪽 앞에 서면 재료를(IngredientMarket), 왼쪽 앞에 서면 물건을 산다(ItemShop)
        stall.center = new Vector3(0f, 1f, 0.4f);
        stall.size = new Vector3(5.52f, 2f, 1.94f);

        Box("Bench", -7.4f, 4.4f, 2.2f, 0.5f, 0f, 0.5f, wood, true);
        Box("AnvilBase", -11f, -3f, 0.7f, 0.7f, 0f, 0.5f, darkWood, true);
        Box("Anvil", -11f, -3f, 1.1f, 0.5f, 0.5f, 0.85f, iron, false);
        Box("FlowerCart", 9f, -3.8f, 2.4f, 1.1f, 0f, 0.8f, wood, true);
        for (int i = 0; i < 6; i++)
            Shape(parent, PrimitiveType.Sphere, "Flowers", new Vector3(8.1f + i * 0.36f, 1f, i % 2 == 0 ? -4f : -3.6f), Vector3.one * 0.5f,
                  i % 3 == 0 ? new Color(0.95f, 0.8f, 0.3f) : i % 3 == 1 ? new Color(0.9f, 0.45f, 0.5f) : Color.white, false);
        Box("MarketBundle", 9.3f, 1.4f, 0.9f, 0.9f, 0f, 0.8f, new Color(0.52f, 0.34f, 0.6f), true);
        Box("Lamp", -12.2f, -4.4f, 0.2f, 0.2f, 0f, 2.8f, darkWood, true);
        Box("Lamp", 9.8f, 3.6f, 0.2f, 0.2f, 0f, 2.8f, darkWood, true);
        foreach (Vector2 at in new[] { new Vector2(-14f, 2.6f), new Vector2(14.4f, 1.8f), new Vector2(2.6f, 8.6f), new Vector2(8.4f, 8.8f) })
        {
            Box("Trunk", at.x, at.y, 0.45f, 0.45f, 0f, 1.8f, darkWood, true);
            Shape(parent, PrimitiveType.Sphere, "Leaves", new Vector3(at.x, 2.6f, at.y), new Vector3(3f, 2.4f, 3f), leaf, false);
        }
        foreach (Vector2 at in new[] { new Vector2(-12.6f, -6f), new Vector2(-3f, -7.4f), new Vector2(2.8f, -7.4f), new Vector2(12.2f, -6f) })
            Shape(parent, PrimitiveType.Sphere, "Bush", new Vector3(at.x, 0.3f, at.y), new Vector3(1.8f, 1.1f, 1.3f), leaf, false);

        // 화면 밖으로 나가지 못하게 막는 보이지 않는 벽
        Wall("Wall_Left", -13.3f, 0f, 1f, 16f);
        Wall("Wall_Right", 13.3f, 0f, 1f, 16f);
        Wall("Wall_Front", 0f, -6.8f, 32f, 1f);
        Wall("Wall_Back", 0f, 5.5f, 32f, 1f);

        GameObject Model(string name, float x, float z)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{ArtFolder}/{name}.fbx"), parent);
            model.transform.localPosition = new Vector3(x, 0f, z);
            return model;
        }

        void Box(string name, float x, float z, float wide, float deep, float bottom, float top, Color color, bool solid) =>
            Shape(parent, PrimitiveType.Cube, name, new Vector3(x, (bottom + top) / 2f, z), new Vector3(wide, top - bottom, deep), color, solid);

        // 바닥에 까는 무늬. 윗면이 top에 온다
        void Flat(PrimitiveType type, string name, float x, float z, float wide, float deep, float top, Color color)
        {
            float half = type == PrimitiveType.Cylinder ? 0.05f : 0.1f;   // 원기둥은 키가 2라 배율이 절반이다
            Shape(parent, type, name, new Vector3(x, top - 0.05f, z), new Vector3(wide, half, deep), color, false);
        }

        void House(string name, float x, float wide, float front, Color wall, Color roof)
        {
            Box(name, x, front + 2.5f, wide, 5f, 0f, 3.1f, wall, true);
            Box(name + "_Roof", x, front + 2.5f, wide + 0.6f, 5.6f, 3.1f, 4f, roof, false);
            Box(name + "_Door", x, front, 1.4f, 0.15f, 0f, 2.3f, wood, false);
            foreach (float side in new[] { -0.33f, 0.33f })
                Box(name + "_Window", x + wide * side, front, 1.2f, 0.15f, 1f, 2.1f, new Color(0.3f, 0.42f, 0.49f), false);
        }

        void Wall(string name, float x, float z, float wide, float deep)
        {
            var box = NewObject(name, parent).AddComponent<BoxCollider>();
            box.transform.localPosition = new Vector3(x, 2f, z);
            box.size = new Vector3(wide, 4f, deep);
        }
    }

    // TODO(임시): 팁 항아리 모형이 생기면 바꾼다
    private static Transform BuildTipJar(Transform scenery)
    {
        Transform jar = Group(scenery, "Shelf_TipJar");
        jar.localPosition = new Vector3(3.75f, 0.95f, 4.15f);
        Shape(jar, PrimitiveType.Cylinder, "Coins", new Vector3(0f, 0.17f, 0f), new Vector3(0.46f, 0.17f, 0.46f), new Color(1f, 0.83f, 0.4f), false);
        Shape(jar, PrimitiveType.Cylinder, "Glass", new Vector3(0f, 0.41f, 0f), new Vector3(0.46f, 0.07f, 0.46f), new Color(0.82f, 0.9f, 0.89f), false);
        Shape(jar, PrimitiveType.Cylinder, "Lid", new Vector3(0f, 0.53f, 0f), new Vector3(0.38f, 0.05f, 0.38f), new Color(0.67f, 0.45f, 0.23f), false);
        return jar;
    }

    // solid: 지나갈 수 없다
    private static void Shape(Transform parent, PrimitiveType type, string name, Vector3 at, Vector3 scale, Color color, bool solid)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = at;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = Paint(color);
        if (type != PrimitiveType.Cube || !solid)
            Object.DestroyImmediate(go.GetComponent<Collider>());
        if (type != PrimitiveType.Cube && solid)
            go.AddComponent<MeshCollider>();   // 납작한 원기둥에는 캡슐이 맞지 않는다
    }

    private static Material Paint(Color color)
    {
        MakeFolder(MaterialFolder);
        string path = $"{MaterialFolder}/M_Temp_{ColorUtility.ToHtmlStringRGB(color)}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;
        material = new Material(Shader.Find("Sandwich/Toon Prop"));
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // ---------- 씬에 놓고 잇기 ----------

    private static GameObject NewObject(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        return go;
    }

    private static Transform Group(Transform parent, string name) => NewObject(name, parent).transform;

    private static Transform Spot(Transform parent, string name, Vector3 position, float turn)
    {
        Transform spot = parent.Find(name);
        if (spot != null)
            return spot;
        spot = Group(parent, name);
        spot.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f));
        return spot;
    }

    // 화면 전체를 덮는 빈 자리. onTop이면 맨 앞에, 아니면 시각 화면의 바로 뒤에 그린다
    private static T View<T>(Transform hud, bool onTop) where T : Component
    {
        var found = Object.FindFirstObjectByType<T>();
        if (found != null)
            return found;
        var rect = NewObject(typeof(T).Name, hud.parent).AddComponent<RectTransform>();
        if (!onTop)
            rect.SetSiblingIndex(hud.GetSiblingIndex());
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect.gameObject.AddComponent<T>();
    }

    private static GameObject ScreenOf<T>() where T : Component
    {
        var view = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
        return view != null ? view.gameObject : null;
    }

    private static void Link(Object target, params (string field, Object value)[] links)
    {
        using var edit = new SerializedObject(target);
        foreach ((string field, Object value) in links)
        {
            if (value == null)
                Debug.LogError($"[마을] {target.name}의 {field}에 넣을 것을 찾지 못했습니다.");
            edit.FindProperty(field).objectReferenceValue = value;
        }
        edit.ApplyModifiedProperties();
    }

    private static void LinkAll(Object target, string field, params Object[] values)
    {
        using var edit = new SerializedObject(target);
        SerializedProperty list = edit.FindProperty(field);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i] == null)
                Debug.LogError($"[마을] {target.name}의 {field} {i + 1}번째에 넣을 것을 찾지 못했습니다.");
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        edit.ApplyModifiedProperties();
    }

    private static void MakeFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        int cut = path.LastIndexOf('/');
        MakeFolder(path.Substring(0, cut));
        AssetDatabase.CreateFolder(path.Substring(0, cut), path.Substring(cut + 1));
    }

    // ---------- 검사 ----------

    [MenuItem("Sandwich/마을 검사")]
    private static void Check()
    {
        List<string> problems = Problems();
        foreach (string problem in problems)
            Debug.LogError($"[마을 검사] {problem}");
        if (problems.Count == 0)
            Debug.Log("[마을 검사] 시간표와 대사가 모두 맞습니다.");
    }

    // 위에 적은 처음 값을 본다. 에셋을 손으로 고친 뒤의 시간표는 Play를 시작할 때 Village가 확인한다
    private static List<string> Problems()
    {
        var problems = new List<string>();
        Dictionary<string, PlaceSpec> places = Places.ToDictionary(place => place.Name);
        foreach (VillagerSpec who in Neighbors)
        {
            problems.AddRange(ScheduleCheck.Problems(who.Id, who.Days, places.Keys));
            foreach (DaySchedule schedule in who.Days)
                for (int i = 1; i < schedule.stops.Count; i++)
                {
                    ScheduleStop from = schedule.stops[i - 1], to = schedule.stops[i];
                    float minutes = Vector2.Distance(places[from.place].At, places[to.place].At) / WalkSpeed;   // 1초가 게임 속 1분
                    if (i + 1 < schedule.stops.Count && minutes > schedule.stops[i + 1].MinuteOfDay - to.MinuteOfDay)
                        problems.Add($"{who.Id}: {to.place}에 닿기 전에 다음 줄의 시각이 됩니다.");
                }
        }

        for (int d = 0; d < 7; d++)
        {
            var today = (Weekday)(1 << d);
            foreach (VillagerSpec who in Neighbors)
                if (VillagerTalk.LinesOf(who.Id, today).Count == 0)
                    problems.Add($"{who.Id}: {today}에 할 말이 없습니다.");
            for (int minute = VillageDay.Start; minute <= VillageDay.End; minute += 10)
                foreach (var crowd in Neighbors.Select(who => VillagerSchedule.StopAt(who.Days, today, minute).place)
                                               .Where(place => !places[place].Outside).GroupBy(place => place).Where(group => group.Count() > 1))
                    problems.Add($"{today} {minute / 60}:{minute % 60:00}: {crowd.Key}에 두 사람이 겹쳐 섭니다.");
        }
        return problems;
    }
}

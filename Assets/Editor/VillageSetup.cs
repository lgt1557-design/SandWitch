using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 우물 광장 마을을 씬 Lunch에 넣고(메뉴 Sandwich > 마을을 씬에 넣기), 시간표와 대사가 맞는지 확인한다(메뉴 Sandwich > 마을 검사). 게임 중에는 쓰이지 않는다.
// 모두 확정한 모델이다. 배치는 시안 Docs/UI/마을_시안.html의 1번.
public static class VillageSetup
{
    private const string ArtFolder = "Assets/_Project/Art/Env/Village";
    private const string ForestFolder = "Assets/_Project/Art/Env/Forest";      // 나무와 덤불은 숲 스테이지의 조각을 다시 쓴다
    private const string PeopleFolder = "Assets/_Project/Art/Characters/Villagers";
    private const string PortraitFolder = "Assets/_Project/Art/UI/Portraits";
    private const string RugPlace = "장터 자리";
    private static readonly Vector3 RugFront = new Vector3(7f, 0.05f, 0.4f);    // 물건을 사려고 서는 자리. 양탄자의 왼쪽 옆이라 모자가 물건을 가리지 않는다 (마을 가운데에서)
    private static readonly Vector3 JarOnRug = new Vector3(0.02f, 0.03f, 0.23f);   // 양탄자의 가운데에서
    private static readonly Vector3 CarpenterAt = new Vector3(11.7f, 0f, -2f);
    private static readonly Vector3 WorkbenchFront = new Vector3(10.9f, 0.05f, -4.9f);   // 탁자를 사려고 서는 자리. 더 오른쪽이면 주인공이 화면 밖으로 나간다
    private static readonly Vector3 NoticeBoardAt = new Vector3(-6f, 0.05f, -4.8f);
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
        public string Figure;    // 모델 프리팹
        public DaySchedule[] Days;
    }

    // 아래 대화창에 가리지 않게 z는 -2.2까지만 앞으로 둔다
    private static readonly PlaceSpec[] Places =
    {
        Place("왼쪽 집", -12.8f, 5.5f, true), Place("오른쪽 집", 14f, 5.5f, true),
        Place("왼쪽 길 끝", -19f, -0.9f, true), Place("오른쪽 길 끝", 19f, -0.9f, true),
        Place("모루 옆", -7.6f, -2f), Place("꽃수레 옆", 9f, -1.9f), Place("꽃수레 앞", 5.2f, -2.1f),
        Place("장터 자리", 10.2f, -0.3f), Place("벤치", -7.4f, 3.2f),
        Place("우물 왼쪽", -1.8f, -2.2f), Place("우물 오른쪽", 2.6f, -1.6f),
        Place("가게 앞", -1.4f, 2.8f), Place("물건 가게 앞", 4.4f, 2.4f)
    };

    // TODO(임시): 이웃과 성격은 사용자가 고름(2026-12-30). 시각은 임시
    private static readonly VillagerSpec[] Neighbors =
    {
        new VillagerSpec { Id = "bruno", Figure = "Villager_Bruno", Days = new[]
        {
            Day("쉬는 날", Weekday.Sunday, Stop(6, 0, "왼쪽 집"), Stop(10, 0, "벤치"), Stop(15, 0, "우물 왼쪽"), Stop(19, 0, "왼쪽 집")),
            Day("일하는 날", Weekday.None, Stop(6, 0, "왼쪽 집"), Stop(8, 0, "모루 옆"), Stop(12, 0, "벤치"), Stop(13, 0, "모루 옆"), Stop(18, 0, "우물 왼쪽"), Stop(21, 0, "왼쪽 집"))
        } },
        new VillagerSpec { Id = "lily", Figure = "Villager_Lily", Days = new[]
        {
            Day("날마다", Weekday.None, Stop(6, 0, "오른쪽 집"), Stop(7, 0, "우물 오른쪽"), Stop(8, 30, "꽃수레 옆"), Stop(14, 0, "물건 가게 앞"), Stop(15, 0, "꽃수레 옆"), Stop(19, 0, "오른쪽 집"))
        } },
        new VillagerSpec { Id = "pip", Figure = "Villager_Pip", Days = new[]
        {
            Day("편지가 없는 날", Weekday.Sunday, Stop(6, 0, "왼쪽 길 끝"), Stop(13, 0, "가게 앞"), Stop(17, 0, "왼쪽 길 끝")),
            Day("편지 도는 날", Weekday.None, Stop(6, 0, "왼쪽 길 끝"), Stop(8, 0, "가게 앞"), Stop(9, 30, "물건 가게 앞"), Stop(11, 0, "꽃수레 앞"), Stop(13, 0, "우물 왼쪽"), Stop(15, 30, "벤치"), Stop(17, 0, "왼쪽 길 끝"))
        } },
        new VillagerSpec { Id = "marta", Figure = "Villager_Marta", Days = new[]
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
        Link(village.GetComponent<NightView>(), ("day", day), ("player", player.transform));

        // 물건을 파는 자리와 마르타의 양탄자 위의 팁 항아리
        Transform itemSpot = market.transform.parent.Find("ItemShop");   // 목수의 자리(CarpenterShop)도 같은 부품이라 이름으로 찾는다
        var itemShop = itemSpot != null ? itemSpot.GetComponent<ItemShop>() : null;
        if (itemShop == null)
            itemShop = NewObject("ItemShop", market.transform.parent).AddComponent<ItemShop>();
        itemShop.transform.position = VillageAt + RugFront;
        Link(itemShop, ("run", run), ("day", day), ("player", player), ("wares", village.GetComponent<VillagerWares>()));
        Transform rug = village.transform.Find("Scenery/Prop_MarketRug");
        Transform jar = rug.Find("Shelf_TipJar");
        if (jar == null)
            jar = BuildTipJar(rug);
        var itemPanel = hud.transform.parent.Find("ItemShopView").GetComponent<ItemShopView>();
        Link(itemPanel, ("shop", itemShop), ("day", day), ("onShelf", jar.gameObject));

        Transform tables = market.transform.parent.Find("CarpenterShop");
        if (tables != null)
            tables.position = VillageAt + WorkbenchFront;

        Transform hiring = market.transform.parent.Find("HiringBoard");
        if (hiring != null)
            hiring.position = VillageAt + NoticeBoardAt;

        // 가게의 문은 손님이 드나드는 두 곳. 벽에 닿기 전에 누를 수 있게 문에서 안쪽으로 들어온 자리다
        Transform shop = counter.transform.parent;
        Transform right = Spot(shop, "VillageDoor_Right", new Vector3(-8.3f, 0.05f, -24.2f), 0f);
        Transform left = Spot(shop, "VillageDoor_Left", new Vector3(-19.7f, 0.05f, -24.2f), 0f);
        var trip = Object.FindFirstObjectByType<VillageTrip>();
        if (trip == null)
            trip = NewObject("VillageTrip", null).AddComponent<VillageTrip>();
        Link(trip, ("run", run), ("day", day), ("player", player), ("village", village), ("talk", talk), ("market", market), ("shopCamera", shopCamera),
             ("villageCamera", villageCamera), ("villageDoor", village.transform.Find("ShopDoor")), ("morningSpot", Spot(shop, "MorningSpot", MotionSetup.MorningSpot, 180f)));
        LinkAll(trip, "shopDoors", right, left);
        LinkAll(trip, "itemShops", Object.FindObjectsByType<ItemShop>(FindObjectsSortMode.None));
        LinkAll(trip, "shopScreens", ScreenOf<GuestSignView>(), ScreenOf<ShopDoorButton>());

        var talkView = View<VillageTalkView>(hud.transform, false);
        string art = AssetDatabase.FindAssets("t:UiArt").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
        Link(talkView, ("talk", talk), ("view", villageCamera), ("font", font), ("art", AssetDatabase.LoadAssetAtPath<UiArt>(art)));
        var tripView = View<VillageTripView>(hud.transform, true);
        Link(tripView, ("trip", trip), ("run", run), ("stockPanel", stockPanel), ("font", font), ("art", AssetDatabase.LoadAssetAtPath<UiArt>(art)));
        LinkAll(tripView, "itemPanels", Object.FindObjectsByType<ItemShopView>(FindObjectsSortMode.None));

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
        BuildScenery(Group(root.transform, "Scenery"), shadows);
        BuildNight(root);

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

        // 마르타가 오는 날에는 하루 종일 양탄자를 편다
        var wares = root.AddComponent<VillagerWares>();
        Link(wares, ("village", village), ("owner", people.Find("marta").GetComponent<Villager>()), ("place", places.Find(RugPlace).GetComponent<VillagePlace>()),
             ("wares", root.transform.Find("Scenery/Prop_MarketRug").gameObject));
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

    // 저녁과 밤의 빛. 자리는 등불과 창문 모델을 잰 값이다 (Docs/Art/모델/만들기/마을/front.py)
    private static void BuildNight(GameObject root)
    {
        var camera = root.GetComponentInChildren<Camera>(true);
        // 카메라에 잡히기만 하면 셰이더가 화면을 채운다. 발밑 자국(0)까지 어둡게 하고, 빛(11)은 그 위에 그린다
        MeshRenderer shade = Panel("NightShade", camera.transform, NightMaterial("M_Village_Night", "Sandwich/Village Night"), 10);
        shade.transform.localPosition = Vector3.forward * 5f;

        Transform glows = Group(root.transform, "NightGlows");
        Material bulb = NightMaterial("M_Village_GlowBulb", "Sandwich/Village Glow"), window = NightMaterial("M_Village_GlowWindow", "Sandwich/Village Glow");
        window.SetFloat("_Round", 0f);
        Bulb(-11.6f, 2.72f, 2.6f, 2.6f);
        Bulb(10.5f, 2.72f, 4.5f, 2.6f);
        Bulb(-5.44f, 2.05f, 4.8f, 1.8f);    // 가게 문 양옆
        Bulb(-2.96f, 2.05f, 4.8f, 1.8f);
        Bulb(-10.4f, 0.6f, -2.5f, 2.4f);    // 화덕
        Window(-6.82f, 4.8f);
        Window(-1.58f, 4.8f);
        Window(-14.15f, 5.8f);
        Window(15.35f, 5.8f);

        var night = root.AddComponent<NightView>();
        Link(night, ("view", camera), ("shade", shade), ("glows", glows.gameObject));
        using var edit = new SerializedObject(night);
        SerializedProperty lamps = edit.FindProperty("lamps");
        Pool(-11.5f, 2.85f, 6.5f, 1f);
        Pool(10.5f, 4.65f, 6.8f, 1f);
        Pool(-4.2f, 4.4f, 6.5f, 0.95f);
        Pool(-10.4f, -2.3f, 3f, 0.8f);
        edit.ApplyModifiedProperties();

        // 등불의 불빛. 카메라를 마주 보게 세우고, 벽에 파묻히지 않게 카메라 쪽으로 당긴다
        void Bulb(float x, float y, float z, float wide)
        {
            Transform glow = Panel("Bulb", glows, bulb, 11).transform;
            glow.localPosition = new Vector3(x, y, z);
            glow.position = Vector3.MoveTowards(glow.position, camera.transform.position, 1.2f);
            glow.rotation = camera.transform.rotation;
            glow.localScale = Vector3.one * wide;
        }

        void Window(float x, float z)
        {
            Transform glow = Panel("Window", glows, window, 11).transform;
            glow.localPosition = new Vector3(x, 1.53f, z);
            glow.localScale = new Vector3(1.5f, 1.05f, 1f);
        }

        MeshRenderer Panel(string name, Transform parent, Material material, int order)
        {
            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = name;
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(parent, false);
            var renderer = panel.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sortingOrder = order;
            return renderer;
        }

        void Pool(float x, float z, float radius, float strength)
        {
            lamps.arraySize++;
            SerializedProperty lamp = lamps.GetArrayElementAtIndex(lamps.arraySize - 1);
            lamp.FindPropertyRelative("at").vector3Value = new Vector3(x, 0f, z);
            lamp.FindPropertyRelative("radius").floatValue = radius;
            lamp.FindPropertyRelative("strength").floatValue = strength;
        }
    }

    private static Material NightMaterial(string name, string shader)
    {
        string path = $"{ArtFolder}/Materials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
            AssetDatabase.CreateAsset(material = new Material(Shader.Find(shader)), path);
        return material;
    }

    private static void BuildVillager(Transform parent, VillagerSpec spec, FootShadowsView shadows)
    {
        var villager = NewObject(spec.Id, parent).AddComponent<Villager>();
        Link(villager, ("data", DataOf(spec)));
        var body = villager.gameObject.AddComponent<CapsuleCollider>();
        body.center = Vector3.up * 0.8f;
        body.height = 1.6f;
        body.radius = 0.35f;

        // 크기(약 1.56m), 옷, 표정, 동작은 프리팹이 가진다
        Transform t = villager.transform;
        var figure = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PeopleFolder}/{spec.Figure}.prefab"), t);
        Link(villager.gameObject.AddComponent<VillagerView>(), ("figure", figure.GetComponent<GuestFigure>()));

        AddShadow(t, shadows);
    }

    // 발밑 자국은 가게의 것과 같은 그림과 색. 몸과 함께 움직이고 함께 사라진다
    internal static void AddShadow(Transform body, FootShadowsView shadows)
    {
        using var look = new SerializedObject(shadows);
        float size = look.FindProperty("size").vector2Value.y;
        var mark = NewObject("FootShadow", body).AddComponent<SpriteRenderer>();
        mark.sprite = (Sprite)look.FindProperty("shape").objectReferenceValue;
        mark.color = look.FindProperty("color").colorValue;
        mark.transform.localPosition = Vector3.up * look.FindProperty("lift").floatValue;
        mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        mark.transform.localScale = new Vector3(size, size, 1f) / body.localScale.x;   // 몸이 돌아도 모양이 같게 둥글게
    }

    // 이미 있는 시간표는 고치지 않고 초상화만 잇는다. 손으로 바꾼 것이 사라지지 않게
    private static VillagerData DataOf(VillagerSpec spec)
    {
        string path = $"{DataFolder}/Villager_{spec.Id}.asset";
        var data = AssetDatabase.LoadAssetAtPath<VillagerData>(path);
        if (data == null)
        {
            MakeFolder(DataFolder);
            data = ScriptableObject.CreateInstance<VillagerData>();
            data.id = spec.Id;
            data.schedules = spec.Days.ToList();
            AssetDatabase.CreateAsset(data, path);
        }
        string face = $"{PortraitFolder}/UI_Portrait_{spec.Figure.Replace("Villager_", "")}";
        Link(data, ("portrait", AssetDatabase.LoadAssetAtPath<Sprite>(face + "_Normal.png")), ("happyPortrait", AssetDatabase.LoadAssetAtPath<Sprite>(face + "_Happy.png")));
        return data;
    }

    private static void BuildScenery(Transform parent, FootShadowsView shadows)
    {
        // 바닥. 모델에는 충돌체가 없어서 밟는 판을 따로 둔다. 광장 돌의 높이가 0이다
        var floor = Model("Env_VillageGround", 0f, 0f).AddComponent<BoxCollider>();
        floor.center = new Vector3(0f, -0.5f, 4f);
        floor.size = new Vector3(70f, 1f, 50f);

        // 막는 크기는 모델을 잰 값이다 (Docs/이어하기/마을아트_넘겨주기.md)
        var well = Model("Prop_Well", 0.4f, -0.6f).AddComponent<CapsuleCollider>();
        well.center = Vector3.up;
        well.radius = 1.21f;
        well.height = 5f;
        Solid("Prop_ShopFront", -4.2f, 5f, 8.9f, 4f, -0.44f, 4.8f);
        Solid("Prop_HouseL", -12.8f, 6f, 5.68f, 4f, -0.44f, 4.8f);
        Solid("Prop_HouseR", 14f, 6f, 6.08f, 4f, -0.44f, 4.8f);
        Solid("Prop_Bench", -6.9f, 4.2f, 2.2f, 1f, -0.26f, 0.26f);
        Solid("Prop_LampPost", -11.6f, 2.6f, 0.38f, 3.2f, -0.19f, 0.19f);
        Solid("Prop_LampPost", 10.5f, 4.5f, 0.38f, 3.2f, -0.19f, 0.19f);
        Solid("Prop_VegShop", 2.8f, 4.2f, 4.2f, 2f, -0.74f, 1.37f);    // 앞에 서면 야채를 산다(IngredientMarket)
        Solid("Prop_MeatShop", 7.5f, 4.2f, 4.4f, 2f, -0.54f, 1.75f);

        Solid("Prop_Forge", -9.75f, -2.3f, 2.61f, 1f, -0.48f, 0.55f, 0.085f);
        Solid("Prop_FlowerCart", 7.4f, -2.9f, 2.6f, 1f, -0.63f, 0.63f, -0.26f);
        Solid("Prop_MarketRug", 8.7f, 0.55f, 2.04f, 0.5f, -0.57f, 0.57f);   // VillagerWares가 켜고 끈다

        // 목수. 왼쪽 위의 톱 간판 기둥과 통나무, 의자를 한 상자로 막는다. 물건을 파는 자리는 Shop/CarpenterShop
        Solid("Prop_Workbench", 11.7f, -3.2f, 2.83f, 1.2f, -0.97f, 0.67f, -0.325f);
        Solid("Prop_NoticeBoard", -6f, -4.8f, 2.04f, 1.37f, -0.44f, 0.56f);   // 직원 알림판. 여는 자리는 Shop/HiringBoard
        var carpenter = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PeopleFolder}/Villager_Beaver.prefab"), parent);
        carpenter.transform.SetLocalPositionAndRotation(CarpenterAt, Quaternion.Euler(0f, 180f, 0f));   // 카메라 쪽을 본다
        AddShadow(carpenter.transform, shadows);

        // 모두 보이지 않는 벽의 바깥이라 충돌체가 없다
        Dictionary<string, Mesh> forest = AssetDatabase.LoadAllAssetsAtPath(ForestFolder + "/Env_Forest.fbx").OfType<Mesh>().ToDictionary(mesh => mesh.name);
        Material bark = AssetDatabase.LoadAssetAtPath<Material>(ForestFolder + "/Materials/M_Forest_Bark0.mat"),
                 leaf = AssetDatabase.LoadAssetAtPath<Material>(ForestFolder + "/Materials/M_Forest_Leaf0.mat");
        Tree(-14f, 2.6f, 1f, 0f);
        Tree(14.4f, 1.8f, 1f, 70f);
        Tree(2.6f, 8.6f, 1.1f, 140f);
        Tree(8.4f, 8.8f, 1.2f, 220f);
        Bush(-12.6f, -6f);
        Bush(-3f, -7.4f);
        Bush(2.8f, -7.4f);
        Bush(12.2f, -6f);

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

        // 지나갈 수 없는 모델. near와 far는 원점에서 앞(카메라 쪽)과 뒤까지, side는 가운데가 옆으로 치우친 만큼
        void Solid(string name, float x, float z, float wide, float tall, float near, float far, float side = 0f)
        {
            var box = Model(name, x, z).AddComponent<BoxCollider>();
            box.center = new Vector3(side, tall / 2f, (near + far) / 2f);
            box.size = new Vector3(wide, tall, far - near);
        }

        // 줄기 하나에 잎 뭉치 넷
        void Tree(float x, float z, float size, float turn)
        {
            Transform tree = Group(parent, "Tree");
            tree.localPosition = new Vector3(x, 0f, z);
            tree.localScale = Vector3.one * size;
            Piece(tree, "Env_Trunk_C", bark, Vector3.zero, new Vector3(1.5f, 0.75f, 1.5f), turn);
            Piece(tree, "Env_Leaves_A", leaf, new Vector3(-0.85f, 2.3f, 0.1f), Vector3.one * 2.1f, turn);
            Piece(tree, "Env_Leaves_B", leaf, new Vector3(0.85f, 2.45f, 0.05f), Vector3.one * 2.1f, turn + 97f);
            Piece(tree, "Env_Leaves_A", leaf, new Vector3(0f, 2.2f, -0.7f), Vector3.one * 2f, turn + 194f);
            Piece(tree, "Env_Leaves_B", leaf, new Vector3(0f, 3.2f, 0.2f), Vector3.one * 2.4f, turn + 291f);
        }

        void Bush(float x, float z)
        {
            Transform bush = Group(parent, "Bush");
            bush.localPosition = new Vector3(x, 0f, z);
            Piece(bush, "Env_Bush_A", leaf, new Vector3(-0.4f, 0.35f, 0f), Vector3.one * 1.3f, 40f);
            Piece(bush, "Env_Bush_B", leaf, new Vector3(0.45f, 0.3f, -0.05f), Vector3.one * 1.15f, 200f);
        }

        void Piece(Transform whole, string mesh, Material material, Vector3 at, Vector3 size, float turn)
        {
            GameObject piece = NewObject(mesh, whole);
            piece.AddComponent<MeshFilter>().sharedMesh = forest[mesh];
            piece.AddComponent<MeshRenderer>().sharedMaterial = material;
            piece.transform.localPosition = at;
            piece.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            piece.transform.localScale = size;
        }

        void Wall(string name, float x, float z, float wide, float deep)
        {
            var box = NewObject(name, parent).AddComponent<BoxCollider>();
            box.transform.localPosition = new Vector3(x, 2f, z);
            box.size = new Vector3(wide, 4f, deep);
        }
    }

    // 팔리면 ItemShopView가 숨긴다
    private static Transform BuildTipJar(Transform rug)
    {
        var jar = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{ArtFolder}/Prop_TipJar.fbx"), rug);
        jar.name = "Shelf_TipJar";
        jar.transform.localPosition = JarOnRug;
        return jar.transform;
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

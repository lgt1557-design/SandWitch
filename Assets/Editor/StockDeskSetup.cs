using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 재료 준비를 씬에 넣고(메뉴 Sandwich > 재료 준비를 씬에 넣기), 규칙이 기획대로인지 확인한다(메뉴 Sandwich > 재료 준비 검사). 게임 중에는 쓰이지 않는다.
public static class StockDeskSetup
{
    private const string RulesPath = "Assets/_Project/Data/Lunch/LunchRules.asset";
    private const string LookPath = "Assets/_Project/Data/BinFoodLook.asset";
    private const string ShopArt = "Assets/_Project/Art/Env/Shop/";
    private const int Orders = 400;

    // Lunch 씬을 열고 한 번 누른다. 이미 있는 것은 다시 만들지 않고 연결만 고친다. 뒤쪽에 놓는 것의 자리는 BackAreaSetup이 정하고, 새로 만들었으면 "뒤쪽 구역을 씬에 넣기"까지 누른다.
    [MenuItem("Sandwich/재료 준비를 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Object.FindFirstObjectByType<LunchRun>();
        var hud = Object.FindFirstObjectByType<LunchHudView>();
        var counter = Object.FindFirstObjectByType<CounterSpot>();
        if (run == null || hud == null || counter == null)
        {
            Debug.LogError("[재료 준비] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        var day = Object.FindFirstObjectByType<ShopDay>();
        var input = Object.FindFirstObjectByType<TypingInput>();
        var player = Object.FindFirstObjectByType<PlayerMover>();
        Transform shop = counter.transform.parent;

        // 화면의 오른쪽이 x가 커지는 쪽이다. 도마는 부엌의 손질대 앞, 상점은 마을의 두 상점 앞(VillageSetup의 Prop_VegShop, Prop_MeatShop)
        var board = PlaceDesk<CuttingBoard>(shop, "Board_Meat", DeskZones.MeatOnly, BackAreaSetup.MeatSpot, BackAreaSetup.DeskTurn);
        PlaceDesk<CuttingBoard>(shop, "Board_Vegetable", DeskZones.VegetableOnly, BackAreaSetup.VegetableSpot, BackAreaSetup.DeskTurn);
        var market = PlaceDesk<IngredientMarket>(shop, "Market_Meat", DeskZones.MeatOnly, new Vector3(7.5f, 0.05f, -197f));
        PlaceDesk<IngredientMarket>(shop, "Market_Vegetable", DeskZones.VegetableOnly, new Vector3(1.8f, 0.05f, -197f));
        PlacePrepTables(shop);
        var bed = Place<ShopBed>(shop, "ShopBed", BackAreaSetup.BedSpot);   // 침대(Prop_Bed)의 왼쪽과 발치에서 닿는다
        PlaceBed(shop);
        // 같은 일을 하는 자리끼리 서로 잇는다
        foreach (StockDesk desk in LinkGroup<CuttingBoard>().Concat(LinkGroup<IngredientMarket>()))
            Link(desk, ("run", run), ("day", day), ("typingInput", input), ("player", player));
        Link(bed, ("run", run), ("player", player), ("day", day));

        // 남은 시간 화면(LunchHudView)의 바로 뒤에 그린다
        var view = PlaceView<StockDeskView>(hud.transform, "StockDeskView");
        var door = PlaceView<ShopDoorButton>(hud.transform, "ShopDoorButton");
        using var from = new SerializedObject(hud);
        Link(view, ("run", run), ("day", day), ("board", board), ("market", market), ("bed", bed), ("player", player.transform),
             ("foodLook", AssetDatabase.LoadAssetAtPath<BinFoodLook>(LookPath)),
             ("font", from.FindProperty("font").objectReferenceValue), ("view", from.FindProperty("view").objectReferenceValue));
        Link(door, ("run", run), ("board", board), ("font", from.FindProperty("font").objectReferenceValue));
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[재료 준비] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // 이 재료를 다루는 자리가 이미 있으면 그대로 쓴다
    private static T PlaceDesk<T>(Transform parent, string objectName, DeskZones zones, Vector3 position, float turn = 0f) where T : StockDesk
    {
        ZoneType zone = zones == DeskZones.MeatOnly ? ZoneType.Meat : ZoneType.Vegetable;
        T found = Object.FindObjectsByType<T>(FindObjectsSortMode.None).FirstOrDefault(desk => !desk.CanFlip && desk.Zone == zone);
        if (found != null)
            return found;
        var go = new GameObject(objectName);
        Undo.RegisterCreatedObjectUndo(go, "재료 준비");
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f));
        var made = go.AddComponent<T>();
        using var edit = new SerializedObject(made);
        edit.FindProperty("zones").enumValueIndex = (int)zones;
        edit.FindProperty("enterRadius").floatValue = typeof(T) == typeof(IngredientMarket) ? 1.2f : 0.8f;   // TODO(임시)
        edit.FindProperty("leaveRadius").floatValue = typeof(T) == typeof(IngredientMarket) ? 1.5f : 1.1f;   // TODO(임시)
        edit.ApplyModifiedProperties();
        return made;
    }

    // 부엌의 손질대 둘. 조리대와의 사이를 막던 옛 벽은 끄고, 뒷벽에서 막는다
    // 카메라는 손질대 앞에 선 주인공의 모자가 보일 만큼 뒤로 물린다 (Docs/UI/손질자리_시안.html)
    private static void PlacePrepTables(Transform shop)
    {
        if (shop.Find("Prop_MeatPrep") != null)
            return;
        Table("Prop_MeatPrep", BackAreaSetup.MeatDesk);
        Table("Prop_VegPrep", BackAreaSetup.VegetableDesk);
        var wall = new GameObject("Wall_BehindTables").AddComponent<BoxCollider>();
        Undo.RegisterCreatedObjectUndo(wall.gameObject, "재료 준비");
        wall.transform.SetParent(shop, false);
        BackAreaSetup.PutBackWall(wall);

        foreach (Collider old in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            if (old.name == "Wall_Mid")
                Change(old, () => old.enabled = false);
            else if (old.name == "PrepTable")   // 손질대에 겹쳐 비친다
                Change(old.gameObject, () => old.gameObject.SetActive(false));
        Change(Camera.main.transform, () => Camera.main.transform.position = new Vector3(-14f, 16.23f, -30.66f));

        void Table(string model, Vector3 position)
        {
            var table = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ShopArt + model + ".fbx"), shop);
            Undo.RegisterCreatedObjectUndo(table, "재료 준비");
            table.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, BackAreaSetup.DeskTurn, 0f));
            BackAreaSetup.BlockDesk(table);
        }

        void Change(Object target, System.Action change)
        {
            Undo.RecordObject(target, "재료 준비");
            change();
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }

    private static StockDesk[] LinkGroup<T>() where T : StockDesk
    {
        StockDesk[] desks = Object.FindObjectsByType<T>(FindObjectsSortMode.None);
        foreach (StockDesk desk in desks)
        {
            StockDesk[] rest = desks.Where(other => other != desk).ToArray();
            using var edit = new SerializedObject(desk);
            SerializedProperty others = edit.FindProperty("others");
            others.arraySize = rest.Length;
            for (int i = 0; i < rest.Length; i++)
                others.GetArrayElementAtIndex(i).objectReferenceValue = rest[i];
            edit.ApplyModifiedProperties();
        }
        return desks;
    }

    // 막는 크기는 모델을 잰 값이다 (Docs/이어하기/잠자리_넘겨주기.md)
    private static void PlaceBed(Transform shop)
    {
        if (shop.Find("Prop_Bed") != null)
            return;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ShopArt + "Prop_Bed.fbx"), shop);
        Undo.RegisterCreatedObjectUndo(model, "재료 준비");
        model.transform.position = BackAreaSetup.Bed;
        Block(new Vector3(0f, 0.5f, 0f), new Vector3(1.3f, 1f, 2.2f));
        Block(new Vector3(-0.88f, 0.5f, 0.88f), new Vector3(0.46f, 1f, 0.46f));   // 협탁

        void Block(Vector3 center, Vector3 size)
        {
            var box = model.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }
    }

    private static T Place<T>(Transform parent, string objectName, Vector3 position) where T : Component
    {
        var found = Object.FindFirstObjectByType<T>();
        if (found != null)
            return found;
        var go = new GameObject(objectName);
        Undo.RegisterCreatedObjectUndo(go, "재료 준비");
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        return go.AddComponent<T>();
    }

    // 화면 전체를 덮는 빈 자리. front의 바로 뒤에 그린다
    private static T PlaceView<T>(Transform front, string objectName) where T : Component
    {
        var found = Object.FindFirstObjectByType<T>();
        if (found != null)
            return found;
        var go = new GameObject(objectName, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "재료 준비");
        go.transform.SetParent(front.parent, false);
        go.transform.SetSiblingIndex(front.GetSiblingIndex());
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return go.AddComponent<T>();
    }

    private static void Link(Object target, params (string field, Object value)[] links)
    {
        using var edit = new SerializedObject(target);
        foreach ((string field, Object value) in links)
        {
            if (value == null)
                Debug.LogError($"[재료 준비] {target.name}의 {field}에 넣을 것을 찾지 못했습니다.");
            edit.FindProperty(field).objectReferenceValue = value;
        }
        edit.ApplyModifiedProperties();
    }

    [MenuItem("Sandwich/재료 준비 검사")]
    private static void Check()
    {
        var rules = AssetDatabase.LoadAssetAtPath<LunchRules>(RulesPath);
        List<IngredientData> items = rules.Level.MeatBins.Concat(rules.Level.VegetableBins).ToList();
        int failed = 0;
        void Expect(bool right, string rule)
        {
            if (right)
                return;
            failed++;
            Debug.LogError($"[재료 검사] 틀림: {rule}");
        }
        LunchStock StockOf(System.Func<IngredientData, int> slices)
        {
            var stock = new LunchStock();
            foreach (IngredientData item in items)
                stock.Add(item, 1, slices(item));
            return stock;
        }

        Expect(items.Select(item => item.Id).Distinct().Count() == items.Count, "재료마다 id가 다르다");

        LunchStock some = StockOf(_ => 5);
        Expect(some.TrySlice(items[0], 30) && some.SlicesOf(items[0]) == 35 && some.ChunksOf(items[0]) == 0, "덩어리 하나가 30장이 된다");
        Expect(!some.TrySlice(items[0], 30) && some.SlicesOf(items[0]) == 35, "덩어리가 없으면 썰 수 없다");
        var saved = new ShopProgress(new ShopSaveData { version = 3, day = 1, stock = some.ToSaveData() });
        Expect(saved.Stock.SlicesOf(items[0]) == 35 && saved.Stock.ChunksOf(items[1]) == 1, "저장했다 읽어도 재료가 그대로다");

        // 재료가 넉넉하면 물과 빵이 나오지 않고, 다 쓸 때까지 시켜도 있는 것보다 많이 시키지 않는다
        OpenGoods all = rules.GoodsAt(rules.FullReputation);
        LunchStock plenty = StockOf(_ => 100000);
        var orders = new LunchOrders(rules, plenty, all.Orders, all);
        Expect(Enumerable.Range(0, Orders).All(_ => !orders.Next(0).IsBread), "재료가 넉넉하면 물과 빵을 시키지 않는다");

        LunchStock day = StockOf(_ => rules.FirstSlices);
        orders = new LunchOrders(rules, day, all.Orders, all);
        List<LunchGuest> guests = Enumerable.Range(0, Orders).Select(_ => orders.Next(0)).ToList();
        int made = guests.TakeWhile(guest => !guest.IsBread).Count();
        Expect(items.All(item => day.FreeOf(item) >= 0), "있는 재료보다 많이 시키지 않는다");
        Expect(guests.Last().IsBread, "재료가 다 떨어지면 물과 빵을 시킨다");
        LunchGuest first = guests[0];
        int before = day.FreeOf(first.Order.Amounts.Keys.First());
        day.Release(first.Order.Amounts);
        Expect(day.FreeOf(first.Order.Amounts.Keys.First()) > before, "떠난 손님의 재료는 돌아온다");

        // 처음과 중간에도 열린 재료만 시키고, 영업 중에 새 메뉴가 열리면 그 재료도 시킨다
        foreach (int reputation in rules.Steps.Select(step => step.Reputation).Distinct())
        {
            OpenGoods open = rules.GoodsAt(reputation);
            orders = new LunchOrders(rules, StockOf(_ => 100000), open.Orders, open);
            List<LunchGuest> asked = Enumerable.Range(0, 60).Select(_ => orders.Next(0)).ToList();
            Expect(asked.All(guest => !guest.IsBread && guest.Order.Amounts.Keys.All(open.Has) && open.Menus.Contains(guest.Recipe)), $"평판 {reputation}: 열린 메뉴와 재료로만 시킨다");
            Expect(open.Orders.All(order => asked.Any(guest => guest.Order.Stage == order.Stage)), $"평판 {reputation}: 열린 주문이 모두 나온다");
        }
        OpenGoods start = rules.GoodsAt(0), next = rules.GoodsAt(rules.NextStep(0).Reputation);
        orders = new LunchOrders(rules, StockOf(_ => 100000), start.Orders, start);
        orders.SetOpen(next);
        Expect(Enumerable.Range(0, 60).Select(_ => orders.Next(0)).Any(guest => guest.Order.Amounts.Keys.Any(next.Fresh.Contains)), "영업 중에 열린 메뉴를 바로 시킨다");

        orders = new LunchOrders(rules, StockOf(_ => 0), all.Orders, all);
        Expect(orders.Next(0).IsBread, "썬 것이 없으면 물과 빵이다");
        Expect(orders.NextTakeout() == null, "썬 것이 없으면 포장 손님은 오지 않는다");
        CheckTakeout(rules, StockOf(_ => 100000), start, Expect);
        CheckClaims(rules, StockOf(_ => 100000), start, Expect);
        CheckParties(rules, StockOf(_ => 100000), start, Expect);
        CheckLine(rules, StockOf(_ => 100000), start, Expect);
        Debug.Log($"[재료 검사] 틀림 {failed}개. 썬 것 {rules.FirstSlices}장씩이면 첫 물과 빵까지 주문 {made}개");
    }

    // 들어온 손님이 모두 바로 자리에 닿았다고 친다. 게임에서는 걸어가서 앉은 뒤다
    private static void SeatAll(GuestQueue queue)
    {
        foreach (LunchGuest guest in queue.Here.ToList())
            queue.Arrive(guest);
    }

    // 함께 온 일행은 둘 다 앉아야 주문하고, 둘 다 일어나야 다음 일행이 앉는다
    private static void CheckParties(LunchRules rules, LunchStock stock, OpenGoods open, System.Action<bool, string> expect)
    {
        GuestQueue queue = null;
        for (int i = 0; i < 200 && (queue == null || queue.Here.Count < 2); i++)   // 가끔은 혼자 오므로 둘이 올 때까지 연다
        {
            queue = new GuestQueue(rules, 1, true);
            queue.OpenDoor(stock, open.Orders, open, 0f);
        }
        expect(queue.Here.Count == 2 && queue.Here.All(guest => guest.Table == 0) && queue.Here.Count(guest => guest.IsAcross) == 1, "일행 둘은 한 테이블에 마주 앉는다");
        if (queue.Here.Count < 2)
            return;
        queue.Tick(rules.PatienceSeconds + 1f, true);
        expect(queue.Waiting.Count == 0 && queue.Here.All(guest => guest.Patience == 1f), "앉기 전에는 주문하지 않고 인내심도 닳지 않는다");
        LunchGuest first = queue.Here[0], second = queue.Here[1];
        queue.Arrive(first);
        expect(queue.Waiting.Count == 0, "한 사람만 앉으면 아직 주문하지 않는다");
        queue.Arrive(second);
        expect(queue.Waiting.Count == 2, "둘 다 앉으면 주문 둘이 한꺼번에 들어온다");
        queue.Leave(first);
        queue.Tick(rules.ArriveSeconds + 1f, true);
        expect(queue.Here.Count == 1 && queue.Here[0] == second, "한 사람이 남아 있으면 다음 일행이 앉지 않는다");
        queue.Leave(second);
        queue.Tick(rules.ArriveSeconds + 1f, true);
        expect(queue.Here.Count > 0, "둘 다 떠나면 다음 일행이 온다");
    }

    // 포장 손님은 내가 조리대에 없어도 정한 간격으로 와서 줄을 서고, 줄이 꽉 차면 더 오지 않고, 앞사람이 떠나면 당겨 선다
    private static void CheckLine(LunchRules rules, LunchStock stock, OpenGoods open, System.Action<bool, string> expect)
    {
        const int Length = 3;
        const float Gap = 10f, Step = 0.1f;
        var queue = new GuestQueue(rules, 1, false, Length);
        queue.OpenDoor(stock, open.Orders, open, rules.TakeoutAfter);
        List<LunchGuest> Line() => queue.Here.Where(guest => guest.IsTakeout).ToList();
        for (int i = 1; i <= Length + 1; i++)
        {
            for (float t = 0f; t < Gap + Step; t += Step)
                queue.Tick(Step, false, Gap);
            expect(Line().Count == Mathf.Min(i, Length), $"포장 손님은 간격마다 와서 {Length}명까지 줄을 선다 ({i}번째)");
        }
        LunchGuest second = Line()[1];
        queue.Leave(Line()[0]);
        expect(second.LinePlace == 0 && Line().Select(guest => guest.LinePlace).SequenceEqual(new[] { 0, 1 }), "앞사람이 떠나면 당겨 선다");
        expect(rules.TakeoutSeconds(true, true) < rules.TakeoutSeconds(false, true) && rules.TakeoutSeconds(false, true) <= rules.TakeoutSeconds(false, false), "붐비는 시간에는 더 자주, 조리 직원이 없는 날에는 더 드물게 온다");
        expect(rules.IsBusyAt(12 * 60) && rules.IsBusyAt(18 * 60) && !rules.IsBusyAt(15 * 60), "점심과 저녁이 붐빈다");
    }

    // 줄에 한 명만 서고 정한 간격이 없을 때: 포장 손님은 조리대에 서서 할 일이 없을 때만 오고, 자리를 차지하지 않고, 값이 싸다
    private static void CheckTakeout(LunchRules rules, LunchStock stock, OpenGoods open, System.Action<bool, string> expect)
    {
        const float Step = 0.1f;
        var queue = new GuestQueue(rules, 1);
        queue.OpenDoor(stock, open.Orders, open, rules.TakeoutAfter);
        SeatAll(queue);
        void Pass(float seconds, bool atCounter)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                queue.Tick(Step, atCounter);
                SeatAll(queue);
            }
        }
        int Takeouts() => queue.Here.Count(guest => guest.IsTakeout);

        Pass(rules.TakeoutAfter + 1f, true);
        expect(queue.Here.Count == 1 && Takeouts() == 0, "만들 주문이 있으면 포장 손님은 오지 않는다");
        LunchGuest seated = queue.Unclaimed;
        queue.Finish(seated, 1f);
        queue.Serve(seated);
        Pass(rules.TakeoutAfter + 1f, false);
        expect(Takeouts() == 0, "조리대에 없으면 포장 손님은 오지 않는다");
        Pass(Step, true);
        expect(Takeouts() == 1, "만들 주문이 없었으면 조리대에 섰을 때 포장 손님이 온다");
        Pass(rules.TakeoutAfter + 1f, true);
        expect(Takeouts() == 1, "줄이 한 자리면 포장 손님은 한 명이다");
        LunchGuest takeout = queue.Unclaimed;
        int full = LunchLedger.Tidy((float)SandwichOrder.PriceOf(takeout.Recipe, takeout.Order) / rules.PriceUnit);
        expect(Mathf.Abs(takeout.Price - full * rules.TakeoutRate) <= 1f, "포장은 값이 싸다");
        Pass(rules.EatSeconds, true);
        expect(queue.Here.Count(guest => !guest.IsTakeout) == 1 && !queue.Here.Contains(seated), "포장 손님이 있어도 빈자리에 손님이 앉는다");
        queue.CloseDoor();
        foreach (LunchGuest guest in queue.Waiting.ToList())
            queue.Leave(guest);
        Pass(rules.TakeoutAfter + 1f, true);
        expect(queue.Here.Count == 0, "문을 닫으면 포장 손님도 오지 않는다");
    }

    // 주문은 맨 앞 손님의 것이 아니라 맡은 손님의 것이다. 직원이 맨 앞 손님을 맡아도 나는 둘째 손님의 것을 만든다
    private static void CheckClaims(LunchRules rules, LunchStock stock, OpenGoods open, System.Action<bool, string> expect)
    {
        const float Step = 0.1f;
        void Pass(GuestQueue queue, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                queue.Tick(Step, true);
                SeatAll(queue);
            }
        }

        var two = new GuestQueue(rules, 2);
        two.OpenDoor(stock, open.Orders, open, 0f);
        SeatAll(two);
        LunchGuest first = two.Unclaimed;
        expect(first != null && two.Mine == null, "들어온 주문은 아무도 맡지 않았다");
        two.Claim(first, OrderMaker.Staff);
        expect(two.Unclaimed == null && two.Mine == null, "직원이 맡은 주문은 내 것도, 남은 것도 아니다");
        Pass(two, rules.ArriveSeconds + 1f);
        LunchGuest second = two.Unclaimed;
        expect(second != null && second != first, "직원이 맨 앞 손님을 맡으면 둘째 손님의 주문이 남는다");
        two.Claim(second, OrderMaker.Me);
        expect(two.Mine == second && two.Unclaimed == null, "내가 맡은 손님은 둘째 손님이다");
        two.PutDown(second);
        expect(two.Mine == null && two.Unclaimed == second, "놓은 주문은 다시 아무도 맡지 않은 것이 된다");
        two.Claim(second, OrderMaker.Me);
        two.Finish(second, 1f);
        expect(two.Mine == null && two.Ready.Contains(second) && !first.IsMade && two.Waiting.Contains(first), "내가 다 만들면 내 손님만 끝난다");
        Pass(two, rules.PatienceSeconds);
        expect(!first.IsFedUp, "직원이 만들고 있는 손님은 지쳐 떠나지 않는다");
        two.PutDown(first);
        expect(first.IsFedUp && two.Unclaimed == first, "직원이 놓으면 기다린 만큼 지쳐 있다");
        two.Finish(first, 1f);
        expect(!first.IsFedUp, "다 만든 뒤에는 지쳐 떠나지 않는다");

        // 둘째 손님만 지쳐도 떠난다. 맨 앞 손님은 직원이 만들고 있다
        two = new GuestQueue(rules, 2);
        two.OpenDoor(stock, open.Orders, open, 0f);
        SeatAll(two);
        first = two.Unclaimed;
        two.Claim(first, OrderMaker.Staff);
        Pass(two, rules.ArriveSeconds + 1f);
        second = two.Unclaimed;
        Pass(two, rules.PatienceSeconds);
        expect(two.Waiting.Where(guest => guest.IsFedUp).SequenceEqual(new[] { second }), "직원이 맨 앞 손님을 맡아도 둘째 손님은 지친다");
        two.Leave(second);
        expect(two.Here.Contains(first) && !two.Here.Contains(second), "지친 손님만 떠난다");

        // 자리가 하나라 직원이 맡은 주문뿐이다
        var one = new GuestQueue(rules, 1);
        one.OpenDoor(stock, open.Orders, open, rules.TakeoutAfter);
        SeatAll(one);
        one.Claim(one.Unclaimed, OrderMaker.Staff);
        Pass(one, rules.TakeoutAfter + 1f);
        LunchGuest takeout = one.Unclaimed;
        expect(takeout != null && takeout.IsTakeout, "직원이 만드는 주문만 있으면 나는 한가해서 포장 손님이 온다");
        expect(one.NextForCook(true) == null && one.NextForCook(false) == takeout, "포장 주문은 내가 조리대에 없을 때만 조리 직원이 맡는다");
        one.Finish(one.Waiting.First(guest => !guest.IsTakeout), 1f);
        one.Serve(one.Ready[0]);
        Pass(one, rules.EatSeconds + rules.ArriveSeconds + 1f);
        LunchGuest seated = one.Waiting.FirstOrDefault(guest => !guest.IsTakeout);
        expect(seated != null && one.Unclaimed == takeout && one.NextForCook(true) == seated, "포장이 먼저 와 있어도 조리 직원은 앉은 손님의 주문을 맡는다");
        CheckAccuracy(takeout.Order, expect);
    }

    // 조리 직원은 재료의 종류마다 정확함만큼 맞히고, 틀리면 재료 하나가 다르다
    private static void CheckAccuracy(OrderShape order, System.Action<bool, string> expect)
    {
        const int Times = 5000;
        const float HitRate = 0.8f;
        int total = order.Amounts.Values.Sum(), kinds = order.Amounts.Keys.Select(item => item.Category).Distinct().Count();
        expect(StaffCook.RightOf(order.Amounts, 1f) == 1f, "늘 맞히면 주문대로다");
        expect(Mathf.Approximately(StaffCook.RightOf(order.Amounts, 0f), (float)Mathf.Max(0, total - kinds) / total), "늘 틀리면 종류마다 재료 하나가 다르다");
        float wrong = Enumerable.Range(0, Times).Average(_ => (1f - StaffCook.RightOf(order.Amounts, HitRate)) * total);
        expect(Mathf.Abs(wrong - kinds * (1f - HitRate)) < 0.1f, "정확함만큼 맞힌다");
    }
}

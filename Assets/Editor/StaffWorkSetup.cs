using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 직원의 새 일을 씬 Lunch에 넣고 잇는다(메뉴 Sandwich > 직원의 새 일을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/제출전_작업.md 1장)
// 조리 직원의 자리가 먼저 있어야 한다("조리 직원을 씬에 넣기"). 있는 것은 다시 만들지 않고 아래의 숫자로 맞추므로 여러 번 눌러도 결과가 같다.
public static class StaffWorkSetup
{
    private const string UndoName = "직원의 새 일";
    private const float Middle = -14f;   // 이보다 오른쪽 자리의 직원은 오른쪽 문으로, 왼쪽 자리는 왼쪽 문으로 드나든다(x)

    // 바의 양 끝을 돌아가는 곳. 바는 x -18.2에서 -9.2까지고, 벽의 안쪽은 넓히기 전의 가게에서 x -20.3과 -7.7이다(가장 넓은 가게는 더 멀다)
    private static readonly Vector3 RightHall = new Vector3(-8.5f, 0.05f, -18.2f), RightBar = new Vector3(-8.5f, 0.05f, -15.7f);      // TODO(임시)
    private static readonly Vector3 LeftHall = new Vector3(-19.25f, 0.05f, -18.2f), LeftBar = new Vector3(-19.25f, 0.05f, -15.43f);   // TODO(임시)
    private const float NextStaff = 0.5f;   // 같은 문으로 들어오는 다음 직원까지(초). TODO(임시)

    private const string Paints = "Assets/_Project/Art/Env/Shop/Materials/";
    // 쓰레기의 임시 모양: 구긴 종이, 빈 컵, 빵 부스러기. at은 바닥에서 잰 가운데
    private static readonly (string name, PrimitiveType shape, Vector3 at, Vector3 turn, Vector3 size, Color32 color)[] Litters =   // TODO(임시): 기본 도형
    {
        ("Litter_Paper", PrimitiveType.Sphere, new Vector3(0f, 0.1f, 0f), new Vector3(20f, 0f, 35f), new Vector3(0.32f, 0.2f, 0.26f), new Color32(0xF4, 0xEC, 0xD8, 255)),
        ("Litter_Cup", PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.18f, 0.15f, 0.18f), new Color32(0xC9, 0x5B, 0x3C, 255)),
        ("Litter_Crumb", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(0f, 25f, 0f), new Vector3(0.24f, 0.1f, 0.18f), new Color32(0xC8, 0x92, 0x4E, 255)),
    };

    [MenuItem("Sandwich/직원의 새 일을 씬에 넣기")]
    private static void AddToScene()
    {
        var day = Object.FindFirstObjectByType<ShopDay>();
        var counter = Object.FindFirstObjectByType<CounterSpot>();
        var run = Object.FindFirstObjectByType<LunchRun>();
        var player = Object.FindFirstObjectByType<PlayerMover>();
        var waiter = Object.FindFirstObjectByType<Waiter>();
        var trip = Object.FindFirstObjectByType<VillageTrip>();
        var tripView = Object.FindFirstObjectByType<VillageTripView>(FindObjectsInactive.Include);
        var board = Object.FindFirstObjectByType<CuttingBoard>();
        var guests = Object.FindFirstObjectByType<LunchGuestsView>(FindObjectsInactive.Include);
        Object[] servers = day != null ? AllOf(day, "servers") : new Object[0], cooks = day != null ? AllOf(day, "cooks") : new Object[0];
        var seats = Object.FindFirstObjectByType<GuestSeats>();
        var source = AssetDatabase.LoadAssetAtPath<Material>(Paints + "M_Shop_MeatPrep.mat");   // 빛과 외곽선은 손질대와 같다
        if (source == null)
        {
            Debug.LogError($"[직원의 새 일] 재질을 찾지 못했습니다: {Paints}M_Shop_MeatPrep.mat");
            return;
        }
        if (seats == null || run == null || player == null || waiter == null || trip == null || tripView == null || board == null || day == null || counter == null || guests == null || servers.Length == 0 || cooks.Length == 0 || servers.Concat(cooks).Any(each => each == null))
        {
            Debug.LogError("[직원의 새 일] Lunch 씬을 먼저 열어 주세요. 열려 있다면 \"조리 직원을 씬에 넣기\"를 먼저 눌러 주세요.");
            return;
        }
        Object[] wayIn = AllOf(guests, "wayIn"), wayOut = AllOf(guests, "wayOut");
        if (wayIn.Length < 2 || wayOut.Length < 2)
        {
            Debug.LogError("[직원의 새 일] 손님이 드나드는 길(LunchGuests)이 비어 있습니다.");
            return;
        }
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();
        Transform shop = counter.transform.parent;

        LinkWays(shop, wayIn, wayOut, servers, cooks);

        foreach (Object cook in cooks)
            Link(cook, ("playerBoard", board));
        var chores = Object.FindFirstObjectByType<ShopChores>();
        if (chores == null)
            chores = Undo.AddComponent<ShopChores>(Child(shop, "ShopChores", shop.position).gameObject);
        Link(chores, ("run", run), ("player", player), ("waiter", waiter), ("trip", trip), ("board", board));
        LinkAll(chores, "cooks", cooks);
        Link(chores, ("litter", PlaceLitter(shop, source, run, seats, servers)));
        ShopChoresView view = ViewBefore(tripView);
        using (var look = new SerializedObject(tripView))
            Link(view, ("chores", chores), ("trip", trip), ("font", look.FindProperty("font").objectReferenceValue));
        LinkAll(view, "cooks", cooks);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(day.gameObject.scene);
        Debug.Log("[직원의 새 일] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // 문과 통로는 손님의 길을 그대로 쓴다. 가게가 넓어지면 ShopLayout이 함께 옮긴다
    private static void LinkWays(Transform shop, Object[] wayIn, Object[] wayOut, Object[] servers, Object[] cooks)
    {
        Transform ways = Child(shop, "StaffWay", Vector3.zero);
        Transform rightHall = Child(ways, "Right_Hall", RightHall), rightBar = Child(ways, "Right_Bar", RightBar);
        Transform leftHall = Child(ways, "Left_Hall", LeftHall), leftBar = Child(ways, "Left_Bar", LeftBar);
        int right = 0, left = 0;
        foreach (Component staff in servers.Concat(cooks).Cast<Component>())
        {
            bool onRight = staff.transform.position.x > Middle;
            var way = new List<Object>();
            way.AddRange(onRight ? wayOut.Reverse() : wayIn);   // 나가는 길은 문이 맨 뒤에 있다
            way.Add(onRight ? rightHall : leftHall);
            if (staff is StaffCook)
                way.Add(onRight ? rightBar : leftBar);
            LinkAll(staff, "commute.way", way.ToArray());
            using var edit = new SerializedObject(staff);
            edit.FindProperty("commute.startAfter").floatValue = NextStaff * (onRight ? right++ : left++);
            edit.ApplyModifiedProperties();
        }
    }

    // 쓰레기의 모양을 꺼 둔 채로 놓는다. 게임이 이것을 베껴 바닥에 놓는다. 나중에 모형으로 바꾸면 shapes 칸만 다시 잇는다
    private static ShopLitter PlaceLitter(Transform shop, Material source, LunchRun run, GuestSeats seats, Object[] servers)
    {
        var litter = Object.FindFirstObjectByType<ShopLitter>();
        if (litter == null)
            litter = Undo.AddComponent<ShopLitter>(Child(shop, "ShopLitter", shop.position).gameObject);
        Link(litter, ("run", run), ("seats", seats), ("guide", servers[0]));
        if (AllOf(litter, "shapes").All(shape => shape == null))   // 이미 이은 모양은 건드리지 않는다
            LinkAll(litter, "shapes", Litters.Select(each => (Object)ShapeOf(litter.transform, each, source)).ToArray());
        foreach (Object server in servers)
            Link(server, ("litter", litter));
        return litter;
    }

    private static GameObject ShapeOf(Transform parent, (string name, PrimitiveType shape, Vector3 at, Vector3 turn, Vector3 size, Color32 color) look, Material source)
    {
        GameObject whole = Child(parent, look.name, parent.position).gameObject;
        if (whole.transform.childCount == 0)
        {
            GameObject part = GameObject.CreatePrimitive(look.shape);
            Undo.RegisterCreatedObjectUndo(part, UndoName);
            Object.DestroyImmediate(part.GetComponent<Collider>());   // 아무도 막지 않는다
            part.transform.SetParent(whole.transform, false);
            part.transform.localPosition = look.at;
            part.transform.localRotation = Quaternion.Euler(look.turn);
            part.transform.localScale = look.size;
            part.GetComponent<MeshRenderer>().sharedMaterial = StaffCookSetup.PaintOf($"{Paints}M_Shop_{look.name}.mat", source, null, look.color);
        }
        whole.SetActive(false);
        return whole;
    }

    // 화면 전체를 덮는 빈 자리. 오갈 때 검어지는 화면(VillageTripView)보다 뒤에 그린다
    private static ShopChoresView ViewBefore(VillageTripView front)
    {
        var found = Object.FindFirstObjectByType<ShopChoresView>(FindObjectsInactive.Include);
        if (found != null)
            return found;
        var go = new GameObject(nameof(ShopChoresView), typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        var rect = (RectTransform)go.transform;
        rect.SetParent(front.transform.parent, false);
        rect.SetSiblingIndex(front.transform.GetSiblingIndex());
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return go.AddComponent<ShopChoresView>();
    }

    // 이름이 같은 것이 있으면 그것을 옮긴다
    private static Transform Child(Transform parent, string name, Vector3 at)
    {
        Transform child = parent.Find(name);
        if (child == null)
        {
            child = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(child.gameObject, UndoName);
            child.SetParent(parent, false);
        }
        Undo.RecordObject(child, UndoName);
        child.position = at;
        return child;
    }

    private static Object[] AllOf(Object target, string field)
    {
        using var read = new SerializedObject(target);
        SerializedProperty list = read.FindProperty(field);
        return Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
    }

    private static void LinkAll(Object target, string field, params Object[] values)
    {
        using var edit = new SerializedObject(target);
        SerializedProperty list = edit.FindProperty(field);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        edit.ApplyModifiedProperties();
    }
}

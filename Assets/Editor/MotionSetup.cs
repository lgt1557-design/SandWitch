using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 샌드위치를 나르는 자세, 침대에서 자고 일어나기, 메뉴 보너스 쪽지를 씬 Lunch에 넣는다(메뉴 Sandwich > 나르기와 침대를 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 이미 있으면 연결만 고치고 Inspector에서 바꾼 값은 그대로 둔다. 여러 번 눌러도 결과가 같다.
public static class MotionSetup
{
    public static readonly Vector3 MorningSpot = new Vector3(-9.3f, 0.05f, -6f);   // 침대의 왼쪽

    [MenuItem("Sandwich/나르기와 침대를 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Object.FindFirstObjectByType<LunchRun>();
        var player = Object.FindFirstObjectByType<PlayerMover>();
        var waiter = Object.FindFirstObjectByType<Waiter>();
        var sandwiches = Object.FindFirstObjectByType<SandwichesView>();
        var bed = Object.FindFirstObjectByType<ShopBed>();
        var trip = Object.FindFirstObjectByType<VillageTrip>();
        var shadows = Object.FindFirstObjectByType<FootShadowsView>();
        var door = Object.FindFirstObjectByType<ShopDoorButton>(FindObjectsInactive.Include);
        var stock = Object.FindFirstObjectByType<StockDeskView>(FindObjectsInactive.Include);
        StaffServer[] servers = Object.FindObjectsByType<StaffServer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (run == null || player == null || waiter == null || sandwiches == null || bed == null || trip == null || shadows == null || door == null || stock == null || servers.Length == 0)
        {
            Debug.LogError("[나르기와 침대] Lunch 씬을 먼저 열어 주세요.");
            return;
        }

        Transform hero = player.GetComponentInChildren<Animator>(true).transform;
        CarryPose mine = Pose(player.gameObject, hero, new Vector3(0f, 0.74f, 0.62f), 0.2f, true);
        Link(waiter, ("pose", mine));
        Link(sandwiches, ("playerPose", mine));
        foreach (StaffServer server in servers)
            Link(server, ("pose", Pose(server.gameObject, ((Component)Read(server, "body")).transform, new Vector3(0f, 0.56f, 0.72f), 0.18f, false)));

        Transform spot = bed.transform.parent.Find("MorningSpot");
        if (spot == null)
        {
            spot = new GameObject("MorningSpot").transform;
            Undo.RegisterCreatedObjectUndo(spot.gameObject, "MorningSpot");
            spot.SetParent(bed.transform.parent, false);
            spot.SetPositionAndRotation(MorningSpot, Quaternion.Euler(0f, 180f, 0f));
        }
        Link(bed, ("hero", hero));
        Link(trip, ("morningSpot", spot), ("bed", bed));
        Link(shadows, ("bed", bed));

        if (!door.TryGetComponent(out MenuTipView tip))
            tip = Undo.AddComponent<MenuTipView>(door.gameObject);
        Link(tip, ("run", run), ("stockPanel", stock), ("font", Read(door, "font")), ("art", Read(door, "art")));
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[나르기와 침대] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static CarryPose Pose(GameObject owner, Transform model, Vector3 front, float grip, bool spread)
    {
        if (!owner.TryGetComponent(out CarryPose pose))
        {
            pose = Undo.AddComponent<CarryPose>(owner);
            using var edit = new SerializedObject(pose);
            edit.FindProperty("front").vector3Value = front;
            edit.FindProperty("grip").floatValue = grip;
            edit.FindProperty("spread").boolValue = spread;
            edit.ApplyModifiedProperties();
        }
        Link(pose, ("model", model));
        return pose;
    }

    private static Object Read(Object from, string field)
    {
        using var look = new SerializedObject(from);
        return look.FindProperty(field).objectReferenceValue;
    }
}

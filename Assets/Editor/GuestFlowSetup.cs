using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 손님 일행이 마주 앉는 자리와 포장 손님이 줄을 서는 자리를 씬 Lunch에 넣고 잇는다(메뉴 Sandwich > 손님 일행과 줄을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/가게_다음작업.md 8장, 10장)
// 의자는 탁자 모형에 이미 양쪽으로 있어서 앉는 곳, 접시의 자리, 길만 만든다. 자리는 아래의 숫자와 탁자의 자리로 정하므로 여러 번 눌러도 결과가 같다.
public static class GuestFlowSetup
{
    private const string UndoName = "손님 일행과 줄";
    private const float DishFromCenter = 0.19f;   // 탁자 가운데에서 접시까지. 쟁반 둘(너비 0.37)이 닿지 않는다
    private const float NearestFront = -23.7f;    // 앞줄의 맞은편으로 돌아 들어가는 길. 이보다 앞은 가운데 가게의 앞 테두리(z -24.15)에 닿는다

    // 줄의 둘째와 셋째: 서는 x, 받아 가는 바 위의 x. 맨 앞(x -16.6)과 z와 높이가 같다. 줄은 왼쪽으로 늘어난다:
    // 오른쪽(x -15.7)은 서빙 직원이 나르는 길이고, 바는 x -18.2에서 끝난다
    private static readonly (float stand, float dish)[] Behind = { (-17.65f, -17.35f), (-18.7f, -17.85f) };   // TODO(임시)

    [MenuItem("Sandwich/손님 일행과 줄을 씬에 넣기")]
    private static void AddToScene()
    {
        var seats = Object.FindFirstObjectByType<GuestSeats>();
        var run = Object.FindFirstObjectByType<LunchRun>();
        var day = Object.FindFirstObjectByType<ShopDay>();
        if (seats == null || run == null || day == null)
        {
            Debug.LogError("[손님 일행과 줄] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();

        using (var edit = new SerializedObject(seats))
        {
            SerializedProperty tables = edit.FindProperty("seats"), across = edit.FindProperty("across");
            across.arraySize = tables.arraySize;
            for (int i = 0; i < tables.arraySize; i++)
                PutAcross(tables.GetArrayElementAtIndex(i), across.GetArrayElementAtIndex(i));
            PutLine(edit.FindProperty("takeout"), edit.FindProperty("takeoutBehind"));
            edit.ApplyModifiedProperties();
        }
        using (var edit = new SerializedObject(run))   // 붐비는 시간을 알 시계
        {
            edit.FindProperty("day").objectReferenceValue = day;
            edit.ApplyModifiedProperties();
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(seats.gameObject.scene);
        Debug.Log("[손님 일행과 줄] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // 바 쪽 자리(seat)의 맞은편. 탁자 가운데는 자리들을 담은 물체(Seat_1 ...)의 자리다
    private static void PutAcross(SerializedProperty seat, SerializedProperty across)
    {
        Transform sit = RefOf(seat, "sit"), dish = RefOf(seat, "dish"), table = sit.parent;
        Transform[] way = WayOf(seat);
        Vector3 center = table.position, toSit = Vector3.ProjectOnPlane(sit.position - center, Vector3.up);
        Vector3 toDish = toSit.normalized * DishFromCenter, corner = way[way.Length - 1].position;
        Quaternion facing = Quaternion.LookRotation(toSit);

        Undo.RecordObject(dish, UndoName);
        dish.position = At(center + toDish, dish.position.y);
        Vector3 otherSit = At(center - toSit, sit.position.y);
        Set(across, Put(table, "Sit_Across", otherSit, facing),
                    Put(table, "Dish_Across", At(center - toDish, dish.position.y), facing),
                    way.Take(way.Length - 1).Append(Put(table, "Way_Across", new Vector3(corner.x, corner.y, Mathf.Max(otherSit.z, NearestFront)), Quaternion.identity)).ToArray());
    }

    // 맨 앞 자리(front)의 뒤에 서는 곳들. 앞사람을 본다
    private static void PutLine(SerializedProperty front, SerializedProperty behind)
    {
        Transform stand = RefOf(front, "sit"), dish = RefOf(front, "dish"), line = stand.parent;
        behind.arraySize = Behind.Length;
        for (int i = 0; i < Behind.Length; i++)
            Set(behind.GetArrayElementAtIndex(i),
                Put(line, $"Stand_{i + 2}", new Vector3(Behind[i].stand, stand.position.y, stand.position.z), Quaternion.LookRotation(Vector3.right)),
                Put(line, $"Dish_{i + 2}", new Vector3(Behind[i].dish, dish.position.y, dish.position.z), dish.rotation),
                WayOf(front));
    }

    private static Vector3 At(Vector3 flat, float y) => new Vector3(flat.x, y, flat.z);

    // 이름이 같은 것이 있으면 그것을 옮긴다
    private static Transform Put(Transform parent, string name, Vector3 at, Quaternion facing)
    {
        Transform spot = parent.Find(name);
        if (spot == null)
        {
            spot = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(spot.gameObject, UndoName);
            spot.SetParent(parent, false);
        }
        Undo.RecordObject(spot, UndoName);
        spot.SetPositionAndRotation(at, facing);
        return spot;
    }

    private static void Set(SerializedProperty seat, Transform sit, Transform dish, Transform[] way)
    {
        seat.FindPropertyRelative("sit").objectReferenceValue = sit;
        seat.FindPropertyRelative("dish").objectReferenceValue = dish;
        seat.FindPropertyRelative("furniture").arraySize = 0;   // 탁자와 촛불은 바 쪽 자리가 켜고 끈다
        SerializedProperty list = seat.FindPropertyRelative("way");
        list.arraySize = way.Length;
        for (int i = 0; i < way.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = way[i];
    }

    private static Transform RefOf(SerializedProperty seat, string field) => (Transform)seat.FindPropertyRelative(field).objectReferenceValue;

    private static Transform[] WayOf(SerializedProperty seat)
    {
        SerializedProperty list = seat.FindPropertyRelative("way");
        return Enumerable.Range(0, list.arraySize).Select(i => (Transform)list.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
    }
}

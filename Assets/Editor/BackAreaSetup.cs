using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 가게의 뒤쪽 구역(왼쪽 부엌, 오른쪽 마녀의 방)을 씬 Lunch에 넣는다(메뉴 Sandwich > 뒤쪽 구역을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/가게_초안.md 8장 "가게를 뒤로 넓혀")
// 이미 있는 손질대, 도마, 침대, 뒷벽을 새 자리로 옮기고, 칸막이의 막는 벽과 구역 카메라를 넣는다. 여러 번 눌러도 결과가 같다.
// 이 물건들의 자리는 여기가 정한다. "재료 준비를 씬에 넣기"도 여기의 값을 쓴다. 씬에서 손으로 옮긴 것은 다시 누르면 이 값으로 돌아온다.
public static class BackAreaSetup
{
    // 손질대는 두 구역을 나누는 칸막이에 등을 대고, 앞면(모형의 -z)이 부엌 쪽(-x)을 본다. 서는 자리의 앞(+z)은 손질대 쪽(+x)이다
    public const float DeskTurn = 90f;
    public static readonly Vector3 MeatDesk = new Vector3(-12.6f, 0f, -9.9f), VegetableDesk = new Vector3(-12.6f, 0f, -7.7f);
    public static readonly Vector3 MeatSpot = new Vector3(-13.85f, 0.05f, -9.9f), VegetableSpot = new Vector3(-13.85f, 0.05f, -7.7f);
    public static readonly Vector3 Bed = new Vector3(-7.8f, 0f, -5.35f), BedSpot = new Vector3(-8.5f, 0.05f, -5.6f);   // 자는 자리는 침대의 왼쪽

    private const string UndoName = "뒤쪽 구역";
    private const string SplitArt = "Assets/_Project/Art/Env/Shop/Prop_BackSplit.fbx";
    private const float BackWall = -4.15f;                                    // 뒷벽의 안쪽 면(z)
    private const float LeftWall = -21.85f, RightWall = -6.15f;               // 옆벽의 안쪽 면(x)
    private const float FrontLine = -14f, GapLeft = -16.95f, GapRight = -14.35f;   // 조리대와 뒤쪽을 나누는 선(z)과, 부엌으로 드나드는 곳(x)
    private const float RoomLine = -12f, RoomDoor = -11.4f;                   // 부엌과 방을 나누는 선(x)과, 방으로 드나드는 곳이 끝나는 z
    private const float WallHeight = 3f, WallThick = 0.3f;                    // 막는 벽의 크기. 보이는 칸막이보다 높아도 된다
    private static readonly string[] Unused = { "Pantry", "FirewoodRack", "ChopBlock", "OvenTools", "PrepTable" };

    [MenuItem("Sandwich/뒤쪽 구역을 씬에 넣기")]
    private static void AddToScene()
    {
        var counter = Object.FindFirstObjectByType<CounterSpot>();
        Transform shop = counter != null ? counter.transform.parent : null;
        string[] needed = { "Board_Meat", "Board_Vegetable", "Prop_MeatPrep", "Prop_VegPrep", "Prop_Bed", "ShopBed", "Wall_BehindTables", "ShopBuilding" };
        string[] missing = shop == null ? needed : needed.Where(name => shop.Find(name) == null).ToArray();
        if (missing.Length > 0)   // 반만 옮긴 씬을 남기지 않는다
        {
            Debug.LogError($"[뒤쪽 구역] Lunch 씬을 열고 \"재료 준비를 씬에 넣기\"를 먼저 눌러 주세요. 없는 것: {string.Join(", ", missing)}");
            return;
        }
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();

        Put(shop.Find("Prop_MeatPrep"), MeatDesk, DeskTurn);
        Put(shop.Find("Prop_VegPrep"), VegetableDesk, DeskTurn);
        BlockDesk(shop.Find("Prop_MeatPrep").gameObject);
        BlockDesk(shop.Find("Prop_VegPrep").gameObject);
        Put(shop.Find("Board_Meat"), MeatSpot, DeskTurn);
        Put(shop.Find("Board_Vegetable"), VegetableSpot, DeskTurn);

        // 자는 자리는 침대와의 간격을 지켜 함께 옮긴다
        Transform bed = shop.Find("Prop_Bed"), bedSpot = shop.Find("ShopBed");
        Vector3 fromBed = bedSpot.position - bed.position;
        Put(bed, Bed, 0f);
        Put(bedSpot, Bed + fromBed, 0f);

        PutBackWall(shop.Find("Wall_BehindTables").GetComponent<BoxCollider>());
        BlockSplit(shop);
        PlaceSplit(shop);
        ClearKitchen(shop.Find("ShopBuilding"));
        AreaCameraSetup.AddToScene();

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
        Debug.Log("[뒤쪽 구역] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // 손질대를 막는 상자. 크기는 모형을 잰 값이고, 앞에 걸린 수건은 뺐다
    public static void BlockDesk(GameObject desk)
    {
        if (!desk.TryGetComponent(out BoxCollider box))
            box = Undo.AddComponent<BoxCollider>(desk);
        Change(box, () =>
        {
            box.center = new Vector3(0f, 0.97f, 0f);
            box.size = new Vector3(1.74f, 1.94f, 0.74f);
        });
    }

    // 뒷벽을 넘지 못하게 막는 상자의 앞면을 뒷벽의 안쪽 면에 맞춘다
    public static void PutBackWall(BoxCollider wall)
    {
        Change(wall, () => wall.size = new Vector3(16f, WallHeight, 3f));
        Put(wall.transform, new Vector3((LeftWall + RightWall) / 2f, WallHeight / 2f, BackWall + 1.5f), 0f);
    }

    // 칸막이를 막는 벽 셋. 앞뒤 선은 부엌으로 드나드는 곳 하나만 남기고, 방은 부엌에서만 들어간다
    private static void BlockSplit(Transform shop)
    {
        const string wallName = "Wall_BackSplit";
        Transform walls = shop.Find(wallName);
        if (walls == null)
        {
            walls = new GameObject(wallName).transform;
            Undo.RegisterCreatedObjectUndo(walls.gameObject, UndoName);
            walls.SetParent(shop, false);
        }
        Put(walls, Vector3.zero, 0f);
        Rect[] lines =   // x와 z
        {
            Rect.MinMaxRect(LeftWall, FrontLine - WallThick / 2f, GapLeft, FrontLine + WallThick / 2f),
            Rect.MinMaxRect(GapRight, FrontLine - WallThick / 2f, RightWall, FrontLine + WallThick / 2f),
            Rect.MinMaxRect(RoomLine - WallThick / 2f, RoomDoor, RoomLine + WallThick / 2f, BackWall)
        };
        BoxCollider[] boxes = walls.GetComponents<BoxCollider>();
        for (int i = 0; i < lines.Length; i++)
        {
            Rect line = lines[i];
            BoxCollider box = i < boxes.Length ? boxes[i] : Undo.AddComponent<BoxCollider>(walls.gameObject);
            Change(box, () =>
            {
                box.center = new Vector3(line.center.x, WallHeight / 2f, line.center.y);
                box.size = new Vector3(line.width, WallHeight, line.height);
            });
        }
    }

    // 보이는 칸막이. 모형이 가게의 좌표로 만들어져 있어 원점에 놓는다
    private static void PlaceSplit(Transform shop)
    {
        Transform split = shop.Find("Prop_BackSplit");
        if (split == null)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(SplitArt);
            if (model == null)
            {
                Debug.LogWarning($"[뒤쪽 구역] 칸막이 모형이 아직 없어 막는 벽만 넣었습니다. {SplitArt}가 생기면 이 메뉴를 다시 누르세요.");
                return;
            }
            split = ((GameObject)PrefabUtility.InstantiatePrefab(model, shop)).transform;
            Undo.RegisterCreatedObjectUndo(split.gameObject, UndoName);
        }
        Put(split, Vector3.zero, 0f);
    }

    // 부엌에서 쓰지 않는 물건을 충돌까지 끈다. 건물 안에서만 찾는다: 씬에는 이름이 같은 다른 것(재료 칸 PrepTable)이 있다
    private static void ClearKitchen(Transform building)
    {
        Transform[] parts = building.GetComponentsInChildren<Transform>(true);
        foreach (string name in Unused)
        {
            Transform thing = parts.FirstOrDefault(part => part.name == name);
            if (thing == null)
                Debug.LogWarning($"[뒤쪽 구역] 건물에서 {name}을(를) 찾지 못해 끄지 못했습니다.");
            else
                Change(thing.gameObject, () => thing.gameObject.SetActive(false));
        }
    }

    private static void Put(Transform thing, Vector3 position, float turn) =>
        Change(thing, () => thing.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f)));

    // 되돌리기와, 프리팹에서 바뀐 값을 함께 적는다
    private static void Change(Object target, System.Action change)
    {
        Undo.RecordObject(target, UndoName);
        change();
        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
}

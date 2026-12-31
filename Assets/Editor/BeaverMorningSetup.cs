using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 비버의 아침(BeaverMorning)을 씬 Lunch에 넣고 잇는다(메뉴 Sandwich > 비버의 아침을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/이어하기/비버아침코드_넘겨주기.md)
// 동작 넷을 이름으로 찾아 비버의 동작 파일(AC_Beaver_Morning)을 만든다. 동작이 하나라도 없으면 아무것도 바꾸지 않고 알려 준다. 소품은 없으면 비워 두고 알려 준다.
// 여러 번 눌러도 결과가 같다. Inspector에서 바꾼 자리와 시간은 그대로 둔다.
public static class BeaverMorningSetup
{
    private const string UndoName = "비버의 아침", SpotName = "BeaverMorning";
    private const string Art = "Assets/_Project/Art", People = Art + "/Characters";
    private const string BodyPath = People + "/Villagers/Villager_Beaver.prefab", MovesPath = People + "/Villagers/AC_Beaver_Morning.controller";
    private const string HammerName = "Prop_BeaverHammer", ToolboxName = "Prop_BeaverToolbox", FloorToolboxName = "Prop_BeaverToolboxFloor";   // 바닥용은 없으면 손에 드는 것을 함께 쓴다
    private const string HandName = "RightHand", RulerName = "Prop_Beaver";   // 자는 일하거나 연장통을 들 때 끈다
    private static readonly string[] Moves = { "WorkFloor", "WorkWall", "CarryWalk", "Wave" };

    // 더 넓히기: 마지막 탁자의 바 쪽에 앉는 자리에서 비버의 발까지, 발에서 바닥의 연장통까지. 처음 넣을 때만 셈한다
    private static readonly Vector3 BeforeLastTable = new Vector3(0f, 0f, 0.78f), ToolboxAside = new Vector3(1.8f, -0.03f, -0.2f);   // TODO(임시)

    [MenuItem("Sandwich/비버의 아침을 씬에 넣기")]
    private static void AddToScene()
    {
        var day = Object.FindFirstObjectByType<ShopDay>();
        var run = Object.FindFirstObjectByType<LunchRun>();
        var layout = Object.FindFirstObjectByType<ShopLayout>();
        var seats = Object.FindFirstObjectByType<GuestSeats>();
        var guests = Object.FindFirstObjectByType<LunchGuestsView>();
        var trip = Object.FindFirstObjectByType<VillageTrip>();
        var shadows = Object.FindFirstObjectByType<FootShadowsView>(FindObjectsInactive.Include);
        Transform shop = GameObject.Find("Shop")?.transform;
        ItemShop carpenter = shop != null ? shop.Find("CarpenterShop")?.GetComponent<ItemShop>() : null;
        if (day == null || run == null || layout == null || seats == null || guests == null || trip == null || shadows == null || carpenter == null)
        {
            Debug.LogError("[비버의 아침] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(BodyPath);
        if (model == null || Bone(model.transform, HandName) == null)
        {
            Debug.LogError($"[비버의 아침] 비버의 모형이나 오른손 뼈({HandName})가 없습니다: {BodyPath}");
            return;
        }
        Dictionary<string, AnimationClip> clips = FindMoves();
        string[] missing = Moves.Where(name => !clips.ContainsKey(name)).ToArray();
        if (missing.Length > 0)   // 반만 넣은 씬을 남기지 않는다
        {
            Debug.LogError($"[비버의 아침] 아직 없는 동작이 있습니다: {string.Join(", ", missing)}. 아트 파일을 {People} 아래에 넣은 뒤 다시 눌러 주세요. 씬은 바꾸지 않았습니다.");
            return;
        }
        foreach (AnimationClip clip in clips.Values.Where(clip => !clip.isLooping))
            Debug.LogWarning($"[비버의 아침] {clip.name}이(가) 되풀이되지 않습니다. 가져오기 설정에서 Loop Time을 켜 주세요.", clip);

        AnimatorController moves = MovesOf(clips);
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();

        Transform spot = shop.Find(SpotName);
        if (spot == null)
        {
            spot = new GameObject(SpotName).transform;
            Undo.RegisterCreatedObjectUndo(spot.gameObject, UndoName);
            spot.SetParent(shop, false);
        }
        if (!spot.TryGetComponent(out BeaverMorning morning))
        {
            morning = Undo.AddComponent<BeaverMorning>(spot.gameObject);
            PutBeforeLastTable(morning, seats);
        }
        Transform body = BodyOf(spot, model, shadows);
        var animator = body.GetComponentInChildren<Animator>(true);
        Undo.RecordObject(animator, UndoName);
        animator.runtimeAnimatorController = moves;
        animator.applyRootMotion = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

        Transform hand = Bone(body, HandName);
        GameObject toolbox = FindProp(ToolboxName);
        using var way = new SerializedObject(guests);
        SerializedProperty wayIn = way.FindProperty("wayIn");
        Link(morning, ("day", day), ("run", run), ("carpenter", carpenter), ("layout", layout), ("seats", seats), ("trip", trip),
             ("door", wayIn.GetArrayElementAtIndex(0).objectReferenceValue), ("aisle", wayIn.GetArrayElementAtIndex(wayIn.arraySize - 1).objectReferenceValue),
             ("figure", body.GetComponentInChildren<GuestFigure>(true)), ("body", animator),
             ("hammer", PlaceProp(hand, HammerName, FindProp(HammerName), 1f)),
             ("toolboxInHand", PlaceProp(hand, ToolboxName, toolbox, 1f)),
             ("toolboxOnFloor", PlaceProp(spot, FloorToolboxName, FindProp(FloorToolboxName) ?? toolbox, body.localScale.x)));

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(spot.gameObject.scene);
        Debug.Log("[비버의 아침] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // FBX 안의 동작은 "뼈대|이름"으로 들어오기도 한다
    private static Dictionary<string, AnimationClip> FindMoves()
    {
        var found = new Dictionary<string, AnimationClip>();
        IEnumerable<string> paths = AssetDatabase.FindAssets("t:AnimationClip", new[] { People }).Concat(AssetDatabase.FindAssets("t:Model", new[] { People })).Select(AssetDatabase.GUIDToAssetPath).Distinct();
        foreach (AnimationClip clip in paths.SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<AnimationClip>())
        {
            string name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
            if (!Moves.Contains(name) || clip.name.StartsWith("__preview__"))
                continue;
            if (found.TryGetValue(name, out AnimationClip other))
                Debug.LogWarning($"[비버의 아침] {name}이(가) 둘 이상 있습니다. {AssetDatabase.GetAssetPath(other)}의 것을 씁니다.", clip);
            else
                found.Add(name, clip);
        }
        return found;
    }

    private static AnimatorController MovesOf(Dictionary<string, AnimationClip> clips)
    {
        var moves = AssetDatabase.LoadAssetAtPath<AnimatorController>(MovesPath);
        if (moves == null)
            moves = AnimatorController.CreateAnimatorControllerAtPath(MovesPath);
        AnimatorStateMachine states = moves.layers[0].stateMachine;
        foreach (string name in Moves)
        {
            AnimatorState state = states.states.Select(each => each.state).FirstOrDefault(each => each.name == name);
            if (state == null)
                state = states.AddState(name);
            state.motion = clips[name];
            EditorUtility.SetDirty(state);
        }
        EditorUtility.SetDirty(moves);
        AssetDatabase.SaveAssetIfDirty(moves);
        return moves;
    }

    private static void PutBeforeLastTable(BeaverMorning morning, GuestSeats seats)
    {
        using var tables = new SerializedObject(seats);
        Vector3 at = seats.At(tables.FindProperty("seats").arraySize - 1).sit.position + BeforeLastTable;
        using var edit = new SerializedObject(morning);
        SerializedProperty spot = edit.FindProperty("widenMore");
        spot.FindPropertyRelative("at").vector3Value = at;
        spot.FindPropertyRelative("toolbox").vector3Value = at + ToolboxAside;
        edit.ApplyModifiedProperties();
    }

    // 산 다음 날 아침에만 보인다. BeaverMorning이 켠다
    private static Transform BodyOf(Transform spot, GameObject model, FootShadowsView shadows)
    {
        Transform body = spot.Find(model.name);
        if (body == null)
        {
            body = ((GameObject)PrefabUtility.InstantiatePrefab(model, spot)).transform;
            Undo.RegisterCreatedObjectUndo(body.gameObject, UndoName);
            VillageSetup.AddShadow(body, shadows);
        }
        Transform ruler = Bone(body, RulerName);
        if (ruler != null)
            TurnOff(ruler.gameObject);
        TurnOff(body.gameObject);
        return body;
    }

    // 소품은 자리 0에 붙이면 맞게 뽑혀 있다. 이미 있으면 씬에서 맞춘 자리를 그대로 둔다. 없으면 null
    private static GameObject PlaceProp(Transform parent, string name, GameObject model, float scale)
    {
        Transform prop = parent.Find(name);
        if (prop == null && model == null)
        {
            Debug.LogWarning($"[비버의 아침] 소품 {name}이(가) 없어서 비워 두었습니다. {Art} 아래에 넣고 다시 누르면 들어갑니다.");
            return null;
        }
        if (prop == null)
        {
            prop = ((GameObject)PrefabUtility.InstantiatePrefab(model, parent)).transform;
            Undo.RegisterCreatedObjectUndo(prop.gameObject, UndoName);
            prop.name = name;
            prop.localPosition = Vector3.zero;
            prop.localScale *= scale;
        }
        TurnOff(prop.gameObject);
        return prop.gameObject;
    }

    private static GameObject FindProp(string name) =>
        AssetDatabase.FindAssets($"{name} t:GameObject", new[] { Art }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<GameObject>).FirstOrDefault(each => each != null && each.name == name);

    private static Transform Bone(Transform body, string name) => body.GetComponentsInChildren<Transform>(true).FirstOrDefault(each => each.name == name);

    private static void TurnOff(GameObject thing)
    {
        Undo.RecordObject(thing, UndoName);
        thing.SetActive(false);
        PrefabUtility.RecordPrefabInstancePropertyModifications(thing);
    }
}

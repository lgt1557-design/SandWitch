using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 영주 구스토의 몸과 경비대장을 씬 PlaytestMaking에 넣고 잇는다(메뉴 Sandwich > 구스토와 경비대장을 씬에 넣기). 영주의 별장일 때만 켜진다. 게임 중에는 쓰이지 않는다.
// 이미 있는 것은 다시 만들지 않고 연결만 고친다. 씬에서 옮긴 자리는 그대로 둔다. 여러 번 눌러도 결과가 같다.
// 빠진 것이 하나라도 있으면 이름을 모두 알리고 아무것도 바꾸지 않는다.
public static class LordSetup
{
    private const string UndoName = "구스토와 경비대장";
    private const string LordArt = "Assets/_Project/Art/Characters/Gusto/";
    private const string BubbleArt = "Assets/_Project/Art/Characters/Witch/Materials/M_Witch_";
    private const string LandSound = "Assets/_Project/Audio/Tale/Tale_Land.wav";
    private const float SameBone = 0.001f;   // 뼈의 자리가 이보다 다르면 몸이 뒤틀린다

    private const string GuardPath = "Assets/_Project/Art/Characters/Guard/Guard_Captain.prefab";
    private static readonly Vector3 GuardSpot = new Vector3(-1.6f, 0.59f, -0.5f);   // 마녀 모델의 자리에서(m). 화면에서 영주의 오른쪽이고, 마루 위다. TODO(임시)
    private const float GuardSize = 2.75f;                                          // 뼈대가 같은 영주와 같은 크기
    private const string LordModel = LordArt + "Char_Gusto_Big.fbx";
    private const string WitchMoves = "Assets/_Project/Art/Characters/Witch/AC_Witch.controller";

    // LordBody의 칸과 그림 이름의 끝
    private static readonly (string field, string picture)[] Faces =
    {
        ("hungry", "Hungry"), ("normal", "Normal"), ("happy", "Happy"), ("sleep", "Sleep"), ("wake", "Wake"), ("yuck", "Yuck"),
        ("blink", "Blink"), ("bite", "Bite"), ("chew", "Chew1"), ("chewOther", "Chew2"), ("joy", "Joy"), ("greed", "Greed")
    };

    [MenuItem("Sandwich/구스토와 경비대장을 씬에 넣기")]
    private static void AddToScene()
    {
        var talk = Object.FindFirstObjectByType<WitchTalkView>(FindObjectsInactive.Include);
        var view = Object.FindFirstObjectByType<WitchView>(FindObjectsInactive.Include);
        if (talk == null || view == null)
        {
            Debug.LogError("[구스토와 경비대장] PlaytestMaking 씬을 먼저 열어 주세요.");
            return;
        }

        var missing = new List<string>();
        T Need<T>(T found, string name) where T : Object
        {
            if (found == null)
                missing.Add(name);
            return found;
        }
        T Asset<T>(string path) where T : Object => Need(AssetDatabase.LoadAssetAtPath<T>(path), path);

        var sounds = Need(Object.FindFirstObjectByType<ForestSounds>(FindObjectsInactive.Include), "ForestSounds");
        var land = Asset<AudioClip>(LandSound);
        var guardBody = Asset<GameObject>(GuardPath);
        var lordModel = Asset<GameObject>(LordModel);
        var lordSkin = Asset<Material>(LordArt + "Materials/M_Gusto_Body.mat");
        var lordFace = Asset<Material>(LordArt + "Materials/M_Gusto_Face.mat");
        var bubble = Asset<Material>(BubbleArt + "Bubble.mat");
        var bubbleShine = Asset<Material>(BubbleArt + "BubbleShine.mat");
        var moves = Asset<AnimatorController>(WitchMoves);
        var jump = Need(AssetDatabase.LoadAllAssetsAtPath(LordModel).OfType<AnimationClip>().FirstOrDefault(clip => clip.name == "Jump"), "구스토 모델의 동작 Jump");
        var faces = Faces.Select(face => (face.field, (Object)Asset<Texture2D>($"{LordArt}T_Gusto_Face_{face.picture}.png"))).ToArray();

        var witchBody = Need(Field<Renderer>(view, "model") as SkinnedMeshRenderer, "WitchView의 model (마녀의 몸)");
        var witch = Need(witchBody != null ? witchBody.GetComponentInParent<Animator>(true) : null, "마녀 모델의 Animator");
        var witchBubble = Need(witch != null ? Skin(witch.transform, "Bubble") : null, "마녀 모델의 Bubble");
        var lordBodySource = Need(lordModel != null ? Skin(lordModel.transform, "Char_Gusto") : null, "구스토 모델의 Char_Gusto");
        var lordBubbleSource = Need(lordModel != null ? Skin(lordModel.transform, "Bubble") : null, "구스토 모델의 Bubble");
        Dictionary<string, Transform> bones = witch != null ? BonesOf(witch.transform) : null;
        if (bones != null && lordBodySource != null && lordBubbleSource != null && witchBody != null)
        {
            foreach (string bone in lordBodySource.bones.Concat(lordBubbleSource.bones).Select(bone => bone.name).Distinct())
                Need(bones.TryGetValue(bone, out Transform found) ? found : null, "마녀의 뼈 " + bone);
            foreach (string bone in Misplaced(witchBody, lordBodySource))
                missing.Add($"뼈 {bone}의 자리가 마녀와 구스토에서 다릅니다");
        }
        if (missing.Count > 0)
        {
            Debug.LogError("[구스토와 경비대장] 찾지 못한 것이 있어 아무것도 바꾸지 않았습니다:\n- " + string.Join("\n- ", missing));
            return;
        }
        Link(sounds, ("lordLand", land));

        LearnJump(moves, jump);
        LordBody lord = SeatLord(witch.transform);
        SkinnedMeshRenderer lordBody = Wear(lord.transform, lordBodySource, witchBody, bones, lordSkin, lordFace);
        Wear(lord.transform, lordBubbleSource, witchBubble, bones, bubble, bubbleShine);
        Link(lord, faces);
        Link(lord, ("body", lordBody));
        using (var edit = new SerializedObject(lord))
        {
            SerializedProperty parts = edit.FindProperty("witchParts");
            parts.arraySize = 2;
            parts.GetArrayElementAtIndex(0).objectReferenceValue = witchBody;
            parts.GetArrayElementAtIndex(1).objectReferenceValue = witchBubble;
            edit.ApplyModifiedProperties();
        }

        Link(talk, ("guard", StandGuard(witch.transform, guardBody)));
        Link(view, ("lord", lord));
        EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        Debug.Log("[구스토와 경비대장] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static T Field<T>(Object owner, string field) where T : Object
    {
        using var read = new SerializedObject(owner);
        return read.FindProperty(field).objectReferenceValue as T;
    }

    // 마녀의 동작 표에 점프를 더한다. 끝나면 다시 앉는다
    private static void LearnJump(AnimatorController moves, AnimationClip jump)
    {
        AnimatorStateMachine states = moves.layers[0].stateMachine;
        AnimatorState state = states.states.Select(each => each.state).FirstOrDefault(each => each.name == "Jump");
        if (state == null)
        {
            state = states.AddState("Jump");
            AnimatorStateTransition back = state.AddTransition(states.states.First(each => each.state.name == "Sit").state);
            back.hasExitTime = true;
            back.exitTime = 1f;
            back.duration = 0f;
        }
        state.motion = jump;
        EditorUtility.SetDirty(moves);
        AssetDatabase.SaveAssetIfDirty(moves);
    }

    // 영주 옆에 세운다. 마녀 모델 밖에 두어야 영주가 뛰어오를 때 함께 뜨지 않는다
    private static Animator StandGuard(Transform witch, GameObject body)
    {
        Transform found = witch.parent != null ? witch.parent.Find("Guard") : witch.gameObject.scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Guard")?.transform;
        if (found != null)
            return found.GetComponentInChildren<Animator>(true);
        var made = (GameObject)PrefabUtility.InstantiatePrefab(body, witch.parent);
        Undo.RegisterCreatedObjectUndo(made, UndoName);
        made.name = "Guard";
        made.transform.SetPositionAndRotation(witch.position + GuardSpot, witch.rotation);
        made.transform.localScale = Vector3.one * GuardSize;
        made.SetActive(false);   // WitchTalkView가 별장일 때만 켠다
        return made.GetComponentInChildren<Animator>(true);
    }

    private static LordBody SeatLord(Transform witch)
    {
        var lord = witch.GetComponentInChildren<LordBody>(true);
        if (lord != null)
            return lord;
        var made = new GameObject("Gusto");
        Undo.RegisterCreatedObjectUndo(made, UndoName);
        made.transform.SetParent(witch, false);
        made.layer = witch.gameObject.layer;
        made.SetActive(false);   // WitchView가 별장일 때만 켠다
        return made.AddComponent<LordBody>();
    }

    // 구스토의 살(메시)을 마녀의 뼈에 입힌다. like: 같은 자리에 있는 마녀의 것
    private static SkinnedMeshRenderer Wear(Transform lord, SkinnedMeshRenderer source, SkinnedMeshRenderer like, Dictionary<string, Transform> bones, params Material[] paints)
    {
        Transform found = lord.Find(source.name);
        SkinnedMeshRenderer skin;
        if (found != null)
            skin = found.GetComponent<SkinnedMeshRenderer>();
        else
        {
            var made = new GameObject(source.name);
            Undo.RegisterCreatedObjectUndo(made, UndoName);
            made.transform.SetParent(lord, false);
            made.layer = like.gameObject.layer;
            skin = made.AddComponent<SkinnedMeshRenderer>();
        }
        Undo.RecordObject(skin, UndoName);
        skin.transform.localPosition = like.transform.localPosition;
        skin.transform.localRotation = like.transform.localRotation;
        skin.transform.localScale = like.transform.localScale;
        skin.sharedMesh = source.sharedMesh;
        skin.bones = source.bones.Select(bone => bones[bone.name]).ToArray();
        skin.rootBone = source.rootBone != null && bones.TryGetValue(source.rootBone.name, out Transform root) ? root : like.rootBone;
        skin.localBounds = source.localBounds;
        skin.sharedMaterials = paints;
        skin.shadowCastingMode = like.shadowCastingMode;
        skin.receiveShadows = like.receiveShadows;
        skin.quality = like.quality;
        skin.updateWhenOffscreen = like.updateWhenOffscreen;
        EditorUtility.SetDirty(skin);
        return skin;
    }

    private static SkinnedMeshRenderer Skin(Transform model, string name)
    {
        Transform part = model.Find(name);
        return part != null ? part.GetComponent<SkinnedMeshRenderer>() : null;
    }

    // 몸과 이름이 같은 뼈(Bubble)가 있어서 뼈대 아래만 본다
    private static Dictionary<string, Transform> BonesOf(Transform model)
    {
        var bones = new Dictionary<string, Transform>();
        Transform rig = model.Find("Rig_Witch");
        if (rig != null)
            foreach (Transform bone in rig.GetComponentsInChildren<Transform>(true))
                bones[bone.name] = bone;
        return bones;
    }

    // 두 몸이 함께 쓰는 뼈 가운데, 몸을 묶은 자리가 다른 것
    private static IEnumerable<string> Misplaced(SkinnedMeshRenderer witch, SkinnedMeshRenderer lord)
    {
        Matrix4x4[] witchBinds = witch.sharedMesh.bindposes, lordBinds = lord.sharedMesh.bindposes;
        var home = new Dictionary<string, Matrix4x4>();
        for (int i = 0; i < witch.bones.Length; i++)
            home[witch.bones[i].name] = witchBinds[i];
        for (int i = 0; i < lord.bones.Length; i++)
            if (home.TryGetValue(lord.bones[i].name, out Matrix4x4 bind) && Enumerable.Range(0, 16).Any(cell => Mathf.Abs(bind[cell] - lordBinds[i][cell]) > SameBone))
                yield return lord.bones[i].name;
    }
}

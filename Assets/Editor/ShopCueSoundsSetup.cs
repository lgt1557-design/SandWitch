using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 알림 소리(ShopCueSounds)와 비버의 망치질 소리를 씬 Lunch에 넣는다(메뉴 Sandwich > 알림 소리를 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 이미 소리가 들어 있는 칸은 그대로 둔다. 여러 번 눌러도 결과가 같다. 크기와 높낮이는 사용자가 들은 페이지(Docs/Sound/가게/듣기_다시쓰기.html)와 같다.
public static class ShopCueSoundsSetup
{
    private const string Audio = "Assets/_Project/Audio/";

    [MenuItem("Sandwich/알림 소리를 씬에 넣기")]
    private static void AddToScene()
    {
        var sounds = Object.FindFirstObjectByType<LunchSounds>();
        var beaver = Object.FindFirstObjectByType<BeaverMorning>(FindObjectsInactive.Include);
        if (sounds == null || beaver == null)
        {
            Debug.LogError("[알림 소리] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        if (!sounds.TryGetComponent(out ShopCueSounds cues))
            cues = Undo.AddComponent<ShopCueSounds>(sounds.gameObject);
        Link(cues, ("day", Find<ShopDay>()), ("board", Find<CuttingBoard>()), ("market", Find<IngredientMarket>()), ("waiter", Find<Waiter>()),
             ("chores", Find<ShopChores>()), ("bed", Find<ShopBed>()), ("reputation", Find<ReputationView>()), ("talk", Find<VillageTalk>()), ("trip", Find<VillageTrip>()),
             ("run", Find<LunchRun>()), ("doorButton", Find<ShopDoorButton>()), ("jar", Find<TipJarView>()), ("hiringBoard", Find<HiringBoard>()), ("skillBook", Find<ShopSkillBook>()));
        AddAmbience(sounds.gameObject);
        Link(sounds, ("murmur", Load("Shop/Shop_Murmur")), ("skillUp", Load("Shop/Shop_SkillUp")));
        using (var edit = new SerializedObject(Find<WrongEnterView>()))
        {
            edit.FindProperty("sound").objectReferenceValue = Load("Shop/Shop_WrongEnter");
            edit.FindProperty("pitch").floatValue = 1f;
            edit.ApplyModifiedProperties();
        }

        using (var edit = new SerializedObject(cues))
        {
            Fill(edit.FindProperty("pick"), "Skins/Forest/Forest_Key_1", 0.6f, 1.15f);
            Fill(edit.FindProperty("bought"), "Shop/Shop_Buy", 1f, 1f);
            Fill(edit.FindProperty("refused"), "Shop/Shop_Refuse", 1f, 1f);
            Fill(edit.FindProperty("panelOpen"), "Shop/Shop_PanelOpen", 0.6f, 1f);
            Fill(edit.FindProperty("panelClose"), "Shop/Shop_PanelClose", 0.6f, 1f);
            Fill(edit.FindProperty("grab"), "Shop/Shop_PutDown", 0.6f, 1.25f);
            Fill(edit.FindProperty("newStep"), "Skins/Forest/Forest_Clear", 0.7f, 1f);
            Fill(edit.FindProperty("cleaned"), "Skins/Forest/Forest_BubblePop", 0.4f, 1.2f);
            Fill(edit.FindProperty("wage"), "Shop/Shop_Coin", 0.4f, 0.75f);
            Fill(edit.FindProperty("morning"), "Feel/Feel_Rescue", 0.6f, 1f);
            Fill(edit.FindProperty("lieDown"), "Shop/Shop_LieDown", 0.8f, 1f);
            Fill(edit.FindProperty("door"), "Shop/Shop_Door", 0.8f, 1f);
            Fill(edit.FindProperty("openShop"), "Skins/Forest/Forest_LidPop", 1f, 1f);
            Fill(edit.FindProperty("closeShop"), "Shop/Shop_PanelClose", 1f, 0.8f);
            Fill(edit.FindProperty("jarCoin"), "Shop/Shop_JarCoin", 0.6f, 1f);
            Fill(edit.FindProperty("urgent"), "Shop/Shop_Urgent", 0.6f, 1f);
            ItemShop[] shops = Object.FindObjectsByType<ItemShop>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            SerializedProperty links = edit.FindProperty("itemShops");
            links.arraySize = shops.Length;
            for (int i = 0; i < shops.Length; i++)
                links.GetArrayElementAtIndex(i).objectReferenceValue = shops[i];
            SerializedProperty letters = edit.FindProperty("letters"), voices = edit.FindProperty("voices");
            if (letters.arraySize == 0)
            {
                letters.arraySize = 3;
                for (int i = 0; i < 3; i++)
                    Fill(letters.GetArrayElementAtIndex(i), "Talk/Talk_Letter_" + "abc"[i], 0.5f, 1f);
            }
            if (voices.arraySize == 0)
            {
                (string id, float pitch)[] all = { ("bruno", 0.8f), ("marta", 0.95f), ("lily", 1.1f), ("pip", 1.3f) };   // TODO(임시)
                voices.arraySize = all.Length;
                for (int i = 0; i < all.Length; i++)
                {
                    voices.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue = all[i].id;
                    voices.GetArrayElementAtIndex(i).FindPropertyRelative("pitch").floatValue = all[i].pitch;
                }
            }
            edit.ApplyModifiedProperties();
        }
        using (var edit = new SerializedObject(beaver))
        {
            SerializedProperty knocks = edit.FindProperty("knocks");
            if (knocks.arraySize == 0)
            {
                knocks.arraySize = 1;
                knocks.GetArrayElementAtIndex(0).objectReferenceValue = Load("Skins/Forest/Forest_BoardLand");
            }
            edit.ApplyModifiedProperties();
        }
        EditorSceneManager.MarkSceneDirty(sounds.gameObject.scene);
        Debug.Log("[알림 소리] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // 발소리와 마을의 낮과 밤. 소리 파일은 늘 지금 고른 것으로 다시 잇는다
    private static void AddAmbience(GameObject owner)
    {
        if (!owner.TryGetComponent(out ShopAmbience air))
            air = Undo.AddComponent<ShopAmbience>(owner);
        Link(air, ("player", Find<PlayerMover>()), ("trip", Find<VillageTrip>()), ("day", Find<ShopDay>()),
             ("dayLoop", Load("Shop/Village_Day")), ("nightLoop", Load("Shop/Village_Night")));
        using var edit = new SerializedObject(air);
        foreach ((string field, string file) in new[] { ("woodSteps", "Step_Wood_"), ("stoneSteps", "Step_Stone_") })
        {
            SerializedProperty steps = edit.FindProperty(field);
            steps.arraySize = 4;
            for (int i = 0; i < 4; i++)
                steps.GetArrayElementAtIndex(i).objectReferenceValue = Load("Shop/" + file + (i + 1));
        }
        edit.ApplyModifiedProperties();
    }

    private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

    private static void Fill(SerializedProperty cue, string file, float volume, float pitch)
    {
        SerializedProperty clip = cue.FindPropertyRelative("clip");
        if (clip.objectReferenceValue != null)
            return;
        clip.objectReferenceValue = Load(file);
        cue.FindPropertyRelative("volume").floatValue = volume;
        cue.FindPropertyRelative("pitch").floatValue = pitch;
    }

    private static AudioClip Load(string file)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + file + ".wav");
        if (clip == null)
            Debug.LogWarning($"[알림 소리] {file}을 찾지 못했습니다.");
        return clip;
    }
}

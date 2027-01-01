using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// 강도단이 오는 장면부터 게임의 끝까지의 검사(메뉴 Sandwich > 강도단 장면과 끝 검사)와, Play 중에 그 장면을 바로 시작하는 시험 메뉴. 게임에는 들어가지 않는다. (Docs/이어하기/강도단장면_넘겨주기.md)
// 시험은 저장하지 않는다: 장면이 끝나면 저장 없이 시작 화면으로 가고, 하던 칸은 시작하기 전 그대로다.
public static class TaleEndCheck
{
    private const string LunchRulesPath = "Assets/_Project/Data/Lunch/LunchRules.asset";
    private const string First = "gang_open", AfterWin = "gang_win", Lose = "gang_lose";
    private const string CheckMenu = "Sandwich/강도단 장면과 끝 검사", GangMenu = "Sandwich/이야기: 강도단 장면부터 (시험)", EndMenu = "Sandwich/이야기: 이긴 뒤부터 끝까지 (시험)";

    [MenuItem(GangMenu)]
    private static void PlayGang() => Begin(First);

    [MenuItem(EndMenu)]
    private static void PlayEnd() => Begin(AfterWin);

    [MenuItem(GangMenu, true), MenuItem(EndMenu, true)]
    private static bool IsPlaying() => Application.isPlaying;

    private static void Begin(string from)
    {
        var stage = Object.FindFirstObjectByType<TaleStage>();
        var day = Object.FindFirstObjectByType<ShopDay>();
        Tale tale = day == null || day.Tales == null ? null : day.Tales.Tales.FirstOrDefault(each => each.Id == First);
        if (tale == null)
            Debug.LogWarning("[이야기 시험] Lunch 씬에서, 메뉴 Sandwich > 이야기 장면을 씬에 넣기를 누른 뒤에 쓸 수 있습니다.");
        else if (stage == null || !stage.TryBegin(tale, from))
            Debug.LogWarning("[이야기 시험] 문을 열기 전이나 영업을 마친 뒤에, 다른 장면과 창이 없을 때만 시작할 수 있습니다.");
    }

    [MenuItem(CheckMenu)]
    private static void Check()
    {
        int failed = 0;
        void Expect(bool right, string rule)
        {
            if (right)
                return;
            failed++;
            Debug.LogError($"[강도단 장면 검사] 틀림: {rule}");
        }

        var rules = AssetDatabase.LoadAssetAtPath<TaleRules>(TaleSetup.RulesPath);
        Tale gang = rules == null ? null : rules.Tales.FirstOrDefault(tale => tale.Id == First);
        Expect(gang != null, "TaleRules에 강도단 장면이 있다 (메뉴 Sandwich > 이야기 장면을 씬에 넣기)");
        if (gang != null)
        {
            Expect(gang.Scenes.SequenceEqual(new[] { First, AfterWin, "rage", "ending", "ending_joke" }), "강도단부터 농담까지 차례대로 이어진다");
            Expect(gang.Gift == TaleGift.End, "다 보면 게임이 끝난다");
            CheckDue(Expect, rules, gang);
            CheckLines(Expect, rules, gang);
        }
        foreach (string key in new[] { "story.ui.thanks", "story.ui.to_title" })
            Expect(GameText.Has(key), $"{key}의 글이 있다");
        CheckScene(Expect);
        Debug.Log($"[강도단 장면 검사] 틀림 {failed}개");
    }

    // 나오는 때: 경비대와 축제를 본 뒤, 모든 해금의 평판에서, 저녁에만
    private static void CheckDue(Action<bool, string> expect, TaleRules rules, Tale gang)
    {
        var lunch = AssetDatabase.LoadAssetAtPath<LunchRules>(LunchRulesPath);
        int all = lunch.StepsBetween(0, int.MaxValue).Max(step => step.Reputation);
        ShopProgress At(int reputation, params string[] seen)
        {
            var shop = new ShopProgress(0);
            shop.GainReputation(reputation);
            foreach (string id in seen)
                shop.See(id);
            return shop;
        }
        string[] before = rules.Tales.TakeWhile(tale => tale != gang).Select(tale => tale.Id).ToArray();
        expect(before.Contains("guards") && before.Contains("invite"), "경비대와 축제가 강도단보다 앞에 있다");
        expect(gang.IsDue(At(all, before), TaleTime.Evening), "축제에 다녀온 뒤 모두 해금하면 그날 저녁에 강도단이 온다");
        expect(!gang.IsDue(At(all, before), TaleTime.Morning), "아침에는 오지 않는다");
        expect(!gang.IsDue(At(all - 1, before), TaleTime.Evening), "모두 해금하기 전에는 오지 않는다");
        expect(!gang.IsDue(At(all, before.Where(id => id != "invite").ToArray()), TaleTime.Evening), "축제에 다녀오기 전에는 오지 않는다");
    }

    private static void CheckLines(Action<bool, string> expect, TaleRules rules, Tale gang)
    {
        var standing = new HashSet<string>();
        var all = new List<TaleLine>();
        foreach (string scene in gang.Scenes.Append(Lose))
        {
            List<TaleLine> lines = TaleLine.Of(scene);
            expect(lines.Count > 0, $"{scene}의 대사가 있다");
            foreach (TaleLine line in lines)
            {
                string at = $"{scene}의 \"{line.Text}\"";
                expect(line.UnknownTag == null, $"{at}: 꼬리표를 안다 ({line.UnknownTag})");
                expect(line.Who == TaleLine.Tell || line.Who == TaleLine.Think || GameText.Has($"story.name.{line.Who}"), $"{at}: 말하는 사람({line.Who})의 이름이 있다");
                foreach (string who in line.Here.Concat(line.Enters))
                {
                    TaleCast cast = rules.CastOf(who);
                    expect(cast != null && cast.prefab != null, $"{at}: 나오는 {who}의 모형이 있다");
                    standing.Add(who);
                }
                // 진 뒤의 대사는 상에 앉은 강도단이 한다
                expect(scene == Lose || line.Who == TaleLine.Tell || line.Who == TaleLine.Think || line.Who == TaleLine.Witch || standing.Contains(line.Who) || line.Text == TaleLine.Of("ending")[1].Text, $"{at}: 말하는 {line.Who}가 서 있다");
                if (line.Burns || line.Feasts)   // 화면을 덮고 모두 치운다
                    standing.Clear();
                if (scene != Lose)
                    all.Add(line);
            }
        }
        foreach (string sound in TaleLine.Sounds)
            expect(rules.SoundOf(sound)?.clip != null, $"{sound}의 소리가 있다 (메뉴 Sandwich > 이야기 장면을 씬에 넣기)");
        int feast = all.FindIndex(line => line.Feasts), glow = all.FindIndex(line => line.Glows), fire = all.FindIndex(line => line.Burns), ash = all.FindIndex(line => line.IsAsh);
        expect(feast == TaleLine.Of(First).Count - 1, "강도단 장면의 마지막 줄 뒤에 먹인다");
        expect(feast < glow && glow <= fire && fire < ash, "먹이기, 눈빛, 화염, 재의 차례다");
        expect(fire >= 0 && ash > fire && all.Skip(fire + 1).Take(ash - fire - 1).All(line => line.IsDark), "화염부터 재만 남은 가게까지는 검은 화면이다");
        expect(all.Count(line => line.Crashes) == 1, "탁자가 한 번 부서진다");
    }

    // 지금 열린 씬이 Lunch일 때만 본다
    private static void CheckScene(Action<bool, string> expect)
    {
        var stage = Object.FindFirstObjectByType<TaleStage>(FindObjectsInactive.Include);
        if (stage == null)
        {
            Debug.Log("[강도단 장면 검사] Lunch 씬이 열려 있지 않아 씬은 보지 않았습니다.");
            return;
        }
        using var read = new SerializedObject(stage);
        foreach (string field in new[] { "bandits", "shop", "shake" })
            expect(read.FindProperty(field).objectReferenceValue != null, $"TaleStage의 {field}가 이어져 있다 (메뉴 Sandwich > 이야기 장면을 씬에 넣기, 강도단을 씬에 넣기)");
        expect(read.FindProperty("staysInAsh").arraySize > 0, "재 속에서도 모래가 보인다");
        expect(Object.FindFirstObjectByType<TalePowerView>(FindObjectsInactive.Include) != null, "화염을 그리는 화면(TalePowerView)이 있다");
        if (!stage.HasAshShop)
            Debug.Log("[강도단 장면 검사] 재만 남은 가게의 모형(TaleStage > Ash Shop)이 아직 비어 있습니다. 가게를 잿빛으로 덮고 이어 갑니다.");
    }
}

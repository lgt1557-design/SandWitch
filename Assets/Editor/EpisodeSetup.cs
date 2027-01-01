using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 에피소드 고르기를 숲 씬(PlaytestMaking)에 넣고 검사한다. 이미 있는 에셋의 값은 바꾸지 않는다.
public static class EpisodeSetup
{
    private const string RulesPath = "Assets/_Project/Data/Lunch/EpisodeRules.asset", TalesPath = "Assets/_Project/Data/Lunch/TaleRules.asset", ArtFolder = "Assets/_Project/Art/UI/Episodes";
    private const string CheckMenu = "Sandwich/에피소드 검사";

    [MenuItem("Sandwich/에피소드 고르기를 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Object.FindFirstObjectByType<PlaytestRun>();
        if (run == null)
        {
            Debug.LogError("[에피소드] PlaytestMaking 씬을 열고 눌러 주세요.");
            return;
        }
        var rules = AssetDatabase.LoadAssetAtPath<EpisodeRules>(RulesPath);
        if (rules == null)
        {
            rules = ScriptableObject.CreateInstance<EpisodeRules>();
            rules.Fill(new[]
            {
                new Episode("guards", 3, 600, Picture("Villa")),        // TODO(임시): 평판
                new Episode("invite", 7, 4800, Picture("Fair")),
                new Episode("gang_open", 18, 16700, Picture("Gang"))
            });
            AssetDatabase.CreateAsset(rules, RulesPath);
        }
        using var edit = new SerializedObject(run);
        edit.FindProperty("episodes").objectReferenceValue = rules;
        edit.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[에피소드] 고르기 화면을 넣었습니다. 씬을 저장하세요.");
    }

    private static Sprite Picture(string name)
    {
        string path = $"{ArtFolder}/UI_Episode_{name}.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = true;   // 작은 화면에서 줄어도 지글거리지 않게
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    [MenuItem(CheckMenu)]
    private static void Check()
    {
        var wrong = new List<string>();
        var rules = AssetDatabase.LoadAssetAtPath<EpisodeRules>(RulesPath);
        var tales = AssetDatabase.LoadAssetAtPath<TaleRules>(TalesPath);
        if (rules == null || tales == null)
            wrong.Add("에셋이 없다");
        else
            foreach (Episode episode in rules.Episodes)
            {
                // 때가 되지 않은 장면이면, 저장되지 않는 가게에 혼자 남는다
                if (tales.NextFor(episode.NewProgress(tales), TaleTime.Evening)?.Id != episode.Tale)
                    wrong.Add($"{episode.Tale}: 이 가게에서는 그 장면이 나오지 않는다");
                if (episode.Picture == null)
                    wrong.Add($"{episode.Tale}: 사진이 없다");
                wrong.AddRange(new[] { "name", "about", "length" }.Where(part => !GameText.Has($"episode.{episode.Tale}.{part}")).Select(part => $"{episode.Tale}: {part}의 글이 없다"));
            }
        foreach (string line in wrong)
            Debug.LogError($"[에피소드 검사] {line}");
        Debug.Log($"[에피소드 검사] 틀림 {wrong.Count}개");
    }
}

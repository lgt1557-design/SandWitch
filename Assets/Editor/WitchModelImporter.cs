using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// 새 마녀 모델은 그늘이 단순하게 지도록 빛 받는 방향(노멀)을 일부러 바꿔 두었다.
/// 그 방향으로 외곽선을 밀면 선이 끊기므로, 실제 모양의 방향을 계산해 탄젠트에 넣어 둔다.
/// (셰이더 Sandwich/Toon Character의 _OutlineTangent가 읽는다)
public class WitchModelImporter : AssetPostprocessor
{
    bool IsWitch => assetPath.EndsWith("/Char_Witch.fbx");

    void OnPreprocessModel()
    {
        if (!IsWitch) return;
        var importer = (ModelImporter)assetImporter;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.None;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
    }

    static readonly HashSet<string> Loops = new() { "Sit", "Sleep", "Idle", "Urge", "Content", "Clear" };

    // 앉아 있는 동안 이어지는 동작은 되풀이한다. 먹는 동작(MouthOpen, Chew)은 하던 동작 위에 고개만 더해지게,
    // 가만히 앉은 모습에서 얼마나 움직였는지로 읽는다: MouthOpen은 첫 장면, Chew는 마지막 장면이 가만히 앉은 모습이다.
    void OnPreprocessAnimation()
    {
        if (!IsWitch) return;
        var importer = (ModelImporter)assetImporter;
        var clips = importer.defaultClipAnimations;
        foreach (var clip in clips)
        {
            clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
            clip.loopTime = Loops.Contains(clip.name);
            clip.hasAdditiveReferencePose = clip.name is "MouthOpen" or "Chew";
            clip.additiveReferencePoseFrame = clip.name == "Chew" ? clip.lastFrame : clip.firstFrame;
        }
        importer.clipAnimations = clips;
    }

    void OnPostprocessModel(GameObject root)
    {
        if (!IsWitch) return;
        foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>()) StoreOutlineDirection(skin.sharedMesh);
    }

    static void StoreOutlineDirection(Mesh mesh)
    {
        var points = mesh.vertices;
        var triangles = mesh.triangles;
        var sums = new Dictionary<Vector3, Vector3>();   // 같은 자리의 점은 한 점으로 본다
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 a = points[triangles[i]], b = points[triangles[i + 1]], c = points[triangles[i + 2]];
            Vector3 normal = Vector3.Cross((b - a) * 1e4f, (c - a) * 1e4f);   // 큰 면일수록 많이 반영된다. 모델 단위가 작아 키워서 계산한다
            foreach (var p in new[] { a, b, c }) { sums.TryGetValue(p, out var sum); sums[p] = sum + normal; }
        }
        var tangents = new Vector4[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 n = sums.TryGetValue(points[i], out var sum) ? sum.normalized : Vector3.up;
            tangents[i] = new Vector4(n.x, n.y, n.z, 1);
        }
        mesh.tangents = tangents;
    }
}

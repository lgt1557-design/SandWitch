using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

// 플레이테스트 조리대에 숲과 같은 펜 선 나무 질감을 입힌다 (아트 가이드 1.1절, 사용자가 고른 B "차분하게" 2026-12-24).
// 원래 모형은 그대로 두고, 결 방향을 새로 잡은 모형과 재질을 만들어 열려 있는 씬의 조리대에 끼운다. 여러 번 실행해도 결과가 같다.
// 질감 그림은 Docs/Art/모델/만들기/조리대펜선/wood.js가 만든다.
public static class CounterInkBuilder
{
    private const string Folder = "Assets/_Project/Art/Props/Counter_Ink/";
    private const string Source = "Assets/_Project/Art/Props/Counter_Meat/Prop_Counter_Meat";
    private const float Gap = 0.09f;    // 재료를 두지 않는 여섯 칸(P [ ] ; ' /)을 오른쪽으로 떨어뜨리는 폭 (m)
    private const int Variants = 3;     // 통과 뚜껑의 무늬가 다 같아 보이지 않게

    private enum Tone { Frame, Board, Inside, Lid, Tray }   // 앞의 셋은 몸통 재질 칸의 차례. 1번이 도마여야 스킨이 맞게 입는다 (CounterKeyGrid)

    // 줄마다: 붙어 있는 마지막 두 칸, 떨어뜨릴 칸들
    private static readonly (Key before, Key last, Key[] apart)[] Rows =
    {
        (Key.I, Key.O, new[] { Key.P, Key.LeftBracket, Key.RightBracket }),
        (Key.K, Key.L, new[] { Key.Semicolon, Key.Quote }),
        (Key.Comma, Key.Period, new[] { Key.Slash }),
    };

    [MenuItem("Sandwich/조리대 펜 선 입히기")]
    public static void Build()
    {
        CounterKeyGrid[] grids = Object.FindObjectsByType<CounterKeyGrid>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (EditorApplication.isPlaying || grids.Length == 0 || !grids.All(IsLongCounter))
        {
            Debug.LogWarning("[조리대] 플레이테스트 씬을 열고 Play를 끈 뒤 실행하세요.");
            return;
        }

        Material[] materials = { Mat(Tone.Frame, 1.4f, 0.385f), Mat(Tone.Board, 3.1f, 0.95f), Mat(Tone.Inside, 1f, 1f), Mat(Tone.Lid, 0.9f, 0.25f), Mat(Tone.Tray, 0.9f, 0.25f) };
        Dictionary<string, Mesh> parts = AssetDatabase.LoadAllAssetsAtPath(Source + ".fbx").OfType<Mesh>().ToDictionary(mesh => mesh.name);
        var bins = new Mesh[Variants];
        var lids = new Mesh[Variants];
        for (int i = 0; i < Variants; i++)
        {
            bins[i] = Save(Redraw(Read(parts["Bin_meat_Q"]), i + 1, _ => 0, 1), "Counter_Ink_Bin" + i);
            lids[i] = Save(Redraw(Read(parts["Lid_meat_R"]), i + 11, _ => 0, 1), "Counter_Ink_Lid" + i);
        }

        Mesh body = null;
        foreach (CounterKeyGrid grid in grids)
        {
            Dictionary<string, Transform> found = grid.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("Bin_") || t.name.StartsWith("Lid_") || t.name.StartsWith("Food_") || t.name == "Body")
                .ToDictionary(t => t.name.Split('_')[0] + "_" + t.name.Split('_').Last());
            foreach (var row in Rows)
                Spread(found, row.before, row.last, row.apart);
            if (body == null)
                body = Save(Redraw(Widen(Read(AssetDatabase.LoadAssetAtPath<Mesh>(Source + "_BodyLong.asset")), found), 21, BodyTone, 3), "Counter_Ink_Body");

            Wear(found["Body_Body"], body, materials[0], materials[1], materials[2]);
            int k = 0;
            foreach (var part in found.OrderBy(pair => pair.Key))
                if (part.Key.StartsWith("Bin_"))
                    Wear(part.Value, bins[k++ % Variants], materials[(int)Tone.Tray]);
                else if (part.Key.StartsWith("Lid_"))
                    Wear(part.Value, lids[k++ % Variants], materials[(int)Tone.Lid]);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(grids[0].gameObject.scene);
        Debug.Log("[조리대] 펜 선 질감을 입혔습니다. 씬을 저장하세요.");
    }

    // 플레이테스트의 긴 조리대만 고친다. 가게 씬의 보통 조리대에 긴 몸통을 끼우면 배치가 망가진다.
    private static bool IsLongCounter(CounterKeyGrid grid)
    {
        MeshFilter body = grid.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(filter => filter.name == "Body");
        return body != null && body.sharedMesh != null && (body.sharedMesh.name.EndsWith("_BodyLong") || body.sharedMesh.name == "Counter_Ink_Body");
    }

    // 여섯 칸을 앞 칸에서 한 칸 폭 + Gap만큼 떨어진 자리로 옮긴다.
    private static void Spread(Dictionary<string, Transform> parts, Key before, Key last, Key[] apart)
    {
        Vector3 origin = parts["Bin_" + last].localPosition;
        float pitch = origin.x - parts["Bin_" + before].localPosition.x;   // 화면 오른쪽이 -x
        for (int i = 0; i < apart.Length; i++)
            foreach (string kind in new[] { "Bin_", "Lid_", "Food_" })
                if (parts.TryGetValue(kind + apart[i], out Transform part))
                {
                    part.localPosition = origin + Vector3.right * (pitch * (i + 1) - Gap);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                }
    }

    private static void Wear(Transform part, Mesh mesh, params Material[] materials)
    {
        var filter = part.GetComponent<MeshFilter>();
        var renderer = part.GetComponent<MeshRenderer>();
        filter.sharedMesh = mesh;
        renderer.sharedMaterials = materials;
        PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
    }

    // ---------- 모형 ----------

    private class Piece { public List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>(); public List<Vector2> Uvs = new List<Vector2>(); public Bounds Box; public bool Panel; }   // 세 점씩 삼각형 하나

    // 이어진 면끼리 부품(널빤지 하나)으로 묶는다.
    private static List<Piece> Read(Mesh mesh)
    {
        using Mesh.MeshDataArray array = MeshUtility.AcquireReadOnlyMeshData(mesh);
        Mesh.MeshData data = array[0];
        int count = data.vertexCount;
        using var points = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.Temp);
        using var normals = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.Temp);
        using var uvs = new Unity.Collections.NativeArray<Vector2>(count, Unity.Collections.Allocator.Temp);
        data.GetVertices(points);
        data.GetNormals(normals);
        data.GetUVs(0, uvs);
        var corners = new List<int>();
        for (int s = 0; s < data.subMeshCount; s++)
        {
            using var indices = new Unity.Collections.NativeArray<int>(data.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp);
            data.GetIndices(indices, s);
            corners.AddRange(indices);
        }

        var spots = new Dictionary<Vector3Int, int>();
        var spotOf = new int[count];
        for (int i = 0; i < count; i++)
        {
            Vector3Int spot = Vector3Int.RoundToInt(points[i] * 5000f);
            if (!spots.TryGetValue(spot, out spotOf[i]))
                spots[spot] = spotOf[i] = spots.Count;
        }
        int[] parent = Enumerable.Range(0, spots.Count).ToArray();
        int Root(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
        for (int i = 0; i < corners.Count; i += 3)
        {
            parent[Root(spotOf[corners[i]])] = Root(spotOf[corners[i + 1]]);
            parent[Root(spotOf[corners[i + 1]])] = Root(spotOf[corners[i + 2]]);
        }

        var pieces = new Dictionary<int, Piece>();
        foreach (int i in corners)
        {
            int root = Root(spotOf[i]);
            if (!pieces.TryGetValue(root, out Piece piece))
                pieces[root] = piece = new Piece { Box = new Bounds(points[i], Vector3.zero) };
            piece.Points.Add(points[i]);
            piece.Normals.Add(normals[i]);
            piece.Uvs.Add(uvs[i]);
            piece.Box.Encapsulate(points[i]);
        }
        return pieces.Values.ToList();
    }

    // 떨어뜨린 칸에 맞춰 오른쪽 나무판을 밀고, 벌어진 틈을 같은 나무판으로 메운다.
    private static List<Piece> Widen(List<Piece> pieces, Dictionary<string, Transform> parts)
    {
        foreach (Piece piece in pieces)   // 재료 줄 양옆의 긴 나무판
            piece.Panel = piece.Box.size.x > 1.5f && piece.Box.size.x < 3f && piece.Box.size.y > 0.15f;
        foreach (var row in Rows)
        {
            Vector3 last = parts["Bin_" + row.last].localPosition;
            float half = (parts["Bin_" + row.before].localPosition.x - last.x) / 2f;
            float end = parts["Bin_" + row.apart.Last()].localPosition.x - half;   // 줄의 오른쪽 끝
            Piece fill = pieces.Single(p => p.Box.min.x < -3.3f && p.Box.max.x > -1.6f && p.Box.max.x < -0.9f && Mathf.Abs(p.Box.center.y - last.y) < 0.06f);
            pieces.Add(Stretch(fill, last.x - half - Gap + 0.002f, last.x - half - 0.002f));
            pieces[pieces.IndexOf(fill)] = Stretch(fill, fill.Box.min.x, end - 0.002f);
        }
        return pieces;
    }

    // 양 끝의 둥근 모서리는 그대로 두고 길이만 바꾼 나무판
    private static Piece Stretch(Piece piece, float from, float to)
    {
        var copy = new Piece { Normals = piece.Normals, Uvs = piece.Uvs, Box = piece.Box, Panel = piece.Panel };
        copy.Points.AddRange(piece.Points.Select(p => new Vector3(p.x < piece.Box.center.x ? p.x - piece.Box.min.x + from : p.x - piece.Box.max.x + to, p.y, p.z)));
        copy.Box.SetMinMax(new Vector3(from, piece.Box.min.y, piece.Box.min.z), new Vector3(to, piece.Box.max.y, piece.Box.max.z));
        return copy;
    }

    // 원래 질감의 밝기로 도마, 나무, 어두운 안쪽을 가른다.
    private static int BodyTone(Piece piece)
    {
        if (oldLook == null)
            (oldLook = new Texture2D(2, 2)).LoadImage(System.IO.File.ReadAllBytes(Source + "_BaseColor.png"));
        float light = 0f, area = 0f;
        for (int i = 0; i < piece.Points.Count; i += 3)
        {
            float size = Vector3.Cross(piece.Points[i + 1] - piece.Points[i], piece.Points[i + 2] - piece.Points[i]).magnitude;
            Vector2 uv = (piece.Uvs[i] + piece.Uvs[i + 1] + piece.Uvs[i + 2]) / 3f;
            light += oldLook.GetPixelBilinear(uv.x, uv.y).grayscale * size;
            area += size;
        }
        light /= Mathf.Max(area, 1e-9f);
        return (int)(light < 0.22f ? Tone.Inside : light > 0.58f ? Tone.Board : Tone.Frame);
    }
    private static Texture2D oldLook;

    // 널빤지마다 긴 쪽을 결 방향으로 삼아 UV를 새로 편다. UV 1 = 1m, 무늬 크기는 재질의 타일로 정한다.
    private static Mesh Redraw(List<Piece> pieces, int seed, System.Func<Piece, int> toneOf, int tones)
    {
        var random = new System.Random(seed);
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        List<int>[] triangles = Enumerable.Range(0, tones).Select(_ => new List<int>()).ToArray();
        foreach (Piece piece in pieces)
        {
            int tone = toneOf(piece);
            Vector3 grain = Vector3.zero;
            for (int i = 0; i < piece.Points.Count; i++)
            {
                Vector3 edge = piece.Points[i] - piece.Points[i % 3 == 2 ? i - 2 : i + 1];
                if (edge.sqrMagnitude > grain.sqrMagnitude)
                    grain = edge;
            }
            grain = grain.magnitude < 0.35f || Mathf.Abs(grain.normalized.x) > 0.85f ? Vector3.right : grain.normalized;
            var offset = new Vector2((float)random.NextDouble(), (float)random.NextDouble()) * 5f;

            for (int i = 0; i < piece.Points.Count; i += 3)
            {
                Vector3 cross = Vector3.Cross(piece.Points[i + 1] - piece.Points[i], piece.Points[i + 2] - piece.Points[i]);
                Vector3 face = cross.normalized;
                float longest = Mathf.Max((piece.Points[i + 1] - piece.Points[i]).magnitude, (piece.Points[i + 2] - piece.Points[i]).magnitude, (piece.Points[i + 2] - piece.Points[i + 1]).magnitude);
                bool wide = cross.magnitude > longest * 0.03f;   // 폭이 3cm보다 넓은 면
                Vector3 along = grain, across = Vector3.Cross(face, grain);
                if (across.magnitude < 0.5f)   // 널빤지의 잘린 끝
                {
                    across = Vector3.Cross(face, Mathf.Abs(face.y) > 0.7f ? Vector3.forward : Vector3.up);
                    along = Vector3.Cross(across.normalized, face);
                }
                across = across.normalized * (across.y + across.z * 0.5f < 0f ? -1f : 1f);
                for (int c = i; c < i + 3; c++)
                {
                    triangles[tone].Add(points.Count);
                    points.Add(piece.Points[c]);
                    // 양옆 긴 나무판은 끝점의 방향이 틀어져 있어 그늘이 길게 번졌다 (] 옆의 그림자). 넓은 면의 방향으로 바로잡는다
                    normals.Add(piece.Panel && wide ? face : piece.Normals[c]);
                    uvs.Add(offset + new Vector2(Vector3.Dot(piece.Points[c], along), Vector3.Dot(piece.Points[c], across)));
                }
            }
        }
        var mesh = new Mesh { subMeshCount = tones };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        for (int i = 0; i < tones; i++)
            mesh.SetTriangles(triangles[i], i);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        mesh.Optimize();
        return mesh;
    }

    // ---------- 파일 ----------

    private static Mesh Save(Mesh mesh, string name)
    {
        string path = Folder + name + ".asset";
        mesh.name = name;
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, saved);   // 같은 파일을 고쳐야 씬의 연결이 남는다
        Object.DestroyImmediate(mesh);
        return saved;
    }

    // along, across: 질감 한 장이 덮는 길이와 폭 (m)
    private static Material Mat(Tone tone, float along, float across)
    {
        string path = Folder + "M_CounterInk_" + tone + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
            AssetDatabase.CreateAsset(material = new Material(Shader.Find("Sandwich/Toon Prop")), path);
        if (tone == Tone.Inside)
            material.SetColor("_BaseColor", new Color(0.21f, 0.13f, 0.09f));
        else
        {
            string picture = Folder + "T_CounterInk_" + tone + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(picture);
            if (importer.anisoLevel != 8)
            {
                importer.anisoLevel = 8;   // 비스듬히 보이는 도마에서 선이 뭉개지지 않게
                importer.SaveAndReimport();
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            material.SetTextureScale("_BaseMap", new Vector2(1f / along, 1f / across));
        }
        var wood = AssetDatabase.LoadAssetAtPath<Material>(Source + ".mat");   // 빛과 그늘은 원래 조리대에서 맞춘 값 그대로
        foreach (string color in new[] { "_LitColor", "_ShadeColor" })
            material.SetColor(color, wood.GetColor(color));
        foreach (string number in new[] { "_ShadeEdge", "_ShadowStrength", "_OutlineWidth" })
            material.SetFloat(number, wood.GetFloat(number));
        material.SetFloat("_ShadeSoft", 0.04f);
        material.SetColor("_OutlineColor", new Color(0.11f, 0.075f, 0.055f));
        EditorUtility.SetDirty(material);
        return material;
    }
}

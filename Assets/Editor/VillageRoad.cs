using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 길목 마을의 땅: 풀밭과 굽은 흙길을 메시 하나로 그려 에셋으로 저장한다. VillageSetup이 부른다. 게임 중에는 쓰이지 않는다.
// 새 그림 없이 지금 있는 흙 재질(M_Village_Dirt)의 색만 바꿔 쓴다. 모양과 색은 시안 Docs/Art/시안/길목마을/2안_굽은길.jpg (Docs/Art/모델/만들기/이야기/길목마을.py)
public static class VillageRoad
{
    public const float Half = 1.5f;            // 길의 폭의 절반
    private const float LaneSide = 0.65f;      // 길의 가운데에서 걷는 줄까지
    private const float LaneEnd = 16.5f;       // 걷는 줄의 끝(x). 몸이 화면 밖에 다 나가는 곳
    private const float GroundHalf = 13.9f;    // 앞쪽 땅의 끝(x). 그 밖은 검은색이다
    private const float SpurTop = 4.5f;        // 건물까지 이어지는 흙의 끝(z). 건물에 가린다
    private const int Steps = 90;

    // 길의 가운데 (마을 안의 x, z)
    private static readonly Vector2[] Middle =
    {
        new Vector2(-15f, -0.5f), new Vector2(-9f, -0.35f), new Vector2(-4f, 0.35f), new Vector2(0f, 0.7f), new Vector2(4f, 0.6f), new Vector2(9f, -0.2f), new Vector2(15f, -0.5f)
    };

    private enum Paint { Grass, Edge, Line, Dirt, Center, Mark, Pebble }

    public static Vector2[] LaneToRight => Lane(-LaneSide).ToArray();
    public static Vector2[] LaneToLeft => Lane(LaneSide).Reverse().ToArray();

    private static IEnumerable<Vector2> Lane(float side)
    {
        yield return new Vector2(-LaneEnd, Middle[0].y + side);
        foreach (Vector2 at in Middle)
            yield return at + Vector2.up * side;
        yield return new Vector2(LaneEnd, Middle[Middle.Length - 1].y + side);
    }

    public static float MiddleAt(float x)
    {
        for (int i = 1; i < Middle.Length; i++)
            if (x <= Middle[i].x)
                return Mathf.Lerp(Middle[i - 1].y, Middle[i].y, Mathf.InverseLerp(Middle[i - 1].x, Middle[i].x, x));
        return Middle[Middle.Length - 1].y;
    }

    // spurs: 길에서 흙이 이어지는 건물의 x와 그 흙의 폭의 절반
    public static void Build(GameObject ground, string folder, params (float x, float half)[] spurs)
    {
        ground.AddComponent<MeshFilter>().sharedMesh = Save(Draw(spurs), $"{folder}/Mesh_VillageRoad.asset");
        ground.AddComponent<MeshRenderer>().sharedMaterials = new[]   // Paint의 차례
        {
            AssetDatabase.LoadAssetAtPath<Material>($"{folder}/Materials/M_Village_Grass.mat"),
            Tinted(folder, "M_Village_RoadEdge", new Color(0.62f, 0.80f, 0.65f)),
            Tinted(folder, "M_Village_RoadLine", new Color(0.38f, 0.34f, 0.36f)),
            AssetDatabase.LoadAssetAtPath<Material>($"{folder}/Materials/M_Village_Dirt.mat"),
            Tinted(folder, "M_Village_RoadCenter", new Color(0.82f, 0.79f, 0.89f)),
            Tinted(folder, "M_Village_RoadMark", new Color(0.69f, 0.62f, 0.64f)),
            Tinted(folder, "M_Village_RoadPebble", new Color(0.88f, 0.92f, 1f))
        };
    }

    private static Mesh Draw((float x, float half)[] spurs)
    {
        var points = new List<Vector3>();
        var faces = Enum.GetValues(typeof(Paint)).Cast<Paint>().ToDictionary(paint => paint, _ => new List<int>());
        var random = new System.Random(7);   // 누를 때마다 같은 길이 나오게

        // 층마다 높이를 조금씩 달리해 겹쳐도 깜빡이지 않는다. 밟는 바닥의 높이는 0이다
        Flat(Paint.Grass, -0.08f, new Vector2(-GroundHalf, -12f), new Vector2(GroundHalf, -12f), new Vector2(GroundHalf, 2.2f), new Vector2(-GroundHalf, 2.2f));
        Flat(Paint.Grass, -0.08f, new Vector2(-GroundHalf, 2.2f), new Vector2(GroundHalf, 2.2f), new Vector2(16.2f, 2.6f), new Vector2(16.2f, 12.6f), new Vector2(-16.2f, 12.6f), new Vector2(-16.2f, 2.6f));

        float[] xs = Enumerable.Range(0, Steps).Select(i => Mathf.Lerp(-GroundHalf, GroundHalf, i / (Steps - 1f))).ToArray();
        float[] middle = xs.Select((_, i) => Enumerable.Range(i - 4, 9).Average(k => MiddleAt(xs[Mathf.Clamp(k, 0, Steps - 1)]))).ToArray();   // 꺾이는 곳을 둥글게
        Band(Paint.Edge, -0.050f, 0.30f);
        Band(Paint.Line, -0.045f, 0.07f);
        Band(Paint.Dirt, -0.040f, 0f);
        Band(Paint.Center, -0.035f, -0.22f);

        // 가게와 두 진열대에서 길까지 이어지는 흙. 선은 길의 흙 아래, 흙은 길의 선 위라서 길과 한 덩어리로 보인다
        foreach ((float x, float half) in spurs)
        {
            float from = MiddleAt(x) + Half - 0.1f;
            Flat(Paint.Line, -0.043f, new Vector2(x - half - 0.07f, from), new Vector2(x + half + 0.07f, from), new Vector2(x + half * 0.8f + 0.07f, SpurTop), new Vector2(x - half * 0.8f - 0.07f, SpurTop));
            Flat(Paint.Dirt, -0.038f, new Vector2(x - half, from - 0.1f), new Vector2(x + half, from - 0.1f), new Vector2(x + half * 0.8f, SpurTop), new Vector2(x - half * 0.8f, SpurTop));
        }

        // 수레바퀴 자국. 가운데가 굵고 끝이 가는 선
        foreach (float side in new[] { -0.62f, 0.62f })
            for (int i = 0; i + 6 < Steps; i += 7)
            {
                int end = i + random.Next(4, 7), half = (i + end) / 2;
                Vector2 At(int k, float off) => new Vector2(xs[k], middle[k] + side + 0.05f * Mathf.Sin(k) + off);
                Flat(Paint.Mark, -0.030f, At(i, 0f), At(half, -0.025f), At(end, 0f), At(half, 0.025f));
            }

        for (int i = 0; i < 46; i++)
        {
            float x = Between(-13.4f, 13.4f), size = Between(0.04f, 0.1f);
            var at = new Vector2(x, MiddleAt(x) + Between(-0.9f, 0.9f) * Half);
            Flat(i % 2 == 0 ? Paint.Mark : Paint.Pebble, -0.028f,
                 Enumerable.Range(0, 8).Select(k => at + new Vector2(Mathf.Cos(k * Mathf.PI / 4f), Mathf.Sin(k * Mathf.PI / 4f) * 0.75f) * size).ToArray());
        }

        var mesh = new Mesh { name = "Mesh_VillageRoad", subMeshCount = faces.Count };
        mesh.SetVertices(points);
        mesh.SetNormals(Enumerable.Repeat(Vector3.up, points.Count).ToList());
        mesh.SetUVs(0, points.Select(at => new Vector2(at.x, at.z) / 5f).ToList());   // 흙 그림 한 장이 5m
        foreach (KeyValuePair<Paint, List<int>> face in faces)
            mesh.SetTriangles(face.Value, (int)face.Key);
        mesh.RecalculateBounds();
        return mesh;

        float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        // 길을 따라 이어지는 띠. 가장자리는 손으로 그린 것처럼 물결친다
        void Band(Paint paint, float height, float wider)
        {
            for (int i = 1; i < Steps; i++)
                Flat(paint, height, new Vector2(xs[i - 1], middle[i - 1] - Wide(xs[i - 1], 4f)), new Vector2(xs[i], middle[i] - Wide(xs[i], 4f)),
                     new Vector2(xs[i], middle[i] + Wide(xs[i], 1f)), new Vector2(xs[i - 1], middle[i - 1] + Wide(xs[i - 1], 1f)));
            float Wide(float x, float shift) => Half + wider + 0.1f * Mathf.Sin(x * 1.7f + shift) + 0.06f * Mathf.Sin(x * 3.9f + 2f * shift);
        }

        // 볼록한 판 하나. 모서리는 위에서 보아 시계 반대 방향으로 준다
        void Flat(Paint paint, float height, params Vector2[] corners)
        {
            int first = points.Count;
            points.AddRange(corners.Select(at => new Vector3(at.x, height, at.y)));
            for (int i = 2; i < corners.Length; i++)
                faces[paint].AddRange(new[] { first, first + i, first + i - 1 });   // 위를 보게
        }
    }

    // 이미 있으면 그 에셋의 속만 바꾼다. 씬의 연결이 끊기지 않는다
    private static Mesh Save(Mesh mesh, string path)
    {
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, saved);
        EditorUtility.SetDirty(saved);
        UnityEngine.Object.DestroyImmediate(mesh);
        return saved;
    }

    // 흙 재질에 색만 다르게 곱한 것. 이미 있으면 손으로 바꾼 색을 그대로 둔다
    private static Material Tinted(string folder, string name, Color color)
    {
        string path = $"{folder}/Materials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>($"{folder}/Materials/M_Village_Dirt.mat"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }
}

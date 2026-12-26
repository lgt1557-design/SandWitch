using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 3D 숲을 짓는 도구 (메뉴 Sandwich > 숲 짓기). 조각(Env_Forest.fbx)을 정해진 자리에 심어 "Forest" 하나로 묶는다. 게임 중에는 쓰이지 않는다.
// 늘 같은 씨앗을 써서 몇 번을 지어도 같은 숲이 나온다. 조각을 고치면 다시 지으면 된다.
// 자리는 게임 카메라 기준이다: s = 화면 오른쪽으로 몇 m, d = 카메라 앞으로 몇 m.
// 그림체: 마녀·조리대와 같은 셰이더(Toon Prop). 뒤로 갈수록 어둡고 푸르게 해서 끝이 안 보이게 한다. (아트 가이드 1.0)
public static class ForestBuilder
{
    private const string Folder = "Assets/_Project/Art/Env/Forest/";
    private const string RootName = "Forest";
    private const string AirName = "ForestAir";   // 햇살과 떠다니는 잎
    private const string SkyName = "ForestSky";   // 하늘 그림과 줄기 꼭대기의 잎
    private static readonly Vector2 Sun = new Vector2(6f, 16f);   // 빛줄기가 퍼져 나오는 곳 (화면 오른쪽으로 s, 높이)
    private static readonly Vector3 Eye = new Vector3(-19.9f, 0f, -12.75f);   // 게임 카메라가 선 자리 (바닥)
    private static readonly Vector2 PondCenter = new Vector2(0f, 9.29f);      // 4라운드에 도는 자리(TurtleRaceView)와 맞춘 것
    private static readonly Vector2 PondRadius = new Vector2(1.98f, 1.26f);
    private const float PondRough = 0.03f;    // 연못 가장자리의 울퉁불퉁함
    private const float WaterDrop = 0.13f;    // 물이 땅보다 낮은 정도 (m)

    // 줄마다: 카메라에서의 거리, 나무 간격, 색(원래 색에 곱한다). 둘째 줄부터 어둡게 해서 첫 줄 사이로 드는 빛기둥이 또렷하다 (사용자, 2026-12-24)
    private static readonly (float depth, float gap, Color leaf, Color bark)[] Rows =
    {
        (12.4f, 1.75f, Color.white, new Color(0.6f, 0.6f, 0.6f)),
        (14.2f, 1.35f, new Color(0.23f, 0.28f, 0.34f), new Color(0.24f, 0.28f, 0.31f)),
        (16.2f, 1.2f, new Color(0.16f, 0.21f, 0.35f), new Color(0.15f, 0.24f, 0.31f)),
        (18.6f, 1.15f, new Color(0.12f, 0.17f, 0.35f), new Color(0.10f, 0.21f, 0.29f)),
        (21.5f, 1.1f, new Color(0.08f, 0.14f, 0.33f), new Color(0.07f, 0.17f, 0.25f)),
    };

    private static System.Random random;
    private static Transform root;
    private static Dictionary<string, Mesh> parts;

    [MenuItem("Sandwich/숲 짓기")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[숲] Play를 끈 뒤 실행하세요. Play 중에 지은 숲은 사라집니다.");
            return;
        }
        random = new System.Random(7);
        parts = AssetDatabase.LoadAllAssetsAtPath(Folder + "Env_Forest.fbx").OfType<Mesh>().ToDictionary(m => m.name);
        GameObject old = GameObject.Find(RootName);
        if (old != null)
            Object.DestroyImmediate(old);
        root = new GameObject(RootName).transform;

        Ground();
        for (int row = 0; row < Rows.Length; row++)
            Row(row);
        foreach (var (s, d, girth) in new[] { (4.6f, 9.6f, 0.75f), (5.6f, 8.2f, 0.8f), (-4.7f, 9.8f, 0.7f), (-5.6f, 8.3f, 0.8f) })
        {
            Tree(s, d, girth, 0, 6);
            for (int i = 0; i < 4; i++)
                Bush(s + Range(-0.9f, 0.9f), d + Range(-0.6f, 0.5f), Range(0.4f, 0.8f), 0);
        }
        Edge();
        Pond();
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Debug.Log($"숲: 조각 {root.childCount}개, 삼각형 {root.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3)}개");
    }

    // ---------- 땅과 연못 ----------

    // 땅에 연못 모양 구멍을 내고 흙 벽을 세운 뒤 물을 낮게 둔다. 물이 땅 위에 얹혀 있으면 컵에 찬 물처럼 보인다 (사용자, 2026-12-24)
    private static void Ground()
    {
        Vector3 pond = At(PondCenter.x, PondCenter.y, 0f);
        Holed(26f, 26f, 0f, Mat("FloorFar", null, Hex("12302C"), 0f), At(0f, 14f, -0.04f), pond);
        Holed(11f, 5.6f, 0.04f, Mat("Floor", "Dirt", new Color(0.3f, 0.52f, 0.33f), 0f), At(0f, 8.4f, -0.02f), pond);
        Holed(6.2f, 3.6f, 0.05f, Mat("Dirt", "Dirt", Color.white, 0f), At(0.2f, 8.4f, 0f), pond);

        // 물가의 흙 벽: 바닥과 같은 흙 무늬를 그늘진 색으로. 매끈한 갈색 띠나 테두리 선을 두르면 나무판처럼 보인다 (사용자, 2026-12-24)
        // 뒤쪽은 Pond에서 낮은 덤불과 돌로 덮어 흙이 틈으로만 보인다. 검은 선은 땅이 꺾이는 앞쪽에만 긋는다.
        Put(Band(a => Rim(a, 1f, 0f), a => Rim(a, 0.95f, -WaterDrop * 1.4f)), Mat("Bank", "Dirt", new Color(0.8f, 0.76f, 0.7f), 0f), pond, Vector3.one, 0f, false);
        float Front(float a) => Mathf.InverseLerp(-0.35f, 0.2f, Mathf.Sin(a));
        Put(Band(a => Rim(a, 1f + 0.016f * Front(a), 0.004f), a => Rim(a, 1f - 0.002f * Front(a), 0.004f)), Mat("PondInk", null, Hex("1C130E"), 0f), pond, Vector3.one, 0f, false);
        Put(Blob(PondRadius.x, PondRadius.y, PondRough), Water(pond), pond + Vector3.down * WaterDrop, Vector3.one, 0f, false);

        for (int i = 0; i < 34; i++)
        {
            float angle = i * Mathf.PI * 2f / 34f + Range(-0.05f, 0.05f), size = Range(0.13f, 0.24f);
            GameObject rock = Rock(PondCenter.x + Mathf.Cos(angle) * (PondRadius.x + 0.02f), PondCenter.y + Mathf.Sin(angle) * (PondRadius.y + 0.02f), new Vector3(size * 1.25f, size * 0.75f, size)).gameObject;
            if (i % 4 == 2 || i % 7 == 3 || Mathf.Sin(angle) > 0.6f)   // 돌이 고르게 이어지면 그릇 테두리 같아서 군데군데 비우고, 뒤쪽 돌은 Pond에서 따로 놓는다. 만든 뒤 지워야 뒤에 심는 숲의 자리가 안 바뀐다
                Object.DestroyImmediate(rock);
        }
    }

    // 연못 가장자리의 한 점 (연못 가운데 기준). 살짝 울퉁불퉁하다.
    private static Vector3 Rim(float angle, float scale, float height)
    {
        float k = scale * Wobble(angle, PondRough);
        return new Vector3(Mathf.Cos(angle) * PondRadius.x * k, height, Mathf.Sin(angle) * PondRadius.y * k);
    }

    private static void Holed(float radiusX, float radiusZ, float rough, Material material, Vector3 position, Vector3 pond)
    {
        Vector3 hole = pond - position;
        hole.y = 0f;
        Put(Band(a => new Vector3(Mathf.Cos(a) * radiusX, 0f, Mathf.Sin(a) * radiusZ) * Wobble(a, rough), a => hole + Rim(a, 1f, 0f)), material, position, Vector3.one, 0f, false);
    }

    // 빈터 가장자리: 풀, 고사리, 꽃, 버섯, 돌. 동물이 달리는 길은 비운다.
    private static void Edge()
    {
        for (int i = 0; i < 90; i++)
        {
            float angle = Range(0f, Mathf.PI), far = Range(0.84f, 1f);   // 뒤쪽 절반만: 앞쪽은 조리대에 가려진다
            float s = 0.2f + Mathf.Cos(angle) * 6.0f * far, d = 8.4f + Mathf.Sin(angle) * 3.5f * far;
            float pick = Range(0f, 1f);
            string part = pick < 0.62f ? "Env_Grass" : pick < 0.82f ? "Env_Fern" : pick < 0.95f ? "Env_Flower" : "Env_Mushroom";
            float size = part == "Env_Fern" ? Range(0.7f, 1.05f) : Range(1f, 1.6f);
            Put(parts[part], Leaf(0), At(s, d, 0f), Vector3.one * size, Range(0f, 360f));
        }
        for (int i = 0; i < 8; i++)
            Rock(Range(2.9f, 4.6f) * (i % 2 == 0 ? 1f : -1f), Range(10.5f, 11.2f), new Vector3(Range(0.3f, 0.6f), Range(0.25f, 0.4f), Range(0.3f, 0.5f)));
    }

    // ---------- 나무와 덤불 ----------

    private static void Row(int row)
    {
        float depth = Rows[row].depth, half = depth * 0.6f + 1.5f;
        // 첫 줄은 빈터를 감싸듯 양옆이 앞으로 휜다
        float Bend(float s, float amount) => row == 0 ? Mathf.Pow(Mathf.Abs(s) / 7f, 2f) * amount : 0f;
        for (float s = -half; s <= half; s += Rows[row].gap * Range(0.75f, 1.25f))
            Tree(s, depth + Range(-0.4f, 0.4f) - Bend(s, 2.2f), Range(0.3f, 0.55f) * (row == 0 ? 1.15f : 1f), row, row < 2 ? 5 : 4);
        for (float s = -half; s <= half; s += Range(0.35f, 0.6f))
            Bush(s, depth - 0.55f + Range(-0.3f, 0.3f) - Bend(s, 2.4f), Range(0.45f, 0.95f), row);
    }

    private static void Tree(float s, float d, float girth, int row, int leaves)
    {
        string trunk = girth > 0.5f ? "Env_Trunk_A" : girth > 0.4f ? "Env_Trunk_B" : "Env_Trunk_C";
        float drawn = trunk == "Env_Trunk_A" ? 0.48f : trunk == "Env_Trunk_B" ? 0.4f : 0.29f;   // 모형의 원래 굵기
        float wide = girth / drawn;
        Put(parts[trunk], Mat("Bark" + row, "Bark", Rows[row].bark, Outline(row)), At(s, d, 0f), new Vector3(wide, 1.05f, wide), Range(0f, 360f), row < 2);
        for (int i = 0; i < leaves; i++)
        {
            float size = Range(0.9f, 1.6f);
            string part = row >= 2 ? "Env_Leaves_Far" : i % 2 == 0 ? "Env_Leaves_A" : "Env_Leaves_B";
            Put(parts[part], Leaf(row), At(s + Range(-1.1f, 1.1f), d + Range(-0.5f, 0.5f), Range(2.15f, 3.1f)), Vector3.one * size, Range(0f, 360f), row < 2);
        }
    }

    private static void Bush(float s, float d, float size, int row)
    {
        string part = row >= 2 ? "Env_Leaves_Far" : random.NextDouble() < 0.5 ? "Env_Bush_A" : "Env_Bush_B";
        Put(parts[part], Leaf(row), At(s, d, size * 0.24f), Vector3.one * size, Range(0f, 360f), row < 2);
    }

    private static MeshRenderer Rock(float s, float d, Vector3 size, float height = 0f) =>
        Put(parts[random.NextDouble() < 0.5 ? "Env_Rock_A" : "Env_Rock_B"], Mat("Rock", "Stone", Color.white, 1.3f), At(s, d, height + size.y * 0.12f), size, Range(0f, 360f));

    // 연못 소품: 연잎, 연꽃, 부들, 큰 바위. 물 위의 자리는 연못 반지름에 대한 비율(가운데 0, 뒤쪽이 +).
    // 연못 바로 둘레는 4라운드에 동물이 달리는 길이라 비우고, 가운데에는 바퀴 수가 뜬다.
    private static void Pond()
    {
        Vector3 On(float x, float back) => At(PondCenter.x + x * PondRadius.x, PondCenter.y + back * PondRadius.y, 0.006f - WaterDrop);
        foreach (var (x, back, size) in new[] { (-0.66f, -0.1f, 1.15f), (-0.5f, -0.36f, 0.95f), (-0.76f, 0.2f, 0.9f), (-0.52f, 0.22f, 1f), (0.6f, 0.3f, 1.1f), (0.76f, 0.06f, 1f), (0.56f, -0.02f, 0.8f), (0.5f, -0.56f, 1.1f), (0.66f, -0.38f, 0.85f), (-0.16f, 0.66f, 0.8f), (0.12f, 0.72f, 0.9f) })
            Put(parts[size > 0.92f ? "Env_Lily_A" : "Env_Lily_B"], Leaf(0), On(x, back), Vector3.one * size, Range(0f, 360f), false);
        foreach (var (x, back, size) in new[] { (-0.6f, 0.06f, 1.15f), (0.68f, 0.2f, 1.2f), (0.57f, -0.46f, 1f) })
            Put(parts["Env_Lotus"], Leaf(0), On(x, back), Vector3.one * size, Range(0f, 360f), false);
        foreach (var (x, back, size) in new[] { (-0.8f, 0.5f, 1f), (-0.66f, 0.68f, 0.85f), (0.82f, 0.46f, 0.95f), (0.7f, 0.66f, 1.1f), (0.56f, 0.78f, 0.8f) })
            Put(parts["Env_Cattail"], Leaf(0), On(x, back), Vector3.one * size, Range(0f, 360f), false);
        foreach (var (x, back, size) in new[] { (-0.9f, 0.3f, 0.42f), (-0.5f, 0.84f, 0.36f), (0.92f, 0.24f, 0.46f), (0.42f, 0.88f, 0.34f), (-0.84f, -0.46f, 0.3f), (0.8f, -0.54f, 0.34f) })
            Rock(PondCenter.x + x * PondRadius.x, PondCenter.y + back * PondRadius.y, new Vector3(size * 1.2f, size * 0.85f, size), -WaterDrop * 0.5f);
        // 뒤쪽 물가: 크기가 다른 돌 무리, 물 위로 걸친 낮은 덤불, 풀 포기
        foreach (var (x, back, size) in new[] { (-0.33f, 0.95f, 0.24f), (0.22f, 0.98f, 0.3f), (0.31f, 0.93f, 0.17f), (-0.06f, 0.9f, 0.13f) })
            Rock(PondCenter.x + x * PondRadius.x, PondCenter.y + back * PondRadius.y, new Vector3(size * 1.35f, size * 0.8f, size), -WaterDrop * 0.6f);
        Vector3 Lip(float x, float height) => At(PondCenter.x + x * PondRadius.x, PondCenter.y + (Mathf.Sqrt(1f - x * x) + 0.02f) * PondRadius.y, height);
        foreach (var (x, wide, tall) in new[] { (-0.5f, 0.42f, 0.26f), (-0.21f, 0.5f, 0.3f), (-0.1f, 0.36f, 0.2f), (0.08f, 0.44f, 0.27f), (0.38f, 0.4f, 0.24f), (0.5f, 0.46f, 0.3f) })
            Put(parts[random.NextDouble() < 0.5 ? "Env_Bush_A" : "Env_Bush_B"], Leaf(0), Lip(x, -0.02f), new Vector3(wide, tall, wide * 0.7f), Range(-25f, 25f), false);
        foreach (var (x, size) in new[] { (-0.28f, 0.85f), (0.0f, 0.95f), (0.15f, 0.7f), (0.44f, 0.9f) })
            Put(parts["Env_Grass"], Leaf(0), Lip(x, -0.03f), Vector3.one * size, Range(0f, 360f), false);
        foreach (var (s, d) in new[] { (3.65f, 10.5f), (-3.25f, 11f) })   // 빈터 양옆의 버섯과 풀
        {
            Put(parts["Env_Mushroom"], Leaf(0), At(s + 0.15f, d - 0.42f, 0f), Vector3.one * 1.2f, Range(0f, 360f));
            Put(parts["Env_Grass"], Leaf(0), At(s - 0.35f, d - 0.3f, 0f), Vector3.one * 1.3f, Range(0f, 360f));
        }
    }

    // ---------- 햇살과 떠다니는 잎 ----------

    // 숲과 따로 묶는다. 숲을 다시 지어도 Inspector에서 맞춘 빛과 잎의 값이 남는다. 이 메뉴를 다시 누르면 처음 값으로 돌아간다.
    [MenuItem("Sandwich/숲 햇살과 잎 짓기")]
    public static void BuildAir()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[숲] Play를 끈 뒤 실행하세요. Play 중에 지은 햇살과 잎은 사라집니다.");
            return;
        }
        GameObject old = GameObject.Find(AirName);
        if (old != null)
            Object.DestroyImmediate(old);
        Transform air = new GameObject(AirName).transform;

        // 빛줄기 (사용자, 2026-12-24): 몇 개만. 한 해에서 부챗살처럼 퍼져 줄기마다 기운 각도가 다르고, 폭과 길이도 다르다.
        // 자리는 줄기의 아래 끝이다 (화면 오른쪽으로 s, 앞으로 d). 가운데 위는 주문서가 덮는다.
        // 게임 화면에서 줄기끼리 겹치지 않게 놓았다. 앞뒤 거리가 달라도 화면에서는 겹칠 수 있으니, 옮기면 화면으로 확인한다.
        // 나무 사이: 앞줄 나무 뒤에 세우고 아래 끝은 덤불 뒤에 묻는다.
        Material far = Beam("Sunbeam", 0.2f, 0.1f, 0.4f, 0f);
        foreach (var (s, d, width, length) in new[] { (-4.7f, 13.2f, 0.6f, 4.6f), (3.75f, 13.1f, 1.1f, 4.8f) })
            Sunbeam(air, far, At(s, d, -0.4f), s, width, length);
        // 흙과 연못: 바닥이 밝아서 더 진하게, 끝까지 내려와 둥글게 닿는다. 가운데가 연못이다.
        Material near = Beam("SunbeamGround", 0.34f, 0.17f, 0.06f, 0.05f);
        foreach (var (s, d, width, length) in new[] { (-2.25f, 9f, 0.8f, 4.4f), (0.45f, 8.25f, 0.95f, 4.2f), (3.45f, 8.7f, 0.55f, 4.2f) })
            Sunbeam(air, near, At(s, d, 0f), s, width, length);
        FallingLeaves(air);
        EditorSceneManager.MarkSceneDirty(air.gameObject.scene);
    }

    private static void Sunbeam(Transform air, Material material, Vector3 foot, float s, float width, float length)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(piece.GetComponent<Collider>());
        piece.name = "Sunbeam";
        piece.transform.SetParent(air, false);
        Quaternion turn = Quaternion.Euler(0f, 0f, Mathf.Atan2(Sun.x - s, Sun.y) * Mathf.Rad2Deg);
        piece.transform.SetPositionAndRotation(foot + turn * Vector3.up * (length / 2f), turn);
        piece.transform.localScale = new Vector3(width, length, 1f);
        var drawn = piece.GetComponent<MeshRenderer>();
        drawn.sharedMaterial = material;
        drawn.shadowCastingMode = ShadowCastingMode.Off;
        drawn.receiveShadows = false;
    }

    // 드문드문 천천히 떨어지는 잎 (사용자, 2026-12-24). 수와 빠르기는 임시: Inspector의 Particle System에서 바꾼다.
    private static void FallingLeaves(Transform air)
    {
        var leaves = new GameObject("FallingLeaves").AddComponent<ParticleSystem>();
        leaves.transform.SetParent(air, false);
        leaves.transform.position = At(0f, 9f, 3.4f);

        ParticleSystem.MainModule main = leaves.main;
        main.prewarm = true;   // 시작하자마자 이미 떨어지고 있게
        main.duration = 10f;
        main.startLifetime = 9f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.2f);   // TODO(임시)
        main.startRotation3D = true;
        main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 30;

        ParticleSystem.EmissionModule emission = leaves.emission;
        emission.rateOverTime = 1.8f;   // TODO(임시): 화면에 7장쯤 보인다

        ParticleSystem.ShapeModule shape = leaves.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(9f, 0.3f, 4f);

        ParticleSystem.VelocityOverLifetimeModule fall = leaves.velocityOverLifetime;
        fall.enabled = true;
        fall.space = ParticleSystemSimulationSpace.World;
        fall.x = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
        fall.y = new ParticleSystem.MinMaxCurve(-0.38f, -0.28f);   // TODO(임시)
        fall.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ParticleSystem.NoiseModule sway = leaves.noise;   // 좌우로 흔들림
        sway.enabled = true;
        sway.separateAxes = true;
        sway.strengthX = 0.35f;
        sway.strengthY = 0.08f;
        sway.strengthZ = 0.1f;
        sway.frequency = 0.35f;

        ParticleSystem.RotationOverLifetimeModule spin = leaves.rotationOverLifetime;
        spin.enabled = true;
        spin.separateAxes = true;
        spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-0.9f, 0.9f);

        ParticleSystem.SizeOverLifetimeModule size = leaves.sizeOverLifetime;   // 나타나고 사라질 때 툭 끊기지 않게
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.06f, 1f), new Keyframe(0.93f, 1f), new Keyframe(1f, 0f)));

        var drawn = leaves.GetComponent<ParticleSystemRenderer>();
        drawn.renderMode = ParticleSystemRenderMode.Mesh;
        drawn.alignment = ParticleSystemRenderSpace.World;
        drawn.mesh = LeafMesh();
        drawn.sharedMaterial = Mat("LeafFalling", null, new Color(0.62f, 0.80f, 0.27f), 1f);
        drawn.enableGPUInstancing = false;   // Toon Prop은 파티클 인스턴싱을 모른다
        drawn.shadowCastingMode = ShadowCastingMode.Off;
        drawn.receiveShadows = false;
    }

    // 처음 만들 때만 값을 넣는다. 그 뒤에는 Inspector에서 바꾼 값이 남는다.
    private static Material Beam(string name, float inner, float outer, float fade, float round)
    {
        string path = $"{Folder}Materials/M_Forest_{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;
        material = new Material(Shader.Find("Sandwich/Toon Sunbeam"));
        material.SetFloat("_Inner", inner);
        material.SetFloat("_Outer", outer);
        material.SetFloat("_Fade", fade);
        material.SetFloat("_Round", round);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // 길이 1m짜리 잎. 가운데 잎맥에서 접혀 양쪽의 명암이 다르다. 앞뒤가 다 보이게 얇은 두 겹이다.
    private static Mesh LeafMesh()
    {
        const string path = Folder + "Mesh_FallingLeaf.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh != null)
            return mesh;

        var half = new[] { new Vector2(0f, -0.5f), new Vector2(0.17f, -0.3f), new Vector2(0.25f, -0.05f), new Vector2(0.18f, 0.22f), new Vector2(0f, 0.5f) };
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();
        foreach (float up in new[] { 1f, -1f })
            foreach (float side in new[] { 1f, -1f })
            {
                int first = points.Count;
                foreach (Vector2 p in half)
                {
                    points.Add(new Vector3(p.x * side, p.x * 0.45f + up * 0.012f, p.y));
                    // 바깥으로 조금 기울인 법선: 외곽선이 잎 둘레로 밀려난다
                    normals.Add((new Vector3(-0.41f * side, 0.91f, 0f) * up + new Vector3(p.x * side, 0f, p.y)).normalized);
                }
                for (int i = 1; i < half.Length - 1; i++)
                    triangles.AddRange(up * side > 0f ? new[] { first, first + i + 1, first + i } : new[] { first, first + i, first + i + 1 });
            }
        mesh = new Mesh { name = "FallingLeaf", vertices = points.ToArray(), normals = normals.ToArray(), uv = new Vector2[points.Count], triangles = triangles.ToArray() };
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // ---------- 하늘 ----------

    // 마녀에게 다가갈 때만 보인다: 숲 뒤에 세운 하늘 그림 한 장과, 위가 잘린 줄기를 덮는 잎. (사용자, 2026-12-26)
    // 게임 화면은 그대로다: 거기서 보이는 높이의 그림은 카메라의 배경색과 같다. 지어진 숲의 줄기를 보고 씌우니, 숲을 다시 지으면 이것도 다시 짓는다.
    [MenuItem("Sandwich/숲 하늘 짓기")]
    public static void BuildSky()
    {
        GameObject forest = GameObject.Find(RootName);
        if (EditorApplication.isPlaying || forest == null)
        {
            Debug.LogWarning("[숲] Play를 끄고, 숲을 먼저 지은 뒤 실행하세요.");
            return;
        }
        random = new System.Random(31);
        parts = AssetDatabase.LoadAllAssetsAtPath(Folder + "Env_Forest.fbx").OfType<Mesh>().ToDictionary(m => m.name);
        GameObject old = GameObject.Find(SkyName);
        if (old != null)
            Object.DestroyImmediate(old);
        root = new GameObject(SkyName).transform;

        Vector3 middle = At(-2f, 26f, 6.5f);
        MeshRenderer board = Put(Resources.GetBuiltinResource<Mesh>("Quad.fbx"), SkyMaterial(), middle, new Vector3(52f, 13f, 1f), 180f, false);
        board.name = "Sky";
        board.receiveShadows = false;

        foreach (MeshFilter trunk in forest.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("Env_Trunk")))
        {
            string bark = trunk.GetComponent<MeshRenderer>().sharedMaterial.name;   // M_Forest_Bark + 줄 번호
            int row = bark[bark.Length - 1] - '0';
            Vector3[] points = trunk.sharedMesh.vertices.Select(trunk.transform.TransformPoint).ToArray();
            float top = points.Max(p => p.y);
            Vector3[] tip = points.Where(p => p.y > top - 0.15f).ToArray();
            var place = new Vector3(tip.Average(p => p.x), top - (row < 2 ? 0.12f : 0.05f), tip.Average(p => p.z));
            string part = row == 0 ? "Env_Leaves_A" : row == 1 ? "Env_Leaves_B" : "Env_Leaves_Far";
            float size = (row == 0 ? 1.05f : row == 1 ? 0.9f : 0.95f) * Range(0.92f, 1.12f);
            Put(parts[part], Leaf(row), place, Vector3.one * size, Range(0f, 360f), false);
        }
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    // 빛과 상관없이 그림 색 그대로 보인다
    private static Material SkyMaterial()
    {
        Material material = Mat("Sky", "Sky", Color.white, 0f);
        material.SetColor("_LitColor", Color.white);
        material.SetColor("_ShadeColor", Color.white);
        material.SetFloat("_ShadowStrength", 0f);
        return material;
    }

    // ---------- 도구 ----------

    private static float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

    private static Vector3 At(float s, float d, float height) => Eye + new Vector3(-s, height, -d);

    private static float Outline(int row) => row == 0 ? 1.3f : row == 1 ? 0.9f : 0f;   // 먼 숲은 외곽선이 없어야 뒤로 물러나 보인다

    private static Material Leaf(int row) => Mat("Leaf" + row, "Palette", Rows[row].leaf, Outline(row));

    private static MeshRenderer Put(Mesh mesh, Material material, Vector3 position, Vector3 size, float turn, bool shadow = true)
    {
        var piece = new GameObject(mesh.name);
        piece.transform.SetParent(root, false);
        piece.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f));
        piece.transform.localScale = size;
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        var drawn = piece.AddComponent<MeshRenderer>();
        drawn.sharedMaterial = material;
        drawn.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return drawn;
    }

    private static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;

    private static Material Water(Vector3 pond)
    {
        string path = $"{Folder}Materials/M_Forest_Water.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
            AssetDatabase.CreateAsset(material = new Material(Shader.Find("Sandwich/Toon Water")), path);
        material.shader = Shader.Find("Sandwich/Toon Water");
        material.SetVector("_Pond", new Vector4(pond.x, pond.z, PondRadius.x * 0.965f, PondRadius.y * 0.965f));
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Mat(string name, string texture, Color tint, float outline)
    {
        string path = $"{Folder}Materials/M_Forest_{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            if (!AssetDatabase.IsValidFolder(Folder + "Materials"))
                AssetDatabase.CreateFolder(Folder.TrimEnd('/'), "Materials");
            material = new Material(Shader.Find("Sandwich/Toon Prop"));
            AssetDatabase.CreateAsset(material, path);
        }
        if (texture != null)
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}T_Forest_{texture}.png"));
        material.SetColor("_BaseColor", tint);
        bool ground = texture == null || texture == "Dirt";
        // 나무·잎·돌은 햇빛을 환하고 넓게 받는다. 땅은 그대로 둔다 (사용자, 2026-12-24)
        material.SetColor("_LitColor", ground ? new Color(1.2f, 1.15f, 1.08f) : new Color(1.4f, 1.28f, 1.1f));
        material.SetColor("_ShadeColor", ground ? new Color(0.55f, 0.68f, 0.72f) : new Color(0.62f, 0.62f, 0.66f));
        material.SetFloat("_ShadeEdge", ground ? 0.2f : 0.15f);
        material.SetFloat("_ShadeSoft", 0.04f);
        material.SetFloat("_ShadowStrength", ground ? 0f : 0.8f);   // 땅에는 그림자를 드리우지 않는다 (사용자, 2026-12-24)
        material.SetFloat("_OutlineWidth", outline);
        // 잎은 진초록, 나무와 돌은 껍질의 펜 선과 같은 검정
        material.SetColor("_OutlineColor", name.StartsWith("Leaf") ? new Color(0.09f, 0.24f, 0.12f) : new Color(0.11f, 0.075f, 0.055f));
        EditorUtility.SetDirty(material);
        return material;
    }

    private static float Wobble(float angle, float rough) => 1f + rough * (Mathf.Sin(angle * 7f + 1f) * 0.6f + Mathf.Sin(angle * 13f) * 0.4f);

    // 바깥 둘레와 안쪽 둘레 사이를 잇는 띠 (구멍 난 땅, 연못의 흙 벽)
    private static Mesh Band(System.Func<float, Vector3> outer, System.Func<float, Vector3> inner)
    {
        const int Count = 144;
        var points = new Vector3[Count * 2];
        var triangles = new int[Count * 6];
        for (int i = 0; i < Count; i++)
        {
            float angle = i * Mathf.PI * 2f / Count;
            points[i * 2] = outer(angle);
            points[i * 2 + 1] = inner(angle);
            int next = (i + 1) % Count * 2;
            new[] { i * 2 + 1, next, i * 2, i * 2 + 1, next + 1, next }.CopyTo(triangles, i * 6);
        }
        var mesh = new Mesh { name = "Ground", vertices = points, uv = points.Select(p => new Vector2(p.x, p.z) / 4f).ToArray(), triangles = triangles };
        mesh.RecalculateNormals();
        return mesh;
    }

    // 바닥에 까는 타원. 가장자리를 rough만큼 울퉁불퉁하게. 무늬는 4m마다 되풀이된다.
    private static Mesh Blob(float radiusX, float radiusZ, float rough)
    {
        const int Count = 72;
        var points = new Vector3[Count + 1];
        var uv = new Vector2[Count + 1];
        var triangles = new int[Count * 3];
        for (int i = 0; i < Count; i++)
        {
            float angle = i * Mathf.PI * 2f / Count;
            float k = Wobble(angle, rough);
            points[i + 1] = new Vector3(Mathf.Cos(angle) * radiusX * k, 0f, Mathf.Sin(angle) * radiusZ * k);
            uv[i + 1] = new Vector2(points[i + 1].x, points[i + 1].z) / 4f;
            triangles[i * 3 + 1] = (i + 1) % Count + 1;
            triangles[i * 3 + 2] = i + 1;
        }
        var mesh = new Mesh { name = "Ground", vertices = points, uv = uv, triangles = triangles };
        mesh.RecalculateNormals();
        return mesh;
    }
}

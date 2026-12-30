using System;
using UnityEngine;

// 저녁과 밤: 시각을 읽어 하늘빛을 바꾸고, 등불과 창문을 켜고, 마녀 둘레를 밝힌다. 가게와 마을에 하나씩 있다. 보여 주기만 한다.
// (시안 Docs/UI/마을빛_시안.html의 3번 깊은 밤)
public class NightView : MonoBehaviour
{
    [Serializable]
    private struct SkyColor
    {
        [Tooltip("몇 시의 하늘빛인지. 18.5는 18시 30분, 새벽 1시는 25")]
        public float hour;
        public Color color;
    }

    [Serializable]
    private struct Spot
    {
        [Tooltip("빛의 가운데 (이 부품이 붙은 물건에서 잰 자리, m)")]
        public Vector3 at;
        [Min(0.01f)] public float radius;
        [Range(0f, 1f)] public float strength;
        [Tooltip("이 물건이 꺼져 있으면 빛도 없다 (아직 사지 않은 탁자의 촛불). 비워 두면 늘 켜진다")]
        public GameObject source;
    }

    private const int MaxSpots = 16;  // 셰이더(VillageNight)와 같다
    private static readonly int LampsLit = Shader.PropertyToID("_VillageLamps");   // 셰이더(VillageGlow)가 읽는다

    [SerializeField] private ShopDay day;
    [SerializeField] private Camera view;
    [SerializeField] private Transform player;
    [Tooltip("화면 전체에 빛의 색을 곱하는 판")]
    [SerializeField] private Renderer shade;

    [Header("하늘빛")]
    [Tooltip("이른 시각부터. 사이의 시각은 두 색을 섞는다. 하얀색은 낮(그대로)")]
    [SerializeField] private SkyColor[] sky =   // TODO(임시): 시각
    {
        new SkyColor { hour = 17f, color = Color.white },
        new SkyColor { hour = 18.5f, color = new Color32(255, 172, 118, 255) },
        new SkyColor { hour = 20f, color = new Color32(98, 86, 146, 255) },
        new SkyColor { hour = 21.5f, color = new Color32(40, 48, 98, 255) }
    };

    [Header("등불")]
    [Tooltip("켜지기 시작하는 시각과 다 밝아지는 시각")]
    [SerializeField] private Vector2 lampHours = new Vector2(18.5f, 19.75f);   // TODO(임시)
    [SerializeField] private Color lampColor = new Color32(255, 186, 104, 255);
    [Tooltip("바닥에 퍼지는 빛. 마녀의 빛까지 16개를 넘으면 뒤의 것은 그리지 않는다")]
    [SerializeField] private Spot[] lamps = new Spot[0];
    [Tooltip("등불과 창문이 스스로 빛나는 그림들. 색과 세기는 재질에 있다")]
    [SerializeField] private GameObject glows;

    [Header("마녀 둘레의 빛 (등불과 함께 켜진다)")]
    [SerializeField] private Color playerColor = new Color32(210, 190, 190, 255);
    [Tooltip("at은 마녀의 발에서 잰 자리")]
    [SerializeField] private Spot playerSpot = new Spot { at = new Vector3(0f, 0.6f, 0f), radius = 3.5f, strength = 0.6f };

    [Tooltip("위에서 비스듬히 봐서 빛이 세로로 눌린 정도")]
    [SerializeField, Range(0.1f, 1f)] private float flat = 0.74f;

    private readonly Vector4[] spots = new Vector4[MaxSpots];
    private readonly Vector4[] colors = new Vector4[MaxSpots];
    private Material material;
    private int count;

    private void Awake() => material = shade.material;

    private void OnDestroy() => Destroy(material);

    private void LateUpdate()
    {
        float hour = day.MinuteOfDay / 60f;
        Color skyNow = SkyAt(hour);
        float lit = Mathf.InverseLerp(lampHours.x, lampHours.y, hour);
        shade.enabled = skyNow != Color.white;
        glows.SetActive(lit > 0f);
        Shader.SetGlobalFloat(LampsLit, lit);
        if (!shade.enabled)
            return;

        count = 0;
        Add(player.position + playerSpot.at, playerSpot, playerColor, lit);
        foreach (Spot lamp in lamps)
            if (lamp.source == null || lamp.source.activeInHierarchy)
                Add(transform.TransformPoint(lamp.at), lamp, lampColor, lit);
        material.SetVector("_Sky", skyNow);
        material.SetVectorArray("_Spots", spots);
        material.SetVectorArray("_SpotColors", colors);
        material.SetFloat("_SpotCount", count);
    }

    private Color SkyAt(float hour)
    {
        if (hour <= sky[0].hour)
            return sky[0].color;
        for (int i = 1; i < sky.Length; i++)
            if (hour < sky[i].hour)
                return Color.Lerp(sky[i - 1].color, sky[i].color, Mathf.InverseLerp(sky[i - 1].hour, sky[i].hour, hour));
        return sky[sky.Length - 1].color;
    }

    private void Add(Vector3 at, Spot spot, Color color, float lit)
    {
        if (count == MaxSpots)
            return;
        Vector3 center = view.WorldToViewportPoint(at);
        float radius = (view.WorldToViewportPoint(at + view.transform.right * spot.radius).x - center.x) * view.aspect;
        spots[count] = new Vector4(center.x, center.y, radius, flat);
        colors[count] = color * (spot.strength * lit);
        count++;
    }
}

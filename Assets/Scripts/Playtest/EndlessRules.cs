using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 끝없는 배고픔의 선물 (Docs/끝없는_배고픔_초안.md 3장). 지금은 시험용 6개
public enum GiftKind
{
    CarefulHands,      // 꼼꼼한 손
    WhileWarm,         // 식기 전에
    ComboShield,       // 콤보 방패
    ShieldCrack,       // 깨지는 소리
    GrowingAppetite,   // 커지는 입맛
    CliffEdge          // 벼랑 끝
}

// 선물 하나의 레벨마다의 수치. power는 얻는 것, need는 조건이다. 선물마다의 뜻은 EndlessRules의 gifts 설명에 있다.
[Serializable]
public struct GiftLevel
{
    public float power;
    public float need;

    public GiftLevel(float power, float need)
    {
        this.power = power;
        this.need = need;
    }
}

[Serializable]
public class GiftNumbers
{
    [SerializeField] private GiftKind kind;
    [SerializeField] private GiftLevel[] levels = Array.Empty<GiftLevel>();

    public GiftKind Kind => kind;
    public int MaxLevel => levels.Length;
    public GiftLevel At(int level) => levels[level - 1];   // 1레벨부터

    public GiftNumbers(GiftKind kind, params GiftLevel[] levels)
    {
        this.kind = kind;
        this.levels = levels;
    }
}

// 이 레벨부터의 어려움. 다음 단계의 레벨이 되기 전까지 간다.
[Serializable]
public class EndlessStage
{
    [SerializeField, Min(1)] private int fromLevel = 1;
    [SerializeField] private PlaytestRound rule;
    [Tooltip("이 단계가 시작될 때 선물 화면에 알려 줄 말 (GameText의 키). 비우면 알리지 않는다")]
    [SerializeField] private string note = "";

    public int FromLevel => fromLevel;
    public PlaytestRound Rule => rule;
    public string Note => note;

    public EndlessStage(int fromLevel, PlaytestRound rule, string note = "")
    {
        this.fromLevel = fromLevel;
        this.rule = rule;
        this.note = note;
    }
}

// 끝없는 배고픔(시험용)의 규칙표. 게임 중에 안 바뀐다. 칸 수·주문·게이지의 기본은 스토리 모드의 규칙표(PlaytestRules)를 같이 쓴다.
// TODO(임시): 모든 수치. 초당 32점을 치는 사람이 약 8분, 20점이면 약 4분 버티도록 간단히 계산한 값이다.
[CreateAssetMenu(fileName = "EndlessRules", menuName = "Sandwich/Endless Rules")]
public class EndlessRules : ScriptableObject
{
    [Header("모드")]
    [Tooltip("번역표와 기록에 쓰는 이름 (endless 끝없는 배고픔 · sprint 아슬아슬 한 판)")]
    [SerializeField] private string id = "endless";
    [Tooltip("켜면 마녀의 게이지 수치를 스토리와 같이 쓰지 않고 아래의 것을 쓴다")]
    [SerializeField] private bool ownWitch;
    [SerializeField] private WitchHungerNumbers witch = new WitchHungerNumbers();
    [Tooltip("끄면 레벨과 선물이 없다. 고르느라 손이 멈추지 않는다")]
    [SerializeField] private bool givesGifts = true;

    [Header("경험치")]
    [Tooltip("첫 레벨 업에 드는 점수")]
    [SerializeField, Min(1f)] private float firstLevelPoints = 600f;
    [Tooltip("레벨이 오를 때마다 다음 레벨 업에 더 드는 점수")]
    [SerializeField, Min(0f)] private float morePerLevel = 500f;

    [Header("번갈아 나오는 라운드 (첫 바퀴는 이 순서대로, 둘째 바퀴부터 섞는다)")]
    [Tooltip("한 라운드의 시간(초). 다 되면 만들던 샌드위치를 보낸 뒤에 바뀐다. 선물을 고르거나 알림이 뜬 동안은 세지 않는다")]
    [SerializeField, Min(1f)] private float roundSeconds = 60f;      // TODO(임시)
    [Tooltip("라운드의 이름과 쓸 키를 알리는 시간(초). 그동안 게이지가 멈춘다")]
    [SerializeField, Min(0f)] private float announceSeconds = 3f;    // TODO(임시)
    [Tooltip("손을 올리는 라운드: 마지막 키를 누른 뒤 시작할 때까지(초)")]
    [SerializeField, Min(0f)] private float readySeconds = 0.25f;    // TODO(임시)
    [SerializeField] private List<EndlessRound> rounds = new List<EndlessRound>
    {
        new EndlessRound("left", 1, new[] { 2, 0, 2, 0, 0, 4, 2, 2 }, 1f,
            new KeyPicture("Frame", "QWERFVCXZAQ", filled: true),
            new KeyPicture("Snake", "QWERFDSAZXCV"),
            new KeyPicture("Door", "ZAQWERFV", filled: true),
            new KeyPicture("Cup", "QAZXCVFR", filled: true),
            new KeyPicture("Stairs", "ZXSDER"),
            new KeyPicture("Stairs", "QWSDCV"),
            new KeyPicture("Snail", "SDEWQAZXCVFR"),
            new KeyPicture("Zigzag", "QAZXSWEDCVFR"),
            new KeyPicture("Flag", "ZAQWERFDS"),
            new KeyPicture("House", "ZAWEFVCXZ", filled: true)),
        new EndlessRound("right", 7, new[] { 1, 0, 0, 0, 0, 0, 1, 1, 4 },
            new[] { Key.L, Key.Semicolon, Key.Quote, Key.Enter },
            new[] { "QWE", "ASD", "ZXC", "WER", "SDF", "XCV", "RFV", "EDC", "WSX" },
            new[] { "L;'", "';L", "L;", "';", ";;", ";'" }),
        new EndlessRound("full", 8, new[] { 0, 0, 0, 0, 0, 1 }, 1.2f,
            new KeyPicture("Castle", "CDERFGTYHJUIK<MNBVC", filled: true),
            new KeyPicture("Key", "VCXSWERFGHJKL>"),
            new KeyPicture("Boat", "DCVBNMJHYTGFD", filled: true),
            new KeyPicture("Wave", "QAZXCDERTGBNMJU"),
            new KeyPicture("Pyramid", "ZXSDERTGHNM", filled: true),
            new KeyPicture("Snail", "GHJUYTREDCVBNM<"),
            new KeyPicture("Frame", "ERTYUIOL><MNBVCDE", filled: true),
            new KeyPicture("Heart", "GREDVBNJUYG", filled: true),
            new KeyPicture("House", "CDRTYJMNBVC", filled: true))
    };

    [Header("손님")]
    [Tooltip("주문의 종류마다 찾아오는 손님. 맡은 손님이 없는 종류는 아래의 기본 손님이 온다")]
    [SerializeField] private List<OrderGuest> guests = new List<OrderGuest>   // TODO(임시)
    {
        new OrderGuest("painter", 0f, OrderShape.PictureStage),
        new OrderGuest("collector", 1f, 0, 2)
    };
    [Tooltip("위의 손님이 맡지 않은 주문에 오는 손님 (주문의 종류는 비워 둔다)")]
    [SerializeField] private OrderGuest regular = new OrderGuest("regular", 0f);

    [Header("소화력")]
    [Tooltip("시작할 때의 소화력 배수")]
    [SerializeField, Min(0.01f)] private float startDigest = 0.85f;
    [Tooltip("1분마다 더해지는 배수의 몫")]
    [SerializeField, Min(0f)] private float digestPerMinute = 0.35f;

    [Header("레벨마다의 어려움 (레벨이 낮은 것부터)")]
    [Tooltip("새 라운드가 재미있는지 먼저 보려고 벌칙을 꺼 두었다. 벌레는 손님이 데려온다(위의 손님). 전에는 3레벨부터 벌칙 20, 5레벨에 벌레 떼(확률 1), 7레벨부터 벌레 0.3이었다")]
    [SerializeField] private List<EndlessStage> stages = new List<EndlessStage>
    {
        new EndlessStage(1, new PlaytestRound(0, 1f))
    };

    [Header("선물")]
    [Tooltip("한 판에 가질 수 있는 종류의 수")]
    [SerializeField, Min(1)] private int maxKinds = 5;
    [Tooltip("커지는 입맛: 이만큼 콤보가 쌓일 때마다 한 번 커진다")]
    [SerializeField, Min(1)] private int appetiteCombo = 4;
    [Tooltip("CarefulHands: power 안 지우고 별 4개일 때 더하는 배수, need 지웠을 때 빼는 배수\n" +
             "WhileWarm: power 처음에 더하는 배수, need 다 식는 시간(초)\n" +
             "ComboShield: power 최대 개수, need 하나를 얻는 콤보\n" +
             "ShieldCrack: power 방패가 깨질 때 오르는 게이지\n" +
             "GrowingAppetite: power 최대로 더하는 배수, need 한 번에 커지는 배수\n" +
             "CliffEdge: power 더하는 배수, need 게이지가 이보다 낮을 때(0~1)")]
    [SerializeField] private List<GiftNumbers> gifts = new List<GiftNumbers>
    {
        new GiftNumbers(GiftKind.CarefulHands, new GiftLevel(0.5f, 0.2f), new GiftLevel(0.8f, 0.3f), new GiftLevel(1.2f, 0.5f)),
        new GiftNumbers(GiftKind.WhileWarm, new GiftLevel(1f, 12f), new GiftLevel(1.5f, 11f), new GiftLevel(2f, 10f)),
        new GiftNumbers(GiftKind.ComboShield, new GiftLevel(2f, 6f), new GiftLevel(2f, 5f), new GiftLevel(3f, 4f)),
        new GiftNumbers(GiftKind.ShieldCrack, new GiftLevel(120f, 0f), new GiftLevel(180f, 0f), new GiftLevel(250f, 0f)),
        new GiftNumbers(GiftKind.GrowingAppetite, new GiftLevel(0.5f, 0.1f), new GiftLevel(0.8f, 0.14f), new GiftLevel(1.2f, 0.2f)),
        new GiftNumbers(GiftKind.CliffEdge, new GiftLevel(1f, 0.3f), new GiftLevel(1.6f, 0.25f), new GiftLevel(2.5f, 0.2f))
    };

    public string Id => id;
    public WitchHungerNumbers OwnWitch => ownWitch ? witch : null;
    public bool GivesGifts => givesGifts;
    public IReadOnlyList<EndlessRound> Rounds => rounds;
    public float RoundSeconds => roundSeconds;
    public float AnnounceSeconds => announceSeconds;
    public float ReadySeconds => readySeconds;
    public int MaxKinds => maxKinds;
    public int AppetiteCombo => appetiteCombo;
    public IReadOnlyList<GiftNumbers> Gifts => gifts;

    public float PointsAt(int level) => firstLevelPoints + morePerLevel * (level - 1);
    public float DigestAt(float seconds) => startDigest * (1f + digestPerMinute * seconds / 60f);
    public OrderGuest GuestFor(int stage) => guests.Find(guest => guest.Orders(stage)) ?? regular;
    public GiftNumbers Gift(GiftKind kind) => gifts.Find(g => g.Kind == kind);

    public EndlessStage StageAt(int level)
    {
        EndlessStage now = stages[0];
        foreach (EndlessStage stage in stages)
            if (stage.FromLevel <= level)
                now = stage;
        return now;
    }
}

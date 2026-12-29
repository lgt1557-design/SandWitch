using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 끝없는 배고픔에서 번갈아 나오는 라운드 하나: 여는 칸과 나오는 주문. (스테이지 기획서 4장 "새 주문과 라운드 특색")
// 칸 수는 레벨이 아니라 라운드가 정한다. (구현 중 결정 2026-12-29)
[Serializable]
public class EndlessRound
{
    [Tooltip("번역표(GameText)와 기록에 쓰는 이름. round.<이름>.name 과 round.<이름>.text")]
    [SerializeField] private string id = "left";
    [Tooltip("여는 칸 (PlaytestRules의 Levels 번호)")]
    [SerializeField, Min(0)] private int bins = 1;
    [Tooltip("주문의 종류를 몇 개씩 섞어서 한 묶음으로 내는가.\n0 기본 · 1 종류별 순서 · 2 섞인 순서 · 3 추가 재료 · 4 스페셜 · 5 그림 · 6 연타 · 7 Shift · 8 양손")]
    [SerializeField] private int[] ordersByStage = { 2, 0, 2, 0, 0, 4, 2, 2 };   // TODO(임시)
    [Tooltip("이 라운드에서 얻는 점수의 배수. 주문 종류의 배수(PlaytestRules)와 선물의 배수에 곱한다")]
    [SerializeField, Min(0f)] private float scoreRate = 1f;                     // TODO(임시)
    [Tooltip("시작하기 전에 한 번씩 눌러 손을 올리는 키 (검지부터). 비우면 알림이 시간이 지나 사라진다")]
    [SerializeField] private Key[] handKeys = Array.Empty<Key>();
    [Tooltip("양손 주문: 왼손이 이어서 치는 키 묶음들과 오른손의 묶음들. 두 개씩 뽑아 번갈아 낸다")]
    [SerializeField] private string[] leftRuns = Array.Empty<string>();     // TODO(임시)
    [SerializeField] private string[] rightRuns = Array.Empty<string>();    // TODO(임시)
    [Tooltip("그림 주문에 나오는 그림들")]
    [SerializeField] private List<KeyPicture> pictures = new List<KeyPicture>();
    [Tooltip("연타 주문: 많이 넣는 재료의 개수 (최소~최대)")]
    [SerializeField] private Vector2Int burstAmount = new Vector2Int(6, 9);      // TODO(임시)
    [Tooltip("연타 주문의 나머지 재료와 Shift 주문의 재료: 하나의 개수 (최소~최대)")]
    [SerializeField] private Vector2Int smallAmount = new Vector2Int(1, 2);      // TODO(임시)
    [Tooltip("Shift 주문에서 두툼하게 넣지 않는 키. 왼손 새끼손가락이 Shift와 겹친다")]
    [SerializeField] private Key[] noThickKeys = { Key.Q, Key.A, Key.Z };        // TODO(임시)

    public string Id => id;
    public int Bins => bins;
    public float ScoreRate => scoreRate;
    public IReadOnlyList<Key> HandKeys => handKeys;
    public IReadOnlyList<string> LeftRuns => leftRuns;
    public IReadOnlyList<string> RightRuns => rightRuns;
    public IReadOnlyList<int> OrdersByStage => ordersByStage;
    public IReadOnlyList<KeyPicture> Pictures => pictures;
    public Vector2Int BurstAmount => burstAmount;
    public Vector2Int SmallAmount => smallAmount;
    public bool HasThick => ordersByStage.Length > OrderShape.ThickStage && ordersByStage[OrderShape.ThickStage] > 0;
    public bool CanBeThick(Key key) => Array.IndexOf(noThickKeys, key) < 0;

    public EndlessRound(string id, int bins, int[] ordersByStage, float scoreRate, params KeyPicture[] pictures)
    {
        this.id = id;
        this.bins = bins;
        this.ordersByStage = ordersByStage;
        this.scoreRate = scoreRate;
        this.pictures = new List<KeyPicture>(pictures);
    }

    // 양손 라운드
    public EndlessRound(string id, int bins, int[] ordersByStage, Key[] handKeys, string[] leftRuns, string[] rightRuns) : this(id, bins, ordersByStage, 1f)
    {
        this.handKeys = handKeys;
        this.leftRuns = leftRuns;
        this.rightRuns = rightRuns;
    }
}

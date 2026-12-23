using System;
using System.Collections.Generic;
using UnityEngine;

// 팁 한 단계: 기준 시간보다 fasterRatio 이상 빠르면 주문 금액의 percent%. (기획서 4.4 팁)
[Serializable]
public class TipTier
{
    [Range(0f, 1f)] public float fasterRatio;
    [Range(0, 100)] public int percent;
}

// 제조 라인과 판정의 수치. 플레이 테스트로 조정한다. (기획서 4.3 대기열·오븐, 4.4 판정)
// 게임 중에 안 바뀌는 처음 값이다. 업그레이드는 이 값을 읽어 만든 대기열·오븐의 수치를 바꾸는 방식으로 붙인다.
[CreateAssetMenu(fileName = "MakingRules", menuName = "Sandwich/Making Rules")]
public class MakingRules : ScriptableObject
{
    [Header("대기열 한도 (만드는 중인 샌드위치 포함)")]
    [SerializeField, Min(1)] private int meatQueueLimit = 10;
    [SerializeField, Min(1)] private int vegetableQueueLimit = 10;
    [SerializeField, Min(1)] private int packagingQueueLimit = 5;

    [Header("오븐")]
    [SerializeField, Min(1)] private int ovenCapacity = 5;
    [SerializeField, Min(0f)] private float bakeSeconds = 10f;
    [Tooltip("다 구운 뒤 야채 구역이 꽉 차 있을 때 버티는 시간. 넘기면 탄다")]
    [SerializeField, Min(0f)] private float holdSeconds = 5f;

    [Header("작업 자리")]
    [Tooltip("만들다 만 샌드위치가 자리에 남아 있는 시간")]
    [SerializeField, Min(0f)] private float abandonSeconds = 20f;

    [Header("판정 (별 6개 = 정확도 5 + 속도 1)")]
    [Tooltip("키오스크 주문부터 완성까지 이 시간 안이면 속도 별")]
    [SerializeField, Min(1f)] private float speedStarSeconds = 60f;
    [Tooltip("정확도 별이 이 수 이하이면 환불")]
    [SerializeField, Range(0, 5)] private int refundMaxAccuracyStars = 2;
    [Tooltip("원하던 샌드위치나 사이드가 품절이었던 손님의 리뷰에서 깎는 별 (손님 한 명당)")]
    [SerializeField, Range(0, 6)] private int soldOutStarPenalty = 1;
    [Tooltip("빵이 탄 샌드위치의 리뷰에서 깎는 별. 버리지 않고 그대로 판다 (구현 중 결정 2026-12-18)")]
    [SerializeField, Range(0, 6)] private int burntStarPenalty = 3;
    [Tooltip("빠른 단계부터 적는다")]
    [SerializeField] private List<TipTier> tipTiers = new List<TipTier>
    {
        new TipTier { fasterRatio = 0.5f, percent = 20 },
        new TipTier { fasterRatio = 0.25f, percent = 10 },
    };

    [Header("즉각 피드백 (기획서 4.2)")]
    [Tooltip("Great를 이만큼 이어 가면 Perfect")]
    [SerializeField, Min(1)] private int perfectStreak = 10;
    [Tooltip("Great를 이만큼 이어 가면 Marvelous")]
    [SerializeField, Min(1)] private int marvelousStreak = 20;

    [Header("재고")]
    [Tooltip("통에 이만큼 미만 남았을 때만 새 통을 합칠 수 있다")]
    [SerializeField, Min(0)] private int restockThreshold = 10;

    public int MeatQueueLimit => meatQueueLimit;
    public int VegetableQueueLimit => vegetableQueueLimit;
    public int PackagingQueueLimit => packagingQueueLimit;
    public int OvenCapacity => ovenCapacity;
    public float BakeSeconds => bakeSeconds;
    public float HoldSeconds => holdSeconds;
    public float AbandonSeconds => abandonSeconds;
    public float SpeedStarSeconds => speedStarSeconds;
    public int RefundMaxAccuracyStars => refundMaxAccuracyStars;
    public int SoldOutStarPenalty => soldOutStarPenalty;
    public int BurntStarPenalty => burntStarPenalty;
    public int PerfectStreak => perfectStreak;
    public int MarvelousStreak => marvelousStreak;
    public int RestockThreshold => restockThreshold;

    // 걸린 시간에 맞는 팁 비율(%). 해당 없으면 0.
    public int TipPercentFor(float elapsedSeconds)
    {
        foreach (TipTier tier in tipTiers)
            if (elapsedSeconds <= speedStarSeconds * (1f - tier.fasterRatio))
                return tier.percent;
        return 0;
    }
}

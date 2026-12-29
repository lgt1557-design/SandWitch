using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 끝없는 배고픔에서 번갈아 나오는 라운드 하나: 여는 칸과 나오는 주문. (스테이지 기획서 4장 "새 주문과 라운드 특색")
// 칸 수는 레벨이 아니라 라운드가 정한다. (구현 중 결정 2026-12-29)
[Serializable]
public class EndlessRound
{
    [Tooltip("여는 칸 (PlaytestRules의 Levels 번호)")]
    [SerializeField, Min(0)] private int bins = 1;
    [Tooltip("주문의 종류를 몇 개씩 섞어서 한 묶음으로 내는가.\n0 기본 · 1 종류별 순서 · 2 섞인 순서 · 3 추가 재료 · 4 스페셜 · 5 그림 · 6 연타 · 7 Shift")]
    [SerializeField] private int[] ordersByStage = { 2, 0, 2, 0, 0, 4, 2, 2 };   // TODO(임시)
    [Tooltip("그림 주문에 나오는 그림들")]
    [SerializeField] private List<KeyPicture> pictures = new List<KeyPicture>();
    [Tooltip("연타 주문: 많이 넣는 재료의 개수 (최소~최대)")]
    [SerializeField] private Vector2Int burstAmount = new Vector2Int(6, 9);      // TODO(임시)
    [Tooltip("연타 주문의 나머지 재료와 Shift 주문의 재료: 하나의 개수 (최소~최대)")]
    [SerializeField] private Vector2Int smallAmount = new Vector2Int(1, 2);      // TODO(임시)
    [Tooltip("Shift 주문에서 두툼하게 넣지 않는 키. 왼손 새끼손가락이 Shift와 겹친다")]
    [SerializeField] private Key[] noThickKeys = { Key.Q, Key.A, Key.Z };        // TODO(임시)

    public int Bins => bins;
    public IReadOnlyList<int> OrdersByStage => ordersByStage;
    public IReadOnlyList<KeyPicture> Pictures => pictures;
    public Vector2Int BurstAmount => burstAmount;
    public Vector2Int SmallAmount => smallAmount;
    public bool HasThick => ordersByStage.Length > OrderShape.ThickStage && ordersByStage[OrderShape.ThickStage] > 0;
    public bool CanBeThick(Key key) => Array.IndexOf(noThickKeys, key) < 0;

    public EndlessRound(int bins, params KeyPicture[] pictures)
    {
        this.bins = bins;
        this.pictures = new List<KeyPicture>(pictures);
    }
}

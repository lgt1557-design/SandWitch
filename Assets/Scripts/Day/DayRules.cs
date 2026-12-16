using System;
using System.Collections.Generic;
using UnityEngine;

// 하루의 단계. 준비~저녁은 시간이 지나면 넘어가고, 그 뒤는 할 일을 마치면 넘어간다. (기획서 4.0)
public enum DayPhase
{
    Prep,
    Lunch,
    Middle,
    Dinner,
    Closing,      // 남은 주문 처리
    Review,       // 리뷰 일괄 확인
    Order,        // 발주. "발주 완료"나 "발주 없음"을 눌러야 넘어간다
    Settlement,   // 정산
    Night,
    Finished
}

// 시간대 하나: 길이, 게임 안 시각, 손님이 오는 방식.
[Serializable]
public class DayPeriod
{
    public string name;
    public DayPhase phase;
    [Min(1f)] public float seconds = 120f;
    [Tooltip("게임 안 시각 (9.5 = 09:30)")]
    public float clockFrom;
    public float clockTo;
    [Tooltip("시작할 때 한꺼번에 오는 손님")]
    [Min(0)] public int openingCustomers;
    [Tooltip("그 뒤 손님 한 명이 오는 간격(초). 0이면 오지 않는다")]
    [Min(0f)] public float customerInterval;
}

// 하루의 흐름과 손님, 비용. 초기값은 임시이고 프로토타입 이후에 조정한다. (기획서 4.0, 4.3, 4.4)
// 공모전 Day1은 낮을 약 8분으로 줄였다 (구현 중 결정 2026-12-15).
[CreateAssetMenu(fileName = "DayRules", menuName = "Sandwich/Day Rules")]
public class DayRules : ScriptableObject
{
    [Header("시간대 (순서대로)")]
    public List<DayPeriod> periods = new List<DayPeriod>
    {
        new DayPeriod { name = "재료 준비", phase = DayPhase.Prep, clockFrom = 9f, clockTo = 11f },
        new DayPeriod { name = "점심", phase = DayPhase.Lunch, clockFrom = 11f, clockTo = 13f, openingCustomers = 5, customerInterval = 10f },
        new DayPeriod { name = "미들 타임", phase = DayPhase.Middle, clockFrom = 13f, clockTo = 17f, customerInterval = 15f },
        new DayPeriod { name = "저녁", phase = DayPhase.Dinner, clockFrom = 17f, clockTo = 19f, openingCustomers = 5, customerInterval = 10f },
    };

    // 출근부터 영업 끝까지의 게임 안 시간. 인건비 계산에 쓴다 (09:00~19:00 = 10시간).
    public float WorkHours => periods[periods.Count - 1].clockTo - periods[0].clockFrom;

    [Header("손님")]
    [Tooltip("음식을 못 받은 손님이 이만큼 쌓이면 새 손님이 오지 않는다")]
    [Min(1)] public int waitingLimit = 10;
    public List<SandwichRecipe> menu = new List<SandwichRecipe>();
    public SideMenu sides;

    [Header("일일 목표 (기획서 4.15). TODO(임시): 목표값은 플레이 테스트로 조정한다")]
    public List<DailyGoal> goals = new List<DailyGoal>
    {
        new DailyGoal { kind = DailyGoalKind.Stars, target = 40 },
        new DailyGoal { kind = DailyGoalKind.Money, target = 80000 },
        new DailyGoal { kind = DailyGoalKind.FullStars, target = 3 },
    };

    [Header("돈")]
    [Tooltip("1일차 아침의 보유 금액. TODO(임시)")]
    public int startingMoney = 100000;
    [Min(0)] public int electricityCost = 1000;

    [Header("밤")]
    [Tooltip("밤에 불러올 전투 씬 이름 (Build Settings에 있어야 한다)")]
    public string nightScene = "BattleTest";
}

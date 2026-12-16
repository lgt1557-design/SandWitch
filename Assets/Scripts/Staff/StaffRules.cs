using System;
using System.Collections.Generic;
using UnityEngine;

// 재료 하나의 준비량: 백업 냉장고에 갖춰 둘 통의 수. 이보다 적으면 직원이 손질한다. (구현 중 결정 2026-12-16)
[Serializable]
public class PrepTarget
{
    public IngredientData ingredient;
    [Tooltip("재료 준비 시간에 채워 둘 통의 수")]
    [Min(0)] public int opening = 1;
    [Tooltip("영업 중에 할 일이 없을 때 채워 둘 통의 수")]
    [Min(0)] public int business = 1;
}

// 직원 모두에게 같은 업무 수치. 직원마다 다른 것(속도, 정확도)은 StaffData에 있다. (기획서 4.7)
// TODO(임시): 플레이 테스트로 조정한다 (구현 중 결정 2026-12-16).
[CreateAssetMenu(fileName = "StaffRules", menuName = "Sandwich/Staff Rules")]
public class StaffRules : ScriptableObject
{
    [Header("샌드위치 하나를 만드는 시간(초). 속도가 1인 직원 기준")]
    [SerializeField, Min(0f)] private float meatSeconds = 6f;
    [SerializeField, Min(0f)] private float vegetableSeconds = 9f;
    [SerializeField, Min(0f)] private float packagingSeconds = 3f;

    [Header("재료 손질")]
    [Tooltip("재료 하나를 손질하는 시간(초). 속도가 1인 직원 기준")]
    [SerializeField, Min(0f)] private float prepSeconds = 8f;
    [Tooltip("실수했을 때 줄어드는 장 수. 실수할 확률은 직원의 정확도를 따른다")]
    [SerializeField, Min(0)] private int minPrepLoss = 1;
    [SerializeField, Min(0)] private int maxPrepLoss = 3;
    [Tooltip("준비량. 여기 없는 재료는 직원이 미리 손질하지 않는다 (재료가 없어 줄이 멈췄을 때만 한다)")]
    [SerializeField] private List<PrepTarget> prepTargets = new List<PrepTarget>();

    [Header("통 정리")]
    [Tooltip("매장에 이 시간(초)보다 오래 떠 있는 통을 치운다")]
    [SerializeField, Min(0f)] private float tidyAfterSeconds = 30f;

    [Header("움직임")]
    [Tooltip("1초에 걷는 거리(m)")]
    [SerializeField, Min(0.1f)] private float walkSpeed = 7f;

    public float PrepSeconds => prepSeconds;
    public IReadOnlyList<PrepTarget> PrepTargets => prepTargets;
    public float TidyAfterSeconds => tidyAfterSeconds;
    public float WalkSpeed => walkSpeed;

    public int PickPrepLoss() => UnityEngine.Random.Range(minPrepLoss, Mathf.Max(minPrepLoss, maxPrepLoss) + 1);

    public float MakeSecondsOf(ZoneType zone) => zone switch
    {
        ZoneType.Meat => meatSeconds,
        ZoneType.Vegetable => vegetableSeconds,
        _ => packagingSeconds
    };
}

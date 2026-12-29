using System;
using System.Collections.Generic;
using UnityEngine;

// 공격 스킬 하나. hitDistances: 실행 순간 플레이어 기준 어느 거리의 자리를 치는가 (1 = 바로 앞, 광역이면 1과 2).
[Serializable]
public class AttackSkill
{
    public string name = "스킬";
    [Min(0)] public int staminaCost = 20;
    [Min(0)] public int damage = 20;
    [Min(0.05f)] public float seconds = 0.6f;
    [Tooltip("치는 자리. 1 = 앞, 2 = 양옆(두 자리 모두), 3 = 반대편. 여러 개를 넣으면 모두 친다")]
    public int[] hitDistances = { 1 };

    // 키 칸에 보여 줄 치는 자리. 데이터에서 만들어서 구성을 바꿔도 따라온다.
    public string TargetLabel => string.Join("·", Array.ConvertAll(hitDistances,
        d => d switch { 1 => "앞", 2 => "양옆", 3 => "반대편", _ => "?" }));
}

// 플레이어가 설 수 있는 자리 하나에서 본 전장. (밤전투 3장)
[Serializable]
public class PlayerSpot
{
    public string name;
    [Tooltip("이 자리에서 적 자리 1~4까지의 거리")]
    public int[] enemySeatDistances;
    [Tooltip("이동 키를 1번, 2번, 3번 눌렀을 때 가는 자리 번호 (좌, 뒤, 우)")]
    public int[] moveTargets;
}

// 적이 서는 자리 하나. 적은 이웃한 자리로 한 번에 한 칸만 움직인다.
[Serializable]
public class EnemySeat
{
    public int[] neighbors;
}

[Serializable]
public class EnemyPlacement
{
    public EnemyData enemy;
    [Range(0, 3)] public int seat;
}

// 밤 전투 한 판의 규칙과 수치 (밤전투 3장 전장, 7장 시간표). 초기값은 임시, 플레이 테스트로 조정한다.
[CreateAssetMenu(fileName = "BattleRules", menuName = "Battle/Battle Rules")]
public class BattleRules : ScriptableObject
{
    [Header("플레이어")]
    [Min(1)] public int maxHp = 100;
    [Min(1)] public float maxStamina = 100f;
    [Min(0f)] public float staminaPerSecond = 5f;

    [Header("이동")]
    [Min(0)] public int moveCost = 10;
    [Min(0f)] public float moveSeconds = 0.4f;

    // 스킬1은 앞의 한 명을 싸게, 스킬2는 양옆 두 명을 함께. 스킬2는 둘을 맞혀야 스킬1보다 이득이다.
    // (기력 1당 피해: 스킬2 한 명 < 스킬1 < 스킬2 두 명)
    [Header("공격 스킬")]
    public AttackSkill skill1 = new AttackSkill { name = "스킬1", staminaCost = 20, damage = 20, seconds = 0.6f };
    public AttackSkill skill2 = new AttackSkill { name = "스킬2", staminaCost = 35, damage = 30, seconds = 0.8f, hitDistances = new[] { 2 } };   // TODO(임시): 치는 자리와 피해(40 → 30)

    [Header("가드")]
    [Min(0)] public int guardCost = 15;
    [Min(0f)] public float guardSeconds = 2f;
    [Tooltip("가드 한 번이 막는 피해의 합. 이 값 이상 받으면 깨지고, 넘은 만큼은 맞는다")]
    [Min(0)] public int guardAbsorb = 50;

    [Header("회복 (체력 칸)")]
    [Min(0)] public int healCost = 25;
    [Min(0)] public int healAmount = 20;
    [Min(0f)] public float healSeconds = 0.5f;

    [Header("기력 칸")]
    [Tooltip("끄면 패시브 장착 상태(기력 칸을 눌러도 효과 없음). 켜면 긴급 회복 장착")]
    public bool emergencyRecoveryEquipped = false;
    [Min(0)] public int emergencyRecoveryAmount = 50;
    [Min(0)] public int emergencyRecoveryUses = 3;

    [Header("스킬 트리")]
    public SkillTreeRules skillTree = new SkillTreeRules();

    [Header("연출")]
    [Tooltip("피격 연출. 이 시간 동안 모든 게이지가 멈춘다")]
    [Min(0f)] public float hitPauseSeconds = 0.4f;

    [Header("전장: 자리 0 = 시작 위치 앞, 1 = 왼쪽, 2 = 반대편, 3 = 오른쪽")]
    public PlayerSpot[] spots =
    {
        new PlayerSpot { name = "시작", enemySeatDistances = new[] { 1, 2, 3, 2 }, moveTargets = new[] { 1, 2, 3 } },
        new PlayerSpot { name = "왼쪽", enemySeatDistances = new[] { 2, 1, 2, 3 }, moveTargets = new[] { 2, 3, 0 } },
        new PlayerSpot { name = "반대편", enemySeatDistances = new[] { 3, 2, 1, 2 }, moveTargets = new[] { 3, 0, 1 } },
        new PlayerSpot { name = "오른쪽", enemySeatDistances = new[] { 2, 3, 2, 1 }, moveTargets = new[] { 0, 1, 2 } },
    };

    [Tooltip("적 자리마다 이웃한 자리 번호")]
    public EnemySeat[] enemySeats =
    {
        new EnemySeat { neighbors = new[] { 1, 3 } },
        new EnemySeat { neighbors = new[] { 0, 2 } },
        new EnemySeat { neighbors = new[] { 1, 3 } },
        new EnemySeat { neighbors = new[] { 0, 2 } },
    };

    [Header("TODO(임시): 테스트 적 구성과 시작 자리")]
    public List<EnemyPlacement> enemies = new List<EnemyPlacement>();
}

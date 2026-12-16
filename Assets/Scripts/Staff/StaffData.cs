using UnityEngine;

// 직원 한 사람의 이력서. 게임 중에 안 변한다. (기획서 4.7)
// 나중에 휴대폰 직원 뽑기 앱이 이 카드를 보여 주고 고용한다.
[CreateAssetMenu(fileName = "StaffData", menuName = "Sandwich/Staff Data")]
public class StaffData : ScriptableObject
{
    [SerializeField] private string displayName = "직원";
    [Tooltip("1이 기준. 2면 두 배 빨리 만든다")]
    [SerializeField, Min(0.1f)] private float speed = 1f;
    [Tooltip("카테고리(고기, 치즈…) 하나를 주문대로 넣을 확률")]
    [SerializeField, Range(0f, 1f)] private float accuracy = 0.9f;
    [SerializeField, Min(0)] private int hourlyWage = 10000;

    public string DisplayName => displayName;
    public float Speed => speed;
    public float Accuracy => accuracy;
    public int HourlyWage => hourlyWage;
}

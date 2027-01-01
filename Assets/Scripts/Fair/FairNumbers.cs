using System;
using UnityEngine;

// 축제의 점수 대결의 수치. 게임 중에 안 바뀐다.
[Serializable]
public class FairNumbers
{
    [Tooltip("제한 시간(초)")]
    [SerializeField, Min(1f)] private float timeLimit = 90f;               // TODO(임시)
    [Tooltip("상대가 버는 초당 점수: 내 평균의 몇 배인가. 져도 바뀌지 않는다")]
    [SerializeField, Min(0.1f)] private float rivalRate = 1.05f;
    [Tooltip("상대가 샌드위치 하나를 만드는 시간(초). 제한 시간 안에 딱 맞게 끝나도록 조금 늘거나 준다. 점수의 합은 바뀌지 않는다")]
    [SerializeField, Min(1f)] private float sandwichSeconds = 5.7f;        // TODO(임시): 시안의 값
    [Tooltip("막대를 끝까지 미는 점수 차이: 상대의 샌드위치 몇 개어치인가")]
    [SerializeField, Min(0.5f)] private float pushSandwiches = 4f;         // TODO(임시): 시안의 값

    [Header("내 평균 초당 점수")]
    [Tooltip("가게에서 잰 시간이 이보다 짧으면 평균으로 치지 않는다(초)")]
    [SerializeField, Min(1f)] private float minRecordSeconds = 120f;       // TODO(임시)
    [Tooltip("기록이 모자란 사람의 평균 초당 점수")]
    [SerializeField, Min(1f)] private float defaultPace = 22f;             // TODO(임시): 초당 2타쯤. 개발자의 숲 기록은 24~33점

    public float TimeLimit => timeLimit;
    public float RivalRate => rivalRate;
    public float SandwichSeconds => sandwichSeconds;
    public float PushSandwiches => pushSandwiches;
    public float MinRecordSeconds => minRecordSeconds;
    public float DefaultPace => defaultPace;
}

using System;
using System.Linq;
using UnityEngine;

// 화덕 모형의 움직임: 철판 벨트가 돌고 불꽃이 일렁인다. 보여 주기만 하고 굽는 시간은 모른다.
// 철판은 플레이어가 볼 때 오른쪽(고기)에서 왼쪽(야채)으로 가고, 양 끝에서 둥글게 말려 안으로 들어간다. (아트 스타일 가이드 1절)
public class OvenBelt : MonoBehaviour
{
    [Tooltip("벨트가 가는 속도(m/초)")]
    [SerializeField, Min(0f)] private float beltSpeed = 0.3f;
    [Tooltip("불꽃의 높이가 변하는 정도")]
    [SerializeField, Range(0f, 0.5f)] private float flameSwing = 0.16f;
    [Tooltip("불꽃이 1초에 일렁이는 횟수")]
    [SerializeField, Min(0f)] private float flameRate = 0.9f;

    // 벨트 길의 모양. 모형(Docs/Art/모델/만들기/oven.py)과 같은 값이라 모형을 바꾸지 않으면 건드리지 않는다.
    private const float HalfLength = 1f;
    private const float TurnRadius = 0.31f;
    private const float CenterHeight = 0.805f;
    private const float Arc = Mathf.PI * TurnRadius;
    private const float LoopLength = 4f * HalfLength + 2f * Arc;

    private Transform[] slats;
    private Transform[] flames;
    private float travelled;

    private void Awake()
    {
        slats = PartsNamed("Slat_");
        flames = PartsNamed("Flame_");
    }

    private Transform[] PartsNamed(string prefix) =>
        GetComponentsInChildren<Transform>().Where(part => part.name.StartsWith(prefix))
                                            .OrderBy(part => part.name, StringComparer.Ordinal).ToArray();

    private void Update()
    {
        travelled = Mathf.Repeat(travelled + beltSpeed * Time.deltaTime, LoopLength);
        for (int i = 0; i < slats.Length; i++)
            PlaceSlat(slats[i], Mathf.Repeat(i * LoopLength / slats.Length - travelled, LoopLength));

        for (int i = 0; i < flames.Length; i++)
        {
            float wave = Mathf.Sin(2f * Mathf.PI * (Time.time * flameRate + i * 0.37f));
            flames[i].localScale = new Vector3(1f, 1f + flameSwing * wave, 1f);
        }
    }

    // 길 위의 거리 → 자리와 기울기. 위쪽 직선 → 끝의 반원. 나머지 절반은 이것을 반 바퀴 돌린 모양이다.
    private static void PlaceSlat(Transform slat, float along)
    {
        bool back = along >= LoopLength / 2f;
        if (back)
            along -= LoopLength / 2f;

        float x = along - HalfLength, y = TurnRadius, angle = 0f;
        if (along > 2f * HalfLength)
        {
            angle = (along - 2f * HalfLength) / TurnRadius;
            x = HalfLength + Mathf.Sin(angle) * TurnRadius;
            y = Mathf.Cos(angle) * TurnRadius;
        }
        if (back)
            (x, y, angle) = (-x, -y, angle + Mathf.PI);

        slat.SetLocalPositionAndRotation(new Vector3(-x, CenterHeight + y, 0f),   // 모형은 앞에서 볼 때 좌우가 뒤집혀 있다
                                         Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg));
    }
}

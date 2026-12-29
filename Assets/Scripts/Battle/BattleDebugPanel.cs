using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 밸런스 확인용 디버그 도구 (밤전투 8장): 속도 배율, 치트, 게이지 숫자, 적 구성 고르기.
// 출시 빌드에서는 스스로 사라진다. 시간표 값은 플레이 중에 데이터 에셋을 Inspector에서 고치면 바로 적용된다.
[RequireComponent(typeof(RectTransform))]
public class BattleDebugPanel : MonoBehaviour
{
    [SerializeField] private BattleController controller;
    [SerializeField] private BattleRules rules;
    [SerializeField] private BattleView view;
    [Tooltip("적 구성에서 고를 수 있는 적 종류")]
    [SerializeField] private EnemyData[] enemyTypes;

    private static readonly float[] Speeds = { 0.5f, 1f, 2f };
    private static readonly string[] SeatNames = { "앞", "왼쪽", "반대편", "오른쪽" };
    private static readonly Vector2 ButtonSize = new Vector2(270f, 38f);

    private EnemyData[] chosen;   // 자리마다 고른 적. null이면 빈자리
    private int speedIndex = 1;
    private bool invincible;
    private bool infiniteStamina;
    private bool oneHitKill;
    private float nextY;

    private void Awake()
    {
        if (!Debug.isDebugBuild)
        {
            gameObject.SetActive(false);
            return;
        }

        chosen = new EnemyData[SeatNames.Length];
        foreach (EnemyPlacement placement in rules.enemies)
            chosen[placement.seat] = placement.enemy;

        Build();
        controller.BattleStarted += ApplyCheats;
    }

    private void OnDestroy()
    {
        if (controller != null)
            controller.BattleStarted -= ApplyCheats;
    }

    private void Build()
    {
        TempUi.CreateImage(transform, "Back", new Vector2(0f, -248f), new Vector2(300f, 536f), new Color(0.15f, 0.15f, 0.2f, 0.9f));
        AddTitle("디버그 (출시 빌드에는 없음)");

        AddButton(() => $"속도 {Speeds[speedIndex]}배", () =>
        {
            speedIndex = (speedIndex + 1) % Speeds.Length;
            controller.Speed = Speeds[speedIndex];
        });
        AddButton(() => $"게이지 숫자: {OnOff(view.ShowNumbers)}", () => view.ShowNumbers = !view.ShowNumbers);
        AddButton(() => $"무적: {OnOff(invincible)}", () => invincible = !invincible);
        AddButton(() => $"기력 무한: {OnOff(infiniteStamina)}", () => infiniteStamina = !infiniteStamina);
        AddButton(() => $"한 방에 처치: {OnOff(oneHitKill)}", () => oneHitKill = !oneHitKill);

        AddButton(() => $"스킬 포인트 +5 (남음 {controller.Tree?.Points ?? 0})", () => controller.Tree.Earn(5));

        AddTitle("적 구성 (시작 자리)");
        for (int i = 0; i < SeatNames.Length; i++)
        {
            int seat = i;
            AddButton(() => $"{SeatNames[seat]}: {(chosen[seat] != null ? chosen[seat].DisplayName : "없음")}",
                      () => chosen[seat] = NextType(chosen[seat]));
        }
        AddButton(() => "이 구성으로 시작", StartChosen);
    }

    private void AddTitle(string title)
    {
        Text text = TempUi.CreateText(transform, "Title", new Vector2(0f, nextY), ButtonSize, 18, TextAnchor.MiddleCenter);
        text.text = title;
        nextY -= 36f;
    }

    private void AddButton(Func<string> label, Action onClick)
    {
        Text text = null;
        text = TempUi.CreateButton(transform, label(), new Vector2(0f, nextY), ButtonSize, 18, () =>
        {
            onClick();
            ApplyCheats();
            text.text = label();
        });
        nextY -= 42f;
    }

    // 없음 → 근거리 → 원거리 → 방어 → 없음
    private EnemyData NextType(EnemyData current)
    {
        int next = Array.IndexOf(enemyTypes, current) + 1;   // 없음(null)은 -1이라 0번부터 시작한다
        return next < enemyTypes.Length ? enemyTypes[next] : null;
    }

    private void StartChosen()
    {
        var placements = new List<EnemyPlacement>();
        for (int seat = 0; seat < chosen.Length; seat++)
            if (chosen[seat] != null)
                placements.Add(new EnemyPlacement { enemy = chosen[seat], seat = seat });

        if (placements.Count > 0)
            controller.StartBattle(placements);
    }

    private void ApplyCheats()
    {
        controller.Battle.Invincible = invincible;
        controller.Battle.InfiniteStamina = infiniteStamina;
        controller.Battle.OneHitKill = oneHitKill;
    }

    private static string OnOff(bool on) => on ? "켬" : "끔";
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;   // Key

// 조리대. 고기 구역과 야채 구역(통 묶음 2개)을 가진다.
// MonoBehaviour: 씬의 GameObject에 붙여야 하는 스크립트. (Awake, Start, Update 같은 Unity 이벤트를 받음)
public class PrepTable : MonoBehaviour
{
    // 기획서 4.3: 처음에는 Q W E / A S D / Z X C 9칸만 쓴다.
    // static readonly: 모든 조리대가 함께 쓰는, 바뀌지 않는 값.
    private static readonly Key[] StartKeys =
    {
        Key.Q, Key.W, Key.E,
        Key.A, Key.S, Key.D,
        Key.Z, Key.X, Key.C
    };

    // Inspector에서 "어느 키에 어떤 재료"를 적는 한 줄.
    // private 클래스라 밖에서는 못 쓴다. 그래서 안의 필드는 public이어도 괜찮다.
    [Serializable]
    private class TestBinSetup
    {
        public Key key;
        public IngredientData ingredient;
    }

    // [임시] 오픈 전 배치 화면이 생기기 전까지 Inspector로 통을 채운다.
    // 구역은 적지 않는다. 재료의 종류(Zone)로 자동 결정된다.
    [Header("테스트용 통 배치 (오픈 전 배치 화면이 생기면 삭제)")]
    [SerializeField] private List<TestBinSetup> testSetup = new List<TestBinSetup>();

    private readonly Dictionary<ZoneType, IngredientZone> zones = new Dictionary<ZoneType, IngredientZone>();

    // Awake: 씬이 시작될 때 가장 먼저 한 번 실행된다. (다른 스크립트의 Start보다 먼저)
    // 그래서 MakingController.Start()에서 구역을 꺼내 써도 이미 준비되어 있다.
    private void Awake()
    {
        zones[ZoneType.Meat] = new IngredientZone(ZoneType.Meat, StartKeys);
        zones[ZoneType.Vegetable] = new IngredientZone(ZoneType.Vegetable, StartKeys);

        ApplyTestSetup();
    }

    public IngredientZone GetZone(ZoneType type) => zones[type];

    private void ApplyTestSetup()
    {
        foreach (TestBinSetup setup in testSetup)
        {
            if (setup.ingredient == null)
                continue;

            IngredientZone zone = GetZone(setup.ingredient.Zone);

            // 규칙 확인은 구역이 한다. 조리대는 결과만 출력한다.
            if (zone.TryAssign(setup.key, setup.ingredient, out string failReason))
                Debug.Log($"[조리대] {zone.Type} 구역 {setup.key} ← {setup.ingredient.DisplayName} ({setup.ingredient.UnitsPerBin}장)");
            else
                Debug.LogWarning($"[조리대] 배치 실패: {failReason}");
        }
    }
}

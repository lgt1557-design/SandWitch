using System;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Linq;

public class PrepTable : MonoBehaviour
{
    // Inspector에서 "어느 키에 어떤 재료"를 적는 한 줄.
    [Serializable]
    private class TestBinSetup//Inspector 한 줄의 모양
    {
        public Key key;
        public IngredientData ingredient;
    }

    // [임시] 오픈 전 배치 화면이 생기기 전까지 Inspector로 통을 채운다.
    // 구역은 적지 않는다. 재료의 종류(Zone)로 자동 결정된다.
    //Inspector 에서 통 배치 테스트용으로 쓰는 리스트. 오픈 전 배치 화면이 생기면 삭제 예정.
    [Header("테스트용 통 배치 (오픈 전 배치 화면이 생기면 삭제)")]
    [SerializeField] private List<TestBinSetup> testSetup = new List<TestBinSetup>();

    [Tooltip("플레이테스트(기획서 3.3): 모든 통의 재료가 줄지 않는다")]
    [SerializeField] private bool infiniteBins;

    private readonly Dictionary<ZoneType, IngredientZone> zones = new Dictionary<ZoneType, IngredientZone>();

    // Awake: 씬이 시작될 때 가장 먼저 한 번 실행된다. (다른 스크립트의 Start보다 먼저)
    // 그래서 MakingController.Start()에서 구역을 꺼내 써도 이미 준비되어 있다.
    // 처음 여는 9칸은 타이핑 공통 틀의 배치도(TypingKeyLayout)를 따른다.
    private void Awake()
    {
        zones[ZoneType.Meat] = new IngredientZone(ZoneType.Meat, TypingKeyLayout.StartKeys, infiniteBins);
        zones[ZoneType.Vegetable] = new IngredientZone(ZoneType.Vegetable, TypingKeyLayout.StartKeys, infiniteBins);
        zones[ZoneType.Packaging] = new IngredientZone(ZoneType.Packaging, TypingKeyLayout.StartKeys, infiniteBins);

        ApplyTestSetup();
    }

    public IngredientZone GetZone(ZoneType type) => zones[type];

    // TODO(임시): 매장과 발주가 없는 MakingTest 씬용. 모든 통을 새 통(가득)으로 되돌린다.
    public void RefillAllForTest()
    {
        foreach (IngredientZone zone in zones.Values)
            foreach (IngredientBin bin in zone.Bins)
                bin.Assign(bin.Ingredient);
    }

    // 플레이테스트(기획서 3.3): 구역의 칸을 재료 수만큼만 열고, openKeys의 순서대로 재료를 담는다.
    public void ApplyLayout(ZoneType zoneType, IReadOnlyList<IngredientData> ingredients, IReadOnlyList<Key> openKeys)
    {
        IngredientZone zone = GetZone(zoneType);
        List<Key> keys = openKeys.Take(ingredients.Count).ToList();
        zone.SetKeys(keys);
        foreach (IngredientBin bin in zone.Bins)
            bin.Assign(null);   // 같은 재료를 두 통에 못 넣으므로 먼저 비운다

        for (int i = 0; i < keys.Count; i++)
            if (!zone.TryAssign(keys[i], ingredients[i], out string failReason))
                Debug.LogWarning($"[조리대] 배치 실패: {failReason}");
    }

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

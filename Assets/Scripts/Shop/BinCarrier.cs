using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 통을 나르는 손 (플레이어). 백업 냉장고에서 R로 통을 들고, 재료의 구역에 도착하면 조리대 통에 저절로 합쳐진다. (기획서 4.3 재고와 보충)
// 통을 든 채 다른 구역에 들어가면 그 자리에 떨어뜨린다. 떠 있는 통은 R로 다시 든다.
// 통을 꺼내고 합치고 되돌려 놓는 함수는 직원(CarryJob)도 함께 쓴다.
// 양은 StockRoom(백업 냉장고)과 IngredientBin(조리대 통)이 가진다. 여기서는 옮기기만 한다.
public class BinCarrier : MonoBehaviour
{
    [SerializeField] private ShopController shop;
    [SerializeField] private PrepController prep;
    [SerializeField] private PrepTable prepTable;
    [SerializeField] private MakingLine line;
    [SerializeField] private StaffManager staff;
    [SerializeField] private Transform player;
    [SerializeField] private Transform viewCamera;
    [SerializeField] private CarryBin binPrefab;

    [Header("들기")]
    [Tooltip("플레이어 기준으로 통을 드는 위치")]
    [SerializeField] private Vector3 holdOffset = new Vector3(0f, 1.6f, 1.1f);
    [Tooltip("이 거리 안에 떠 있는 통을 R로 들 수 있다")]
    [SerializeField, Min(0.1f)] private float pickUpRadius = 2f;
    [Tooltip("안내 글자가 보이는 시간(초)")]
    [SerializeField, Min(0f)] private float messageSeconds = 2.5f;

    private readonly List<CarryBin> floating = new List<CarryBin>();   // 떨어뜨려 매장에 떠 있는 통

    private InputAction carryAction;
    private string message = "";
    private float messageUntil;
    private bool toldTooFull;   // 같은 구역 앞에 서 있는 동안 "아직 못 넣는다"를 한 번만 알린다

    public CarryBin Held { get; private set; }
    public string Message => Time.time < messageUntil ? message : "";

    private int Threshold => line.Rules.RestockThreshold;
    private bool IsWalking => shop.enabled && shop.CurrentZone == null;
    private bool IsAtFridge => shop.NearZone != null && shop.NearZone.Kind == ShopZoneKind.Prep;

    private void Awake()
    {
        carryAction = new InputAction("ShopCarryBin", InputActionType.Button, "<Keyboard>/r");
        carryAction.performed += _ => OnCarry();
        shop.ZoneEntered += OnZoneEntered;
    }

    private void OnEnable() => carryAction.Enable();
    private void OnDisable() => carryAction.Disable();

    private void OnDestroy()
    {
        carryAction.Dispose();
        if (shop != null)
            shop.ZoneEntered -= OnZoneEntered;
    }

    private void Update()
    {
        foreach (CarryBin bin in floating)
            bin.ShowLabel(IsWalking);

        if (Held == null || !IsWalking || !IsHomeOf(Held, shop.NearZone))
        {
            toldTooFull = false;
            return;
        }

        if (!TryPutHeldOnTable() && !toldTooFull)
        {
            toldTooFull = true;
            Say($"{Held.Ingredient.DisplayName}이(가) 아직 {Threshold}장 이상 남아 합칠 수 없습니다. 백업 냉장고에 되돌려 놓으세요.");
        }
    }

    // R로 지금 할 수 있는 일이나 들고 있는 통을 가져갈 곳. 없으면 빈 글. 화면이 안내로 쓴다.
    public string ActionHint()
    {
        if (!IsWalking)
            return "";
        if (Held != null)
            return IsAtFridge
                ? $"R: {Held.Ingredient.DisplayName} 통 되돌려 놓기"
                : $"{Held.Ingredient.DisplayName} 통 → {line.QueueOf(Held.Ingredient.Zone).Name}";

        CarryBin near = FindNearFloating();
        if (near != null)
            return $"R: {near.Ingredient.DisplayName} 통 들기";
        if (!IsAtFridge)
            return "";
        return TryFindNeeded(out IngredientBin needed, out string reason)
            ? $"R: {needed.Ingredient.DisplayName} 통 꺼내기 (조리대에 {needed.Remaining}장)"
            : reason;
    }

    // 조리대에서 보충할 수 있을 만큼 줄어든 통. 적게 남은 것부터.
    public List<IngredientBin> FindLowBins()
    {
        var low = new List<IngredientBin>();
        foreach (ZoneType zone in new[] { ZoneType.Meat, ZoneType.Vegetable })   // 사이드는 손질하지 않아 백업 통이 없다
            foreach (IngredientBin bin in prepTable.GetZone(zone).Bins)
                if (bin.CanRestock(Threshold))
                    low.Add(bin);
        low.Sort((a, b) => a.Remaining.CompareTo(b.Remaining));
        return low;
    }

    // ---------- 직원과 함께 쓰는 통 다루기 ----------

    public IReadOnlyList<CarryBin> Floating => floating;

    public CarryBin FindFloating(IngredientData ingredient) => floating.Find(bin => bin.Ingredient == ingredient);

    // 조리대에 새 통을 합칠 수 있을 만큼 줄었는가.
    public bool IsLowOnTable(IngredientData ingredient) =>
        prepTable.GetZone(ingredient.Zone).TryGetBinOf(ingredient, out IngredientBin bin) && bin.CanRestock(Threshold);

    // 백업 냉장고에서 통 하나를 꺼낸다. 없으면 null.
    public CarryBin TakeFromFridge(IngredientData ingredient)
    {
        if (!prep.Stock.TryTakeBackup(ingredient, out int units))
            return null;
        CarryBin bin = Instantiate(binPrefab);
        bin.Fill(ingredient, units, viewCamera);
        return bin;
    }

    // 떠 있는 통을 집는다. 누가 먼저 가져갔으면 false.
    public bool TryPickUp(CarryBin bin) => floating.Remove(bin);

    // 조리대 통에 합친다. 아직 많이 남아 있으면 합치지 못한다.
    public bool TryPutOnTable(CarryBin bin)
    {
        if (!prepTable.GetZone(bin.Ingredient.Zone).TryGetBinOf(bin.Ingredient, out IngredientBin target) ||
            !target.TryRestock(bin.Units, Threshold))
            return false;

        prep.Stock.ReleaseTaken();
        Destroy(bin.gameObject);
        return true;
    }

    public void PutBack(CarryBin bin)
    {
        prep.Stock.ReturnBackup(bin.Ingredient, bin.Units);
        Destroy(bin.gameObject);
    }

    // ---------- 플레이어 ----------

    // 냉장고 밖에 나와 있는(플레이어가 들고 있거나 떠 있는) 이 재료의 장 수.
    public int UnitsOutside(IngredientData ingredient)
    {
        int units = Held != null && Held.Ingredient == ingredient ? Held.Units : 0;
        foreach (CarryBin bin in floating)
            if (bin.Ingredient == ingredient)
                units += bin.Units;
        return units;
    }

    private void OnCarry()
    {
        if (!IsWalking)
            return;

        if (Held != null)
        {
            if (IsAtFridge)
                PutBackHeld();
            return;
        }

        CarryBin near = FindNearFloating();
        if (near != null)
        {
            TryPickUp(near);
            Hold(near);
        }
        else if (IsAtFridge && TryFindNeeded(out IngredientBin needed, out _))   // 안 되는 이유는 ActionHint가 이미 보여 주고 있다
        {
            Hold(TakeFromFridge(needed.Ingredient));
        }
    }

    // 무엇을 가져올지는 고르지 않는다. 조리대에 가장 적게 남은 재료를 자동으로 고른다. (구현 중 결정 2026-12-15)
    // 직원이 가져오는 중인 재료는 뒤로 미룬다. 그것밖에 없으면 겹쳐도 막지 않는다. (구현 중 결정 2026-12-16)
    private bool TryFindNeeded(out IngredientBin needed, out string reason)
    {
        needed = null;
        List<IngredientBin> low = FindLowBins();
        if (low.Count == 0)
        {
            reason = $"보충할 재료가 없습니다 ({Threshold}장 미만일 때 보충)";
            return false;
        }

        List<IngredientBin> ready = low.FindAll(bin => prep.Stock.BackupOf(bin.Ingredient) > 0 && !IsFloating(bin.Ingredient));
        if (ready.Count > 0)
        {
            needed = ready.Find(bin => !staff.IsFetching(bin.Ingredient)) ?? ready[0];
            reason = "";
            return true;
        }

        IngredientData lowest = low[0].Ingredient;
        if (staff.IsFetching(lowest))
            reason = $"{lowest.DisplayName} 통은 직원이 가져오는 중입니다";
        else if (IsFloating(lowest))
            reason = $"{lowest.DisplayName} 통이 이미 밖에 나와 있습니다";
        else
            reason = $"{lowest.DisplayName}이(가) 부족하지만 백업 냉장고에 없습니다. 손질해 주세요";
        return false;
    }

    private void Hold(CarryBin bin)
    {
        Held = bin;
        bin.ShowLabel(true);
        bin.transform.SetParent(player, false);
        bin.transform.SetLocalPositionAndRotation(holdOffset, Quaternion.identity);
    }

    private void PutBackHeld()
    {
        Say($"{Held.Ingredient.DisplayName} 통을 백업 냉장고에 되돌려 놓았습니다.");
        PutBack(Held);
        Held = null;
    }

    // 조리대에 도착했을 때 확인한다. 합치지 못하면 계속 들고 있는다.
    private bool TryPutHeldOnTable()
    {
        IngredientData ingredient = Held.Ingredient;
        if (!TryPutOnTable(Held))
            return false;

        Held = null;
        prepTable.GetZone(ingredient.Zone).TryGetBinOf(ingredient, out IngredientBin bin);
        Say($"{ingredient.DisplayName} 보충! {bin.Remaining}장");
        return true;
    }

    private void OnZoneEntered(ShopZone zone)
    {
        if (Held == null || (IsHomeOf(Held, zone) && TryPutHeldOnTable()))
            return;

        // 바닥에 닿지 않고 그 자리에 떠 있는다 (게임적 허용)
        Held.transform.SetParent(null, true);
        Held.DroppedAt = Time.time;
        floating.Add(Held);
        Held = null;
    }

    private static bool IsHomeOf(CarryBin bin, ShopZone zone) =>
        zone != null && zone.Kind != ShopZoneKind.Prep && ShopController.MakingZoneOf(zone.Kind) == bin.Ingredient.Zone;

    private bool IsFloating(IngredientData ingredient) => floating.Exists(bin => bin.Ingredient == ingredient);

    private CarryBin FindNearFloating()
    {
        CarryBin nearest = null;
        float nearestDistance = pickUpRadius;
        foreach (CarryBin bin in floating)
        {
            Vector3 offset = bin.transform.position - player.position;
            offset.y = 0f;
            if (offset.magnitude > nearestDistance)
                continue;
            nearest = bin;
            nearestDistance = offset.magnitude;
        }
        return nearest;
    }

    private void Say(string text)
    {
        message = text;
        messageUntil = Time.time + messageSeconds;
    }
}

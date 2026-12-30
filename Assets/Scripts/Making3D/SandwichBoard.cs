using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 조리대 위 도마 하나에 맡은 샌드위치를 3D로 보여 준다. 보여 주기만 한다. (기획서 4.2 도마 위 재료 표시)
// 한 조리대에 세 자리: 가운데는 플레이어, 양옆은 직원 (구현 중 결정 2026-12-17).
//  - 고기 구역: 맡으면 빵이 가운데 나타난다.
//  - 야채 구역: 화덕 출구에서 그 샌드위치가 날아와 도마 위에서 90도 돌며 원래 크기로 돌아온다.
//  - 플레이어: 재료 키 → 종류마다 다른 높이에 가만히 떠 있음, Backspace → 맨 뒤가 사라짐. 작업 자리의 Sandwich를 매 프레임 읽어 맞춘다.
//    Enter → 빵과 재료가 옆으로 비키고 → 쌓이고(야채 구역은 위 빵이 덮임) → 90도 돌며 작아져 다음 곳(화덕 입구, 포장대)으로 날아간다.
//  - 직원: 플레이어는 직원이 무엇을 만드는지 모르므로 실제 재료 대신 기본 레시피의 재료가 일하는 만큼 하나씩 떠오른다.
//    다 만들면 그 자리에서 쌓이고(비키지 않는다: 옆 도마와 겹치지 않게) 다음 곳으로 날아간다.
public class SandwichBoard : MonoBehaviour
{
    private enum Worker { Player, Staff }

    [SerializeField] private SandwichLook look;
    [SerializeField] private ZoneType zone;
    [SerializeField] private Worker worker = Worker.Player;
    [Tooltip("플레이어 도마: 조리하는 손")]
    [SerializeField] private MakingController maker;
    [Tooltip("직원 도마: 직원 목록")]
    [SerializeField] private StaffManager staff;
    [Tooltip("직원 도마: 몇 번째 직원의 도마인가 (0부터)")]
    [SerializeField, Min(0)] private int staffIndex;
    [Tooltip("직원 도마: 만드는 모습에 쓰는 기본 레시피 (실제 재료와 상관없이 보이기만 한다)")]
    [SerializeField] private SandwichRecipe staffLookRecipe;
    [Tooltip("플레이어 도마: Enter 뒤 빵과 재료가 비키는 방향과 거리(이 물체 기준, m). 다음 칸이 있는 쪽")]
    [SerializeField] private Vector3 sendOffset = new Vector3(0.7f, 0f, 0f);
    [Tooltip("화덕. 고기 구역은 입구로 보내고, 야채 구역은 출구에서 받는다")]
    [SerializeField] private OvenSandwichView oven;
    [Tooltip("야채 구역: 다 만든 샌드위치가 날아가는 곳 (포장대)")]
    [SerializeField] private Transform packTarget;
    [Tooltip("고기 구역: 야채 도마가 같은 자리에 겹쳐 있다. 화덕으로 날리지 않고 그 자리에서 쌓은 채 넘긴다")]
    [SerializeField] private bool handOverInPlace;
    [Tooltip("그 자리에서 넘길 때 야채 도마가 받기를 기다리는 시간(초). 지나면 사라진다")]
    [SerializeField, Min(0f)] private float handOverSeconds = 0.5f;
    [Tooltip("야채 구역: 비키거나 날리지 않고, 제자리에서 덮은 다음 비키는 방향과 거리만큼 미끄러져 나간다 (가게)")]
    [SerializeField] private bool leaveInPlace;
    [Tooltip("고기 구역: 같은 자리의 이 도마에서 다 만든 것이 나갈 때까지 새 빵을 놓지 않는다. 비워 두면 바로 놓는다")]
    [SerializeField] private SandwichBoard waitFor;
    [Tooltip("기다리는 동안 다음 재료를 치면 나가던 것이 이만큼 빨라지고 새 빵이 바로 놓인다")]
    [SerializeField, Min(1f)] private float hurryRate = 5f;   // TODO(임시)

    // 플레이어 도마: 다음에 보낼 샌드위치 하나에만 쓰고 비운다.
    public Vector3? SendTo { get; set; }        // packTarget 대신 날아갈 곳 (4라운드: 경주하는 동물, 튜토리얼: 화면 밖)
    public bool SlideOut { get; set; }         // 날리지 않고 조리대 위를 미끄러뜨려 보낸다 (튜토리얼)
    public System.Action<SandwichModel> TookOff { get; set; }     // 날아가기 시작할 때 부른다
    public System.Action<SandwichModel> Delivered { get; set; }   // 다 날아갔을 때 부른다. 받은 쪽이 맡지 않으면(Holder) 모형은 사라진다
    public HerbSauceLook.Sauce Sauce { get; set; } // 덮기 전에 뿌릴 약초 소스 (4라운드)

    private Sandwich shown;
    private SandwichModel model;
    private SandwichModel leaving;   // 제자리에서 덮이는 중인 것. 나가기 시작하면 null
    private readonly List<IngredientData> staffPieces = new List<IngredientData>();   // 기본 레시피의 이 구역 재료, 쌓는 순서
    private readonly Dictionary<IngredientData, int> staffAmounts = new Dictionary<IngredientData, int>();
    private readonly List<IngredientData> staffShown = new List<IngredientData>();

    private void Start()
    {
        if (worker != Worker.Staff || staffLookRecipe == null)
            return;
        foreach (KeyValuePair<IngredientData, int> pair in staffLookRecipe.BuildRequiredAmounts()
                     .Where(pair => pair.Key.Zone == zone)
                     .OrderBy(pair => look.Find(pair.Key)?.height ?? 0f))
        {
            staffAmounts[pair.Key] = pair.Value;
            for (int i = 0; i < pair.Value; i++)
                staffPieces.Add(pair.Key);
        }
    }

    private void Update()
    {
        Sandwich current = Station()?.Current;
        if (current != shown && !MustWait(current))
            Swap(current);
        if (model == null || shown == null)
            return;

        if (worker == Worker.Player)
        {
            model.SyncFloating(shown.Floating);
            return;
        }

        // 직원: 일한 만큼 기본 재료가 하나씩 떠오른다. 다 만들어 두고 못 보낸 것은 모두 떠 있다.
        StaffMember member = Member();
        float progress = member != null && member.Job is MakeJob job && job.Zone == zone ? job.Progress : 1f;
        int count = Mathf.Min(staffPieces.Count, Mathf.FloorToInt(progress * (staffPieces.Count + 1)));
        if (count == staffShown.Count)
            return;   // 새로 떠오를 재료가 없다
        staffShown.Clear();
        for (int i = 0; i < count; i++)
            staffShown.Add(staffPieces[i]);
        model.SyncFloating(staffShown);
    }

    // 앞의 것이 같은 자리에서 덮이고 있다. 플레이어가 치기 시작했으면 기다리지 않고 앞의 것을 서두르게 한다.
    private bool MustWait(Sandwich next)
    {
        if (waitFor == null || next == null || model != null)
            return false;
        waitFor.Update();   // 막 완성한 것을 아직 보내지 않았으면 먼저 보내게 한다 (Update 순서는 정해져 있지 않다)
        if (waitFor.leaving == null)
            return false;
        if (next.Floating.Count == 0)
            return true;
        waitFor.leaving.Hurry(waitFor.hurryRate);
        waitFor.leaving = null;
        return false;
    }

    private MakingStation Station()
    {
        if (worker == Worker.Player)
            return maker.StationOf(zone);
        StaffMember member = Member();
        return member != null ? member.StationOf(zone) : null;
    }

    private StaffMember Member() =>
        staff != null && staffIndex < staff.Members.Count ? staff.Members[staffIndex] : null;

    private void Swap(Sandwich next)
    {
        if (model != null)
            SendOff();

        shown = next;
        staffShown.Clear();
        model = null;
        if (next == null)
            return;

        model = zone == ZoneType.Vegetable ? SandwichModel.For(next) : null;
        if (model != null && model.Holder is SandwichBoard before && before != this)
            before.Update();   // 앞 도마가 아직 내려놓지 않았으면 먼저 쌓게 한다 (Update 순서는 정해져 있지 않다)
        if (model == null)
        {
            model = SandwichModel.Create(look, transform, next);
            model.ShowStacked(next.Confirmed);
            if (zone == ZoneType.Vegetable)
            {
                // 화덕에서 나온 지 오래되어 모형이 없으면 화덕 출구에서 새로 만들어 날려 보낸다
                model.SetToast(1f, next.IsBurnt ? 1f : 0f);
                if (!leaveInPlace)
                {
                    model.transform.SetPositionAndRotation(oven.ExitPosition, oven.BeltRotation);
                    model.transform.localScale = Vector3.one * look.TravelScale;
                }
            }
        }
        model.Holder = this;

        if (zone == ZoneType.Vegetable)
            model.Arrive(transform);
        else
            model.Pop();
    }

    private void SendOff()
    {
        bool submitted = shown.Makers.ContainsKey(zone);   // 확정했으면 이 구역을 만든 사람이 적혀 있다
        if (!submitted)
        {
            model.Vanish();
            return;
        }

        if (handOverInPlace)
        {
            model.Land(shown.Confirmed, close: false);
            model.Release(handOverSeconds);
            return;
        }

        bool meat = zone == ZoneType.Meat;
        bool player = worker == Worker.Player;
        Vector3 target = meat ? oven.EntryPosition : packTarget.position;
        if (model.Holder == (Object)this)
            model.Holder = null;   // 고기 구역: 화덕이 받아 간다 (화덕이 이번 프레임에 먼저 받았으면 그대로 둔다)
        Vector3 slide = transform.TransformVector(sendOffset);
        if (leaveInPlace)
        {
            target = model.transform.position + slide;
            slide = Vector3.zero;
            leaving = model;
            SlideOut = true;
            TookOff = gone => leaving = leaving == gone ? null : leaving;
        }
        target = SendTo ?? target;
        System.Action<SandwichModel> delivered = Delivered;
        System.Action<SandwichModel> tookOff = TookOff;
        bool slideOut = SlideOut;
        SendTo = null;
        SlideOut = false;
        Delivered = null;
        TookOff = null;
        model.Sauce = Sauce;
        Sauce = null;
        model.Send(player ? slide : Vector3.zero,
                   player ? shown.Confirmed : staffAmounts,
                   close: !meat, target, delivered, slideOut, tookOff);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 자리가 다루는 재료. 고기와 야채의 구분은 규칙표(LunchLevel)의 두 목록을 그대로 쓴다
public enum DeskZones { Both, MeatOnly, VegetableOnly }

// 왼쪽에 재료 판이 나오는 자리(도마, 재료 상점)의 공통 부분. 도마는 다가가 서면, 상점은 E를 누르면 나온다. 조리대에서 치는 그 키로 재료를 고른다. Enter는 고기와 야채를 뒤집고, 상점에서는 담은 것을 산다.
// 같은 일을 하는 자리가 여럿이면 서로를 안다(others). 다른 코드는 그중 하나만 이어 두고 Group, Here, For로 나머지를 찾는다.
// 고른 재료로 무엇을 하는지는 CuttingBoard와 IngredientMarket이 정한다. 보이는 것은 StockDeskView가 맡는다.
public abstract class StockDesk : MonoBehaviour
{
    [SerializeField] protected LunchRun run;
    [SerializeField] protected ShopDay day;
    [SerializeField] private TypingInput typingInput;
    [SerializeField] protected PlayerMover player;
    [Tooltip("이 자리가 다루는 재료. Both면 Enter로 고기와 야채를 뒤집는다")]
    [SerializeField] private DeskZones zones = DeskZones.Both;
    [Tooltip("같은 일을 나눠 맡는 다른 자리(고기 도마와 야채 도마). 하나뿐이면 비워 둔다. 메뉴 \"재료 준비를 씬에 넣기\"가 서로 이어 준다")]
    [SerializeField] private StockDesk[] others = new StockDesk[0];
    [Tooltip("이만큼 다가오면 이 자리에 선 것이다(m)")]
    [SerializeField, Min(0.1f)] private float enterRadius = 0.8f;   // TODO(임시)
    [Tooltip("이만큼 멀어지면 판이 들어간다(m)")]
    [SerializeField, Min(0.1f)] private float leaveRadius = 1.1f;   // TODO(임시)

    private StockDesk[] group;
    private ZoneType flipped = ZoneType.Meat;   // Both일 때 보고 있는 쪽

    public bool IsHere { get; private set; }   // 주인공이 이 자리에 서 있다
    public virtual bool IsOpen => IsHere;      // 재료 판이 나와 있다
    public bool CanFlip => zones == DeskZones.Both;
    public ZoneType Zone => CanFlip ? flipped : zones == DeskZones.MeatOnly ? ZoneType.Meat : ZoneType.Vegetable;
    public StockDesk[] Group => group ??= others.Prepend(this).Where(desk => desk != null).Distinct().ToArray();   // 나와, 일을 나눠 맡는 자리 모두
    public StockDesk Here => Group.FirstOrDefault(desk => desk.IsHere);                                            // 그중 주인공이 선 자리. 없으면 null
    public LunchStock Stock => day.Progress.Stock;
    public IReadOnlyList<Key> Keys => run.Rules.Level.Keys;
    public IEnumerable<IngredientData> Items => ItemsOf(Zone).Where(run.Open.Has);   // 아직 안 나온 재료는 뺀다

    // 이 키의 재료. 키의 자리는 재료가 새로 나와도 바뀌지 않는다. 빈 자리거나 아직 안 나왔으면 null
    public IngredientData ItemAt(Key key)
    {
        IReadOnlyList<IngredientData> all = ItemsOf(Zone);
        int index = Keys.ToList().IndexOf(key);
        return index >= 0 && index < all.Count && run.Open.Has(all[index]) ? all[index] : null;
    }

    protected virtual bool IsBusy => false;   // 재료 키를 듣지 않는다

    public event Action<IngredientData> Accepted;          // 고른 일이 되었다
    public event Action<IngredientData, string> Refused;   // 안 되었다. 재료(없으면 null)와 이유의 번역표 이름

    protected virtual void Start()
    {
        typingInput.KeyPressed += OnKey;
        typingInput.EnterPressed += OnEnter;
        typingInput.BackspacePressed += OnBackspace;
    }

    protected virtual void OnDestroy()
    {
        if (typingInput == null)
            return;
        typingInput.KeyPressed -= OnKey;
        typingInput.EnterPressed -= OnEnter;
        typingInput.BackspacePressed -= OnBackspace;
    }

    protected virtual void Update()
    {
        float distance = player.DistanceTo(transform.position);
        IsHere = run.IsWorking && !run.AtCounter && distance <= (IsHere ? leaveRadius : enterRadius)
              && Group.All(desk => desk == this || !desk.IsHere);   // 두 자리가 가까워도 키는 한 자리만 듣는다
    }

    // 이런 재료를 다루는 자리. 주인공이 선 자리가 먼저다
    public StockDesk For(Func<IngredientData, bool> wanted)
    {
        StockDesk here = Here;
        return here != null && here.AllItems.Any(wanted) ? here : Group.FirstOrDefault(desk => desk.AllItems.Any(wanted)) ?? this;
    }

    protected abstract void Pick(IngredientData item);
    protected virtual bool TakesKey(Key key) => false;   // 참이면 재료를 고르는 키가 아니라 이 자리가 따로 쓴 키다 (섞기)

    private IReadOnlyList<IngredientData> ItemsOf(ZoneType zone) => zone == ZoneType.Meat ? run.Rules.Level.MeatBins : run.Rules.Level.VegetableBins;
    protected IEnumerable<IngredientData> AllItems => CanFlip ? ItemsOf(ZoneType.Meat).Concat(ItemsOf(ZoneType.Vegetable)).Where(run.Open.Has) : Items;   // 이 자리가 다루는 것 모두
    protected void Accept(IngredientData item) => Accepted?.Invoke(item);
    protected void Refuse(IngredientData item, string reason) => Refused?.Invoke(item, reason);

    private void OnKey(Key key)
    {
        if (!IsHere || TakesKey(key) || IsBusy)
            return;
        IngredientData item = ItemAt(key);
        if (item != null)
            Pick(item);
    }

    protected virtual void OnBackspace() { }

    protected virtual void OnEnter()
    {
        if (IsHere && !IsBusy && CanFlip)
            flipped = flipped == ZoneType.Meat ? ZoneType.Vegetable : ZoneType.Meat;
    }
}

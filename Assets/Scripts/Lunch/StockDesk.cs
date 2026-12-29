using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 다가가 서면 왼쪽에 재료 판이 나오는 자리(도마, 재료 상점)의 공통 부분. 조리대에서 치는 그 키로 재료를 고르고, Enter로 고기와 야채를 뒤집는다.
// 고른 재료로 무엇을 하는지는 CuttingBoard와 IngredientMarket이 정한다. 보이는 것은 StockDeskView가 맡는다.
public abstract class StockDesk : MonoBehaviour
{
    [SerializeField] protected LunchRun run;
    [SerializeField] protected ShopDay day;
    [SerializeField] private TypingInput typingInput;
    [SerializeField] protected PlayerMover player;
    [Tooltip("이만큼 다가오면 판이 나온다(m)")]
    [SerializeField, Min(0.1f)] private float enterRadius = 0.8f;   // TODO(임시)
    [Tooltip("이만큼 멀어지면 판이 들어간다(m)")]
    [SerializeField, Min(0.1f)] private float leaveRadius = 1.1f;   // TODO(임시)

    public bool IsHere { get; private set; }   // 주인공이 이 자리에 서 있다
    public ZoneType Zone { get; private set; } = ZoneType.Meat;
    public LunchStock Stock => day.Progress.Stock;
    public IReadOnlyList<Key> Keys => run.Rules.Level.Keys;
    public IReadOnlyList<IngredientData> Items => ItemsOf(Zone);
    protected virtual bool IsBusy => false;   // 키를 듣지 않는다

    public event Action<IngredientData> Accepted;          // 고른 일이 되었다
    public event Action<IngredientData, string> Refused;   // 안 되었다. 재료(없으면 null)와 이유의 번역표 이름

    protected virtual void Start()
    {
        typingInput.KeyPressed += OnKey;
        typingInput.EnterPressed += OnEnter;
    }

    protected virtual void OnDestroy()
    {
        if (typingInput == null)
            return;
        typingInput.KeyPressed -= OnKey;
        typingInput.EnterPressed -= OnEnter;
    }

    protected virtual void Update()
    {
        float distance = Vector3.ProjectOnPlane(transform.position - player.transform.position, Vector3.up).magnitude;
        IsHere = run.IsWorking && !run.AtCounter && distance <= (IsHere ? leaveRadius : enterRadius);
    }

    protected abstract void Pick(IngredientData item);

    protected IReadOnlyList<IngredientData> ItemsOf(ZoneType zone) => zone == ZoneType.Meat ? run.Rules.Level.MeatBins : run.Rules.Level.VegetableBins;
    protected IEnumerable<IngredientData> AllItems => ItemsOf(ZoneType.Meat).Concat(ItemsOf(ZoneType.Vegetable));
    protected void Accept(IngredientData item) => Accepted?.Invoke(item);
    protected void Refuse(IngredientData item, string reason) => Refused?.Invoke(item, reason);

    private void OnKey(Key key)
    {
        if (!IsHere || IsBusy)
            return;
        int index = Keys.ToList().IndexOf(key);
        if (index >= 0 && index < Items.Count)
            Pick(Items[index]);
    }

    private void OnEnter()
    {
        if (IsHere && !IsBusy)
            Zone = Zone == ZoneType.Meat ? ZoneType.Vegetable : ZoneType.Meat;
    }
}

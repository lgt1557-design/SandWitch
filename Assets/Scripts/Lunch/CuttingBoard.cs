using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 도마: 덩어리 하나를 썰면 시간이 걸려 여러 장이 되고, 저절로 조리대에 들어간다. 써는 동안 주인공은 다른 일을 못 한다. (Docs/가게_초안.md 7장)
// 키 하나는 그 재료 하나, Space는 이 도마가 다루는 것 가운데 모자란 것을 적은 것부터 모두. 여러 개를 써는 중에 방향키를 누르면 지금 것까지만 썬다.
public class CuttingBoard : StockDesk
{
    [Tooltip("썰기를 시작하면 주인공이 손질대 쪽(이 자리의 파란 축)으로 돌아서는 빠르기(도/초)")]
    [SerializeField, Min(0f)] private float turnSpeed = 720f;   // TODO(임시)

    private readonly Queue<IngredientData> waiting = new Queue<IngredientData>();
    private float sliced;   // 지금 덩어리를 썬 시간(초)

    public IngredientData Current { get; private set; }   // 썰고 있는 재료. 없으면 null
    public float Progress => Current != null ? Mathf.Clamp01(sliced / run.Rules.SliceSeconds) : 0f;
    public CuttingBoard Cutter => Group.OfType<CuttingBoard>().FirstOrDefault(desk => desk.Current != null);   // 나눠 맡은 도마 가운데 지금 썰고 있는 도마. 없으면 null
    public IReadOnlyCollection<IngredientData> Waiting => waiting;
    public bool IsLow(IngredientData item) => Stock.SlicesOf(item) <= run.Rules.LowSlices;
    protected override bool IsBusy => run.HandsBusy;   // 다른 도마에서 썰고 있어도 듣지 않는다

    protected override void Update()
    {
        base.Update();
        Keyboard keyboard = Keyboard.current;
        if (Current != null)
            Slice(keyboard);
        else if (IsHere && !IsBusy && keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            SliceAllLow();
    }

    protected override void Pick(IngredientData item)
    {
        if (Stock.ChunksOf(item) == 0)
        {
            Refuse(item, "prep.no_chunk");
            return;
        }
        waiting.Enqueue(item);
        Next();
    }

    private void SliceAllLow()
    {
        List<IngredientData> low = AllItems.Where(IsLow).ToList();
        foreach (IngredientData item in low.Where(item => Stock.ChunksOf(item) > 0).OrderBy(Stock.SlicesOf))
            waiting.Enqueue(item);
        if (waiting.Count == 0)
            Refuse(null, low.Count > 0 ? "prep.no_chunk" : "prep.enough");
        else
            Next();
    }

    private void Slice(Keyboard keyboard)
    {
        if (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame
                              || keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame))
            waiting.Clear();
        if (!run.IsWorking)   // 썰다가 영업이 끝났다. 덩어리는 그대로 남는다
        {
            waiting.Clear();
            Next();
            return;
        }
        // 써는 동안에는 걷지 않으므로 방향키와 부딪치지 않는다
        player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation, transform.rotation, turnSpeed * Time.deltaTime);
        sliced += Time.deltaTime;
        if (sliced < run.Rules.SliceSeconds)
            return;
        IngredientData done = Current;
        Stock.TrySlice(done, run.Rules.SlicesPerChunk);
        Next();
        Accept(done);
    }

    private void Next()
    {
        Current = waiting.Count > 0 ? waiting.Dequeue() : null;
        sliced = 0f;
        run.HandsBusy = Current != null;
    }
}

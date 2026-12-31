using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 도마: 덩어리 하나를 썰면 시간이 걸려 여러 장이 되고, 저절로 조리대에 들어간다. 써는 동안 주인공은 다른 일을 못 한다. (Docs/가게_초안.md 7장)
// 섞어 만드는 재료(에그마요)는 썬 뒤에 끊기지 않고 섞기로 이어진다. 소스(허니머스터드)는 썰지 않고 바로 섞는다. 여섯 키를 둥글게 치면 빨라지고, 치지 않아도 끝난다.
// 키 하나는 그 재료 하나, Space는 이 도마가 다루는 것 가운데 모자란 것을 적은 것부터 모두. 여러 개를 써는 중에 방향키를 누르면 지금 것까지만 한다.
public class CuttingBoard : StockDesk
{
    [Tooltip("썰기를 시작하면 주인공이 손질대 쪽(이 자리의 파란 축)으로 돌아서는 빠르기(도/초)")]
    [SerializeField, Min(0f)] private float turnSpeed = 720f;   // TODO(임시)

    [Header("섞기 (두 손질대에 같은 값을 적는다)")]
    [Tooltip("치지 않아도 이만큼 지나면 다 섞인다(초)")]
    [SerializeField, Min(0.1f)] private float mixSeconds = 6f;   // 사용자가 정함(2026-12-30)
    [Tooltip("시간이 흐르지 않아도 이만큼 치면 다 섞인다. 여섯 번이 한 바퀴")]
    [SerializeField, Min(1)] private int mixStrokes = 18;        // 사용자가 정함(2026-12-30)
    [Tooltip("마지막으로 저은 뒤 이만큼은 젓는 여섯 키로 재료를 고르지 않는다(초). 다 섞인 줄 모르고 치던 손이 다른 재료를 썰지 않게")]
    [SerializeField, Min(0f)] private float quietSeconds = 0.6f;   // TODO(임시)

    // 젓는 차례. 실제 키보드에서 S를 둘러싼 육각형이다 (사용자가 정함, 2026-12-30)
    private static readonly Key[] Ring = { Key.W, Key.E, Key.D, Key.X, Key.Z, Key.A };

    private readonly Queue<IngredientData> waiting = new Queue<IngredientData>();
    private Dictionary<IngredientData, int> held;   // 지금 재료에 섞으려고 맡아 둔 것. 그사이 들어온 주문이 쓰지 못한다. 섞지 않는 재료면 null
    private float worked;       // 지금 하는 일(썰기나 섞기)을 한 만큼. 1이면 끝
    private float quietUntil;

    public IngredientData Current { get; private set; }   // 손질하고 있는 재료. 없으면 null
    public bool IsMixing { get; private set; }            // 다 썰고 섞는 중
    public int Strokes { get; private set; }              // 이번에 맞게 저은 횟수
    public Key NextStroke => Ring[Strokes % Ring.Length];   // 섞는 중에 칠 키
    public float Progress => Current != null ? Mathf.Clamp01(worked) : 0f;   // 썰기와 섞기가 따로 0에서 1까지
    public CuttingBoard Cutter => Group.OfType<CuttingBoard>().FirstOrDefault(desk => desk.Current != null);   // 나눠 맡은 도마 가운데 지금 손질하고 있는 도마. 없으면 null
    public IReadOnlyCollection<IngredientData> Waiting => waiting;
    public bool IsLow(IngredientData item) => Stock.SlicesOf(item) <= run.Rules.LowSlices;
    public static bool IsStroke(Key key) => Array.IndexOf(Ring, key) >= 0;
    protected override bool IsBusy => run.HandsBusy;   // 다른 도마에서 썰고 있어도 듣지 않는다

    protected override void Update()
    {
        if (Time.timeScale == 0f)   // 일시정지. 하던 손질은 그대로 두고 키만 듣지 않는다
            return;
        base.Update();
        Keyboard keyboard = Keyboard.current;
        if (Current != null)
            Work(keyboard);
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

    // 젓는 키. 틀린 키는 아무 일도 없다
    protected override bool TakesKey(Key key)
    {
        if (!IsStroke(key) || !IsMixing && Time.time >= quietUntil)
            return false;
        quietUntil = Time.time + quietSeconds;
        if (IsMixing && key == NextStroke)
        {
            Strokes++;
            worked += 1f / mixStrokes;
        }
        return true;
    }

    private void SliceAllLow()
    {
        List<IngredientData> low = AllItems.Where(IsLow).ToList();
        // 섞는 재료는 나중에. 먼저 담은 마요네즈를 바로 쓸 수 있다
        foreach (IngredientData item in low.Where(item => Stock.ChunksOf(item) > 0).OrderBy(item => item.NeedsMix).ThenBy(Stock.SlicesOf))
            waiting.Enqueue(item);
        if (waiting.Count == 0)
            Refuse(null, low.Count > 0 ? "prep.no_chunk" : "prep.enough");
        else
            Next();
    }

    private void Work(Keyboard keyboard)
    {
        if (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame
                              || keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame))
            waiting.Clear();
        if (!run.IsWorking)   // 하다가 영업이 끝났다. 덩어리와 섞을 재료는 그대로 남는다
        {
            waiting.Clear();
            if (held != null)
                Stock.Release(held);
            Next();
            return;
        }
        // 써는 동안에는 걷지 않으므로 방향키와 부딪치지 않는다
        player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation, transform.rotation, turnSpeed * Time.deltaTime);
        worked += Time.deltaTime * (1f + run.SkillOf(ShopSkill.Prep)) / (IsMixing ? mixSeconds : run.Rules.SliceSeconds);
        if (worked < 1f)
            return;
        if (held != null && !IsMixing)
            StartMixing();
        else
            Finish();
    }

    private void StartMixing()
    {
        IsMixing = true;
        worked = 0f;
        Strokes = 0;
    }

    private void Finish()
    {
        IngredientData done = Current;
        if (held != null)
            Stock.Use(held);
        Stock.TrySlice(done, run.Rules.SlicesPerChunk + Mathf.RoundToInt(run.SkillOf(ShopSkill.ExtraSlices)));
        Next();
        Accept(done);
    }

    // 다음 재료를 시작한다. 섞을 것이 모자란 재료는 알리고 건너뛴다. 주문에 맡긴 것은 모자란 것으로 본다
    private void Next()
    {
        Current = null;
        held = null;
        IsMixing = false;
        worked = 0f;
        while (Current == null && waiting.Count > 0)
        {
            IngredientData item = waiting.Dequeue();
            if (!Stock.HasMixFor(item))
                Refuse(item, "prep.no_mix");
            else
                Current = item;
        }
        run.HandsBusy = Current != null;
        if (Current == null || !Current.NeedsMix)
            return;
        held = new Dictionary<IngredientData, int> { [Current.MixWith] = Current.MixAmount };
        Stock.Hold(held);
        if (Current.IsPoured)
            StartMixing();
    }
}

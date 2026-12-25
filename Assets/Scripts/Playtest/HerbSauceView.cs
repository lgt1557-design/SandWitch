using UnityEngine;
using UnityEngine.InputSystem;

// 4라운드의 약초를 소스로 보여 준다. 보여 주기만 한다. 어느 약초가 켜져 있고 누가 먹는지는 PlaytestRun이 정한다. (스테이지 기획서 3장)
//  - 경주하는 라운드에는 두 조리대의 [ ] 칸을 열어 소스를 담아 둔다. 약초 키를 누르면 그 통이 눌린다
//  - 샌드위치를 완성하면 그때 켜 둔 약초의 소스를 뿌리라고 야채 도마에 알려 준다
public class HerbSauceView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private HerbSauceLook look;
    [Tooltip("[ ] 칸에 소스를 담을 조리대 (고기, 야채)")]
    [SerializeField] private CounterKeyGrid[] counters;
    [Tooltip("소스를 뿌릴 도마 (야채 조리대)")]
    [SerializeField] private SandwichBoard board;

    private bool open;
    private int served;

    private void Start()
    {
        run.Changed += PourOnServed;
        run.HerbPressed += Press;
    }

    private void OnDestroy()
    {
        run.Changed -= PourOnServed;
        run.HerbPressed -= Press;
    }

    private void Update()
    {
        bool racing = run.Race != null && run.Witch != null;
        if (racing == open)
            return;
        open = racing;
        foreach (CounterKeyGrid counter in counters)
            foreach (HerbSauceLook.Sauce sauce in look.Sauces)
                if (open)
                    counter.OpenExtra(KeyOf(sauce.herb), sauce.herb.ToString(), sauce.bin);
                else
                    counter.CloseExtra(KeyOf(sauce.herb));
    }

    private void Press(Herb herb)
    {
        foreach (CounterKeyGrid counter in counters)
            counter.PressExtra(KeyOf(herb));
    }

    // 완성한 바로 그 순간의 약초여야 맞다. 도마는 다음 Update에 샌드위치를 덮어 보낸다.
    private void PourOnServed()
    {
        if (run.Served == served)
            return;
        served = run.Served;
        if (served > 0 && run.Race != null)
            board.Sauce = look.Find(run.Herb);
    }

    private static Key KeyOf(Herb herb) => herb == Herb.Sleepy ? PlaytestRun.SleepyKey : PlaytestRun.ZippyKey;
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 마을의 직원 알림판. 앞에서 E로 채용창을 열고 Esc나 E로 닫고, 방향키로 고르고, Tab이나 마우스로 탭을 바꾸고, Space로 고용하거나 내보낸다. (Docs/직원_계획.md 5장)
// 마을은 나가 있을 때만 켜지므로 ItemShop처럼 마을 밖(Shop 아래)에 두고 자리만 맞춘다. 돈, 자리, 저장은 ShopDay가 맡고 여기는 무엇을 골랐는지만 안다. 토비가 첫 직원을 소개하기 전에는 열리지 않는다 (ShopDay.StaffIsOpen).
public class HiringBoard : MonoBehaviour, IEscWindow
{
    public const int Columns = 2;   // 한 줄에 두 사람. 하는 일마다 한 줄이고 차례는 ShopJob과 같다
    public static readonly ShopJob[] Rows = { ShopJob.Server, ShopJob.Cook };

    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private PlayerMover player;
    [Tooltip("이만큼 다가오면 E로 열 수 있다(m). 알림판의 가운데에서 잰다")]
    [SerializeField, Min(0.1f)] private float radius = 1.7f;               // TODO(임시)
    [Tooltip("내보내기는 이만큼 지난 뒤의 두 번째 Space만 듣는다(초). 실수로 두 번 눌러 내보내지 않게")]
    [SerializeField, Min(0f)] private float fireDelay = 0.4f;             // TODO(임시)

    private float askedAt;

    public bool IsHere { get; private set; }            // 주인공이 이 앞에 서 있다
    public bool IsOpen { get; private set; }            // 채용창을 열었다. 그동안 주인공은 걷지 않는다
    public bool ShowsWorkers { get; private set; }      // 일하는 직원의 탭. 아니면 오늘의 지원자
    public int Selected { get; private set; }           // 고른 칸
    public bool AsksToFire { get; private set; }        // 내보낼지 한 번 더 묻는 중
    public string NoticeId { get; private set; } = "";  // 방금 한 일의 알림(번역표 이름). 떠 있는 동안의 첫 Space는 이것만 지운다
    public string NoticeName { get; private set; } = "";
    public ShopWorker Picked => Cells[Selected];   // 빈칸이면 null

    // 보고 있는 탭의 칸 모두. 윗줄부터 왼쪽에서 오른쪽으로, 빈칸은 null. 오늘까지인 직원의 자리에 새 사람을 뽑았으면 새 사람이 보인다
    public IReadOnlyList<ShopWorker> Cells
    {
        get
        {
            ShopStaff staff = day.Progress.Staff;
            var cells = new ShopWorker[Rows.Length * Columns];
            for (int row = 0; row < Rows.Length; row++)
            {
                int column = 0;
                IEnumerable<ShopWorker> people = ShowsWorkers ? staff.Seats(Rows[row], day.StaffSlotsOf(Rows[row])).Select(seat => seat.worker)
                                                              : staff.Applicants.Where(worker => worker.Job == Rows[row]);
                foreach (ShopWorker worker in people.Take(Columns))
                    cells[row * Columns + column++] = worker;
            }
            return cells;
        }
    }

    public event Action Hired;
    public event Action Refused;   // 지금은 고용하거나 내보낼 수 없다

    private void Update()
    {
        if (Time.timeScale == 0f)   // 일시정지. 열린 창은 그대로 두고 키만 듣지 않는다
            return;
        IsHere = day.StaffIsOpen && run.IsWorking && !run.AtCounter && (IsOpen || !player.Held) && player.DistanceTo(transform.position) <= radius;
        Keyboard keyboard = Keyboard.current;
        if (!IsHere)
            Close();
        else if (keyboard == null)
            return;
        else if (keyboard.eKey.wasPressedThisFrame)
        {
            if (IsOpen)
                Close();
            else
                Open();
        }
        else if (IsOpen)
            Listen(keyboard);
    }

    private void Listen(Keyboard keyboard)
    {
        if (keyboard.tabKey.wasPressedThisFrame && !keyboard.altKey.isPressed)   // Alt+Tab은 창을 바꾸는 키다
            ShowTab(!ShowsWorkers);
        else if (keyboard.leftArrowKey.wasPressedThisFrame)
            Move(-1, 0);
        else if (keyboard.rightArrowKey.wasPressedThisFrame)
            Move(1, 0);
        else if (keyboard.upArrowKey.wasPressedThisFrame)
            Move(0, -1);
        else if (keyboard.downArrowKey.wasPressedThisFrame)
            Move(0, 1);
        else if (keyboard.spaceKey.wasPressedThisFrame)
            Act();
    }

    private void Open()
    {
        IsOpen = player.Held = true;
        ShowTab(day.Progress.Staff.Count > 0);
    }

    public void Close()
    {
        if (!IsOpen)
            return;
        IsOpen = player.Held = false;
    }

    // 마우스로 탭을 눌렀다. 보고 있는 탭이면 그대로 둔다
    public void ClickTab(bool workers)
    {
        if (IsOpen && Time.timeScale > 0f && workers != ShowsWorkers)
            ShowTab(workers);
    }

    private void ShowTab(bool workers)
    {
        ShowsWorkers = workers;
        Forget();
        PickSomeone();
    }

    // 사람이 있는 칸만 고른다. 줄을 옮길 때 바로 위아래가 비었으면 그 줄의 옆 칸으로 간다
    private void Move(int right, int down)
    {
        Forget();
        int column = Selected % Columns + right, row = Selected / Columns + down;
        if (column < 0 || column >= Columns || row < 0 || row >= Rows.Length)
            return;
        IReadOnlyList<ShopWorker> cells = Cells;
        int cell = row * Columns + column;
        if (cells[cell] == null && down != 0)
            cell = Enumerable.Range(row * Columns, Columns).FirstOrDefault(other => cells[other] != null);
        if (cells[cell] != null)
            Selected = cell;
    }

    private void PickSomeone() => Selected = Mathf.Max(0, Cells.ToList().FindIndex(worker => worker != null));

    private void Forget()
    {
        AsksToFire = false;
        NoticeId = "";
    }

    private void Act()
    {
        if (NoticeId != "")
        {
            Forget();   // 알림을 읽는 동안의 Space로 다음 사람을 뽑지 않게
            return;
        }
        ShopWorker worker = Picked;
        if (worker == null)
            return;
        if (!ShowsWorkers)
        {
            if (day.TryHire(worker))
            {
                Tell("shop.staff.hired.tomorrow", worker);
                Hired?.Invoke();
            }
            else
                Refused?.Invoke();
        }
        else if (day.Progress.Staff.IsLeaving(worker))
            Refused?.Invoke();
        else if (!AsksToFire)
        {
            AsksToFire = true;
            askedAt = Time.time;
        }
        else if (Time.time >= askedAt + fireDelay && day.TryFire(worker))
            Tell(day.Progress.Staff.IsLeaving(worker) ? "shop.staff.leaving" : "shop.staff.fired", worker);
    }

    private void Tell(string id, ShopWorker worker)
    {
        AsksToFire = false;
        NoticeId = id;
        NoticeName = worker.Name;
        PickSomeone();
    }
}

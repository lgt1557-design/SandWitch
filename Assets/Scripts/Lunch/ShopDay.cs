using System;
using System.IO;
using UnityEngine;

// 가게의 하루: 영업이 끝나면 번 돈을 가게의 돈에 더해 저장하고, Enter를 누르면 다음 날을 연다.
// 영업 안의 일은 LunchRun이, 돈과 날짜는 ShopProgress가, 파일은 ShopSaveFile이 맡는다.
[DefaultExecutionOrder(20)]   // LunchRun이 첫날을 연 뒤에 듣는다
public class ShopDay : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private TypingInput typingInput;
    [SerializeField, Min(0)] private int startingMoney = 0;
    [Tooltip("영업이 끝난 뒤 이만큼은 Enter를 듣지 않는다. 마지막 샌드위치를 내던 손이 정산을 넘기지 않게")]
    [SerializeField, Min(0f)] private float settleSeconds = 3.6f;   // TODO(임시)

    private ShopSaveFile file;
    private bool canSave = true;
    private float readyAt;

    public ShopProgress Progress { get; private set; }
    public int ShownDay { get; private set; }       // 지금 영업 중이거나 정산 중인 날
    public bool IsSettling { get; private set; }
    public bool CanGoOn => IsSettling && Time.time >= readyAt;
    public bool SaveFailed { get; private set; }
    public string LoadNotice { get; private set; } = "";   // 저장을 읽다가 알릴 일의 번역표 이름. 없으면 빈 글

    private void Awake()
    {
        file = new ShopSaveFile(Path.Combine(Application.persistentDataPath, "Shop"));
        try
        {
            Progress = file.Load(out bool damaged);
            if (damaged)
                LoadNotice = Progress != null ? "shop.save.restored" : "shop.save.broken";
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // 다른 프로그램이 잡고 있을 뿐 깨진 것이 아니다. 멀쩡한 저장을 덮어쓰지 않게 이번에는 저장하지 않는다.
            Debug.LogWarning($"[가게] 저장을 열지 못함: {e.Message}");
            canSave = false;
            LoadNotice = "shop.save.locked";
        }
        Progress ??= new ShopProgress(startingMoney);
        ShownDay = Progress.Day;
    }

    private void Start()
    {
        run.Closed += Settle;
        typingInput.EnterPressed += OnEnter;
    }

    private void OnDestroy()
    {
        if (run != null)
            run.Closed -= Settle;
        if (typingInput != null)
            typingInput.EnterPressed -= OnEnter;
    }

    private void Settle()
    {
        Progress.FinishDay(run.Ledger.Earned);
        IsSettling = true;
        readyAt = Time.time + settleSeconds;
        Save();
    }

    private void OnEnter()
    {
        if (!CanGoOn)
            return;
        IsSettling = false;
        LoadNotice = "";
        ShownDay = Progress.Day;
        run.OpenShop();
    }

    private void Save()
    {
        string error = "";
        SaveFailed = !canSave || !file.TrySave(Progress, out error);
        if (SaveFailed)
            Debug.LogWarning($"[가게] 저장하지 못함: {error}");
    }
}

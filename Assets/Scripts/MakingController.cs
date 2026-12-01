using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;            // InputAction
using UnityEngine.InputSystem.Controls;   // KeyControl

// 제조 단계. 기획서 4.3 "제조 단계 (순서 고정)"
// 순서가 고정이고 단계가 4개뿐이라 enum + switch로 충분하다.
// (단계마다 클래스를 만드는 State 패턴은 단계가 많아지거나 단계별 로직이 커질 때 고려)
public enum MakingStep
{
    ChooseBread,     // 1. 빵 고르기 (←→ + Enter)
    MeatZone,        // 2. 고기·치즈 넣기 → Enter
    Toasting,        // 3. 토스팅 (Space로 단축)
    VegetableZone,   // 4. 야채·소스 넣기 → Enter → 완성 판정
    Done             // 완성(판정 표시) 또는 시작 실패. Enter로 다음 주문
}

// 제조 모드의 입력을 받아 단계를 진행한다.
// 규칙 계산은 직접 하지 않고 Sandwich(재료·예약)와 SandwichJudge(판정)에 맡긴다.
// → 이 스크립트는 "어떤 키를 누르면 누구에게 무엇을 시킬지"만 안다.
public class MakingController : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private PrepTable prepTable;

    [Header("테스트용 (손님·주문 시스템이 생기면 교체)")]
    [SerializeField] private SandwichRecipe testOrder;
    [SerializeField] private List<BreadData> breads = new List<BreadData>();

    [Header("토스팅 (기획서 v0.21)")]
    [SerializeField] private float toastSeconds = 10f;        // 기본 10초
    [SerializeField] private float toastSkipPerPress = 1f;    // 스페이스 한 번에 1초 단축

    // 화면(UI)이 읽어 갈 정보. 바꾸는 건 이 스크립트만.
    public MakingStep Step { get; private set; } = MakingStep.Done;
    public Sandwich Current { get; private set; }
    public IReadOnlyList<BreadData> Breads => breads;
    public int BreadIndex { get; private set; }
    public float ToastRemaining { get; private set; }
    public SandwichResult LastResult { get; private set; }
    public string Message { get; private set; } = "";

    // 지금 단계의 구역. 재료를 넣는 단계가 아니면 null.
    // switch 식: Step 값에 따라 오른쪽 값을 고른다. _ 는 "그 외 전부".
    public IngredientZone CurrentZone => Step switch
    {
        MakingStep.MeatZone => prepTable.GetZone(ZoneType.Meat),
        MakingStep.VegetableZone => prepTable.GetZone(ZoneType.Vegetable),
        _ => null
    };

    // Input Actions 에셋에서 "Generate C# Class"로 자동 생성된 클래스.
    private SandWichControls controls;

    // ---------- Unity 이벤트 (실행 순서: Awake → OnEnable → Start → Update 반복) ----------

    private void Awake()
    {
        controls = new SandWichControls();
    }

    // 켜질 때 입력을 연결한다. += : "이 키가 눌리면 이 메서드를 불러줘"라고 등록
    private void OnEnable()
    {
        controls.Making.Left.performed += OnLeft;
        controls.Making.Right.performed += OnRight;
        controls.Making.Confirm.performed += OnConfirm;
        controls.Making.Undo.performed += OnUndo;
        controls.Making.Toast.performed += OnToast;
        controls.Making.IngredientKey.performed += OnIngredientKey;
        controls.Making.Enable();   // Making Action Map 켜기 (나중에 이동 모드로 바꿀 때는 Move를 켜고 이걸 끈다)
    }

    // 꺼질 때 등록을 해제한다. 해제하지 않으면 꺼진 오브젝트가 계속 입력을 받는 버그가 생긴다.
    private void OnDisable()
    {
        controls.Making.Left.performed -= OnLeft;
        controls.Making.Right.performed -= OnRight;
        controls.Making.Confirm.performed -= OnConfirm;
        controls.Making.Undo.performed -= OnUndo;
        controls.Making.Toast.performed -= OnToast;
        controls.Making.IngredientKey.performed -= OnIngredientKey;
        controls.Making.Disable();
    }

    private void OnDestroy()
    {
        controls.Dispose();   // 입력 시스템이 쓰던 메모리 정리
    }

    private void Start()
    {
        StartOrder(testOrder);
    }

    // 매 프레임 실행. 토스팅 시간만 여기서 줄인다.
    private void Update()
    {
        if (Step != MakingStep.Toasting)
            return;

        ToastRemaining -= Time.deltaTime;   // deltaTime: 지난 프레임부터 지금까지 걸린 시간(초)
        if (ToastRemaining <= 0f)
            FinishToasting();
    }

    // ---------- 단계 전환 ----------

    private void StartOrder(SandwichRecipe recipe)
    {
        LastResult = null;
        Current = Sandwich.TryStart(recipe, prepTable, Time.time, out string failReason);

        if (Current == null)
        {
            // 기획서: 부족하면 예약하지 못하고 즉시 알린다.
            Step = MakingStep.Done;
            Message = $"{failReason} (Enter: 다시 시도)";
            Debug.LogWarning($"[제조] 시작 실패: {failReason}");
            return;
        }

        BreadIndex = 0;
        Message = "";
        Step = MakingStep.ChooseBread;
    }

    private void StartToasting()
    {
        ToastRemaining = toastSeconds;
        Step = MakingStep.Toasting;
    }

    private void FinishToasting()
    {
        ToastRemaining = 0f;
        Step = MakingStep.VegetableZone;
    }

    private void FinishSandwich()
    {
        Current.Finish();   // 남은 예약분 반환
        LastResult = SandwichJudge.Judge(Current, Time.time);
        Step = MakingStep.Done;
        Message = "Enter: 다음 주문";
        Debug.Log(LastResult);   // SandwichResult.ToString()이 자동으로 쓰인다
    }

    // ---------- 입력 처리 ----------
    // 입력 콜백은 모두 (InputAction.CallbackContext ctx) 모양이어야 등록할 수 있다.

    private void OnLeft(InputAction.CallbackContext ctx)
    {
        if (Step != MakingStep.ChooseBread || breads.Count == 0)
            return;

        // % (나머지): 맨 왼쪽에서 ←를 누르면 맨 오른쪽으로 돌아간다.
        BreadIndex = (BreadIndex - 1 + breads.Count) % breads.Count;
    }

    private void OnRight(InputAction.CallbackContext ctx)
    {
        if (Step != MakingStep.ChooseBread || breads.Count == 0)
            return;

        BreadIndex = (BreadIndex + 1) % breads.Count;
    }

    private void OnConfirm(InputAction.CallbackContext ctx)
    {
        switch (Step)
        {
            case MakingStep.ChooseBread:
                if (breads.Count == 0)
                    return;
                Current.SetBread(breads[BreadIndex]);   // 커팅은 자동 (기획서)
                Step = MakingStep.MeatZone;
                break;

            case MakingStep.MeatZone:
                Current.ConfirmZone();
                StartToasting();
                break;

            case MakingStep.Toasting:
                break;   // 토스팅 중 Enter는 아무 일도 안 함

            case MakingStep.VegetableZone:
                Current.ConfirmZone();   // 소스가 뿌려지는 시점 (연출은 나중에)
                FinishSandwich();        // 포장 단계는 이번 범위 밖 → 바로 판정
                break;

            case MakingStep.Done:
                StartOrder(testOrder);
                break;
        }
    }

    private void OnUndo(InputAction.CallbackContext ctx)
    {
        if (CurrentZone == null)
            return;   // 재료 넣는 단계가 아니면 무시

        // 삼항 연산자: 조건 ? 참일 때 : 거짓일 때
        Message = Current.Undo() ? "" : "되돌릴 재료가 없습니다.";
    }

    private void OnToast(InputAction.CallbackContext ctx)
    {
        if (Step != MakingStep.Toasting)
            return;

        ToastRemaining -= toastSkipPerPress;
        if (ToastRemaining <= 0f)
            FinishToasting();
    }

    // 재료 키 9개(Q W E A S D Z X C)가 모두 이 하나의 액션으로 들어온다.
    // 액션 타입이 Pass Through라서 "누를 때"와 "뗄 때" 둘 다 불린다. → 뗄 때는 무시.
    private void OnIngredientKey(InputAction.CallbackContext ctx)
    {
        if (!ctx.ReadValueAsButton())
            return;   // 뗄 때

        // ctx.control: 실제로 눌린 키. KeyControl이면 keyCode로 어떤 키인지 알 수 있다.
        // is not ... 변수: "이 타입이 아니면" 검사 + 맞으면 그 타입 변수로 바로 꺼내 쓰기
        if (ctx.control is not KeyControl keyControl)
            return;

        IngredientZone zone = CurrentZone;
        if (zone == null)
            return;

        if (!zone.TryGetBin(keyControl.keyCode, out IngredientBin bin))
            return;   // 아직 열리지 않은 칸의 키

        AddResult result = Current.TryAdd(bin);

        Message = result switch
        {
            AddResult.EmptyBin => $"{keyControl.keyCode} 칸에 배치된 재료가 없습니다.",
            AddResult.OutOfStock => "재료가 부족합니다.",
            _ => ""
        };
    }
}

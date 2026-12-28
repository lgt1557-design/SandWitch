using UnityEngine.InputSystem;

// 키 배열을 보여 주는 화면. 회색 격자(KeyGridView)와 조리대 모형(CounterKeyGrid)이 같은 부탁을 받는다.
public interface IKeyGrid
{
    // 이 화면을 쓰는 구역에 있을 때만 보인다.
    void Show(bool on);

    // 칸에 표시할 이름과 열림 여부, 남은 양을 정한다. 남은 양이 없는 칸은 빈 글.
    void SetCell(Key key, string label, bool open, string amount = "");

    // 누른 키의 반응. right: 맞는 키인가. 틀리면(주문에 없거나 더 넣음, 재료 부족, 닫힌 칸) 빨갛게 보인다. 입력을 막지 않는다.
    // 열린 칸이면 스킨 소리도 낸다(맞으면 키 소리, 틀리면 막히는 소리). 열리지 않은 칸은 조용하다. (기획서 4.16)
    void Flash(Key key, bool right);

    // 틀린 키를 방패가 막았다. 빨간 표시와 막히는 소리 대신 푸르게 보인다. 소리는 부르는 쪽이 낸다.
    void FlashBlocked(Key key);

    // Enter로 작업이 확정됐을 때의 반응(확정 소리). 덜 됐을 때의 Enter에는 부르지 않는다.
    void Confirm();

    // Backspace로 하나 지웠을 때의 반응(지우는 소리). 지울 것이 없으면 부르지 않는다.
    void Undo();
}

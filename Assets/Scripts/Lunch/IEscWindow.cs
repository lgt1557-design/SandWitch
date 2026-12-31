// Esc로 닫는 창: 채용창, 물건 판, 재료 상점의 판, 이웃과의 대화, 스킬 수첩, 정산과 새 주문의 안내(ShopDay). Esc는 ShopPause 하나만 듣고, 열린 창이 있으면 그것만 닫는다.
// 창을 새로 만들면 이것을 붙인다. ShopPause가 씬에서 스스로 찾으므로 이어 줄 것은 없다.
public interface IEscWindow
{
    bool IsOpen { get; }
    void Close();
}

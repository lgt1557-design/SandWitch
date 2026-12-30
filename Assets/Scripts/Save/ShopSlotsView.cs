using UnityEngine;
using UnityEngine.UI;

// 시작 화면의 "세이브 고르기" 종이의 내용: 칸마다 며칠째인지와 가진 돈, 지우기 버튼. 빈 칸을 누르면 새 가게로 시작한다. 더 새 게임의 세이브는 흐리게 보이고 눌리지 않는다. 지울 수는 있다.
// PlaytestView가 만들고 그 화면일 때만 켠다. 가게를 여는 일은 PlaytestRun이, 칸은 ShopSlots가 맡는다.
public class ShopSlotsView : MonoBehaviour
{
    private static readonly Vector2 SlotSize = new Vector2(840f, 100f);
    private static readonly Vector2 EraseSize = new Vector2(220f, 100f);
    private static readonly Vector2 ButtonSize = new Vector2(300f, 92f);
    private const float Gap = 20f;
    private const float RowStep = 116f;
    private static readonly Vector2 Size = new Vector2(SlotSize.x + Gap + EraseSize.x, RowStep * ShopSlots.Count + ButtonSize.y + Gap);   // 설정 종이보다 넓지 않게: 16:10 화면에서 잘린다
    private static readonly Color SlotTextColor = new Color(0.98f, 0.93f, 0.8f);   // PlaytestSettings의 버튼 글자와 같다

    private readonly Button[] openButtons = new Button[ShopSlots.Count];
    private readonly Text[] emptyTexts = new Text[ShopSlots.Count];
    private readonly CoinText[] savedTexts = new CoinText[ShopSlots.Count];
    private readonly Button[] eraseButtons = new Button[ShopSlots.Count];
    private Font font;
    private UiArt art;
    private int fontSize;
    private GameObject list;
    private GameObject ask;       // 칸을 지울지 묻는 화면
    private Text askText;
    private Text backText;
    private Text askBackText;
    private Text askEraseText;
    private int erasing;          // 지울지 묻고 있는 칸

    public static ShopSlotsView Create(Transform parent, Font font, int fontSize, Color textColor, UiArt art, PlaytestRun run)
    {
        var go = new GameObject("ShopSlots", typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var layout = go.GetComponent<LayoutElement>();
        layout.preferredWidth = Size.x;
        layout.preferredHeight = Size.y;

        var view = go.AddComponent<ShopSlotsView>();
        view.font = font;
        view.fontSize = fontSize;
        view.art = art;
        view.Build(run, textColor);
        go.SetActive(false);   // 만드는 동안은 켜 둔다. 꺼져 있으면 버튼을 만드는 곳이 버튼을 찾지 못한다
        return view;
    }

    private void Build(PlaytestRun run, Color textColor)
    {
        list = NewGroup("List");
        for (int i = 0; i < ShopSlots.Count; i++)
        {
            int slot = i;
            float y = Size.y / 2f - SlotSize.y / 2f - RowStep * i;
            Button open = openButtons[i] = NewButton(list, new Vector2((SlotSize.x - Size.x) / 2f, y), SlotSize, PlaytestSettings.ButtonColor, () => run.OpenShop(slot));
            emptyTexts[i] = open.GetComponentInChildren<Text>();
            savedTexts[i] = CoinText.Create(open.transform, "Saved", new Vector2(0f, 2f), SlotSize - new Vector2(60f, 0f), fontSize, 0.5f, font, SlotTextColor, art);
            eraseButtons[i] = NewButton(list, new Vector2((Size.x - EraseSize.x) / 2f, y), EraseSize, PlaytestSettings.QuitColor, () => AskErase(slot));
        }
        float bottom = -Size.y / 2f + ButtonSize.y / 2f;
        backText = NewButton(list, new Vector2(0f, bottom), ButtonSize, PlaytestSettings.StartColor, run.Continue).GetComponentInChildren<Text>();

        ask = NewGroup("AskErase");
        askText = TempUi.CreateText(ask.transform, "Question", new Vector2(0f, RowStep / 2f), new Vector2(Size.x, RowStep * 2f), fontSize, TextAnchor.MiddleCenter);
        askText.color = textColor;
        askText.font = font;
        float side = (ButtonSize.x + Gap * 2f) / 2f;
        askBackText = NewButton(ask, new Vector2(-side, bottom), ButtonSize, PlaytestSettings.StartColor, ShowList).GetComponentInChildren<Text>();
        askEraseText = NewButton(ask, new Vector2(side, bottom), ButtonSize, PlaytestSettings.QuitColor, Erase).GetComponentInChildren<Text>();
    }

    private GameObject NewGroup(string groupName)
    {
        var group = new GameObject(groupName, typeof(RectTransform));
        group.transform.SetParent(transform, false);
        return group;
    }

    private Button NewButton(GameObject parent, Vector2 position, Vector2 size, Color color, System.Action click) =>
        PlaytestSettings.CreateButton(parent.transform, "", position, size, color, art.Button, font, fontSize, click);

    private void OnEnable()
    {
        if (list != null)   // 만들기 전에도 한 번 불린다
            ShowList();
    }

    private void ShowList()
    {
        list.SetActive(true);
        ask.SetActive(false);
        backText.text = GameText.Get("button.back");
        for (int i = 0; i < ShopSlots.Count; i++)
        {
            bool saved = ShopSlots.IsSaved(i);
            ShopProgress progress = ShopSlots.FileOf(i).Peek(out bool newer);
            openButtons[i].interactable = !newer;
            eraseButtons[i].gameObject.SetActive(saved);
            eraseButtons[i].GetComponentInChildren<Text>(true).text = GameText.Get("button.erase");
            savedTexts[i].gameObject.SetActive(progress != null);
            emptyTexts[i].text = progress != null ? "" : GameText.Get(newer ? "save.newer" : saved ? "save.unreadable" : "save.empty", i + 1);
            if (progress != null)
                savedTexts[i].Show(progress.Money, GameText.Get("save.slot", i + 1, progress.Day, GameText.Get($"weekday.{progress.Today}"), "{0}"));
        }
    }

    private void AskErase(int slot)
    {
        erasing = slot;
        list.SetActive(false);
        ask.SetActive(true);
        askText.text = GameText.Get("save.erase.ask", slot + 1);
        askBackText.text = GameText.Get("button.back");
        askEraseText.text = GameText.Get("button.erase");
    }

    private void Erase()
    {
        if (ShopSlots.FileOf(erasing).TryDelete())
            ShowList();
        else
            askText.text = GameText.Get("save.erase.failed");
    }
}

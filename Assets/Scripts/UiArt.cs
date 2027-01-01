using UnityEngine;
using UnityEngine.UI;

// 화면 UI가 함께 쓰는 그림 묶음 (시안 C: Docs/UI/UI통일_게이지_시안.html). 숲과 같은 펜 선과 납작한 그늘이 있는 종이, 버튼, 집게, 물약병.
// 그림은 Docs/UI/만들기의 스크립트로 다시 뽑을 수 있다. 화면(View)들은 여기서 그림을 받아 쓰기만 한다.
[CreateAssetMenu(fileName = "UiArt", menuName = "Sandwich/UI Art")]
public class UiArt : ScriptableObject
{
    [Header("종이")]
    [Tooltip("아래가 찢긴 종이: 주문서와 약초 쪽지")]
    [SerializeField] private Sprite tornPaper;
    [Tooltip("큰 종이: 설정창과 결과 판")]
    [SerializeField] private Sprite widePaper;
    [Tooltip("작은 쪽지: Esc 버튼, 남은 시간")]
    [SerializeField] private Sprite tag;
    [SerializeField] private Sprite clip;
    [SerializeField] private Sprite rope;
    [Tooltip("제목 아래의 펜 선. 흰색이라 Image에서 색을 입힌다")]
    [SerializeField] private Sprite rule;

    [Header("버튼 (흰색이라 Image에서 색을 입힌다)")]
    [SerializeField] private Sprite button;
    [SerializeField] private Sprite key;
    [SerializeField] private Sprite gear;

    [Header("소리 크기 막대")]
    [SerializeField] private Sprite slot;
    [SerializeField] private Sprite knob;

    [Header("게이지: 물약병")]
    [SerializeField] private Sprite bottleBack;
    [SerializeField] private Sprite bottleMask;
    [SerializeField] private Sprite bottleFront;
    [SerializeField] private Sprite wave;
    [SerializeField] private Sprite waveFoam;
    [SerializeField] private Sprite faceHappy;
    [SerializeField] private Sprite faceHungry;
    [SerializeField] private Sprite chevron;

    [Header("말풍선 (Docs/UI/만들기/구름말풍선_build.js)")]
    [Tooltip("구름 모양. 아래로 작은 구름 두 개가 이어진다")]
    [SerializeField] private Sprite cloudBubble;

    [Header("동전 (Docs/UI/동전_시안.html 1번)")]
    [SerializeField] private Sprite coinGold;
    [SerializeField] private Sprite coinSilver;
    [SerializeField] private Sprite coinBronze;

    [Header("나무 판과 핀: 상점과 채용 창 (Docs/UI/만들기/나무판_그림.js)")]
    [SerializeField] private Sprite woodBoard;
    [SerializeField] private Sprite pin;

    [Header("평판 (Docs/UI/만들기/평판_별.py)")]
    [SerializeField] private Sprite star;

    public Sprite TornPaper => tornPaper;
    public Sprite WidePaper => widePaper;
    public Sprite Tag => tag;
    public Sprite Clip => clip;
    public Sprite Rope => rope;
    public Sprite Rule => rule;
    public Sprite Button => button;
    public Sprite Key => key;
    public Sprite Gear => gear;
    public Sprite Slot => slot;
    public Sprite Knob => knob;
    public Sprite BottleBack => bottleBack;
    public Sprite BottleMask => bottleMask;
    public Sprite BottleFront => bottleFront;
    public Sprite Wave => wave;
    public Sprite WaveFoam => waveFoam;
    public Sprite FaceHappy => faceHappy;
    public Sprite FaceHungry => faceHungry;
    public Sprite Chevron => chevron;
    public Sprite CloudBubble => cloudBubble;
    public Sprite Star => star;
    public Sprite CoinOf(Coin coin) => coin == Coin.Gold ? coinGold : coin == Coin.Silver ? coinSilver : coinBronze;

    private static readonly Color CordColor = new Color(0.39f, 0.26f, 0.12f);
    private static readonly Color GrainColor = new Color(0.365f, 0.196f, 0.094f, 0.8f);
    public static readonly Color WoodTextColor = new Color(1f, 0.953f, 0.839f);   // 나무 판에 바로 적는 글
    private const float PlankHeight = 138f;
    public static readonly Vector2 BackingRim = new Vector2(18f, 16f);   // TODO(임시): 종이 밖으로 보이는 나무의 너비와 높이
    public static readonly Vector2 ClipSize = new Vector2(32f, 46f);

    public Image NewClip(Transform parent, Vector2 position) => NewPicture(parent, "Clip", position, ClipSize, clip);

    // 널빤지를 이은 나무 판. 위에 종이를 꽂아 쓴다. (시안 Docs/UI/가게화면_새단장_시안.html 2번)
    public Image NewBoard(Transform parent, string name, Vector2 position, Vector2 size)
    {
        Image board = TempUi.CreateImage(parent, name, position, size, Color.white);
        Slice(board, woodBoard);
        int planks = Mathf.Max(1, Mathf.RoundToInt(size.y / PlankHeight));
        for (int i = 0; i < planks; i++)
        {
            float top = size.y / 2f - size.y * i / planks, middle = top - size.y / planks / 2f;
            if (i > 0)
                Grain(0f, top, size.x - 26f, 9f);
            // 널빤지마다 짧은 나뭇결 둘. 자리는 늘 같다
            Grain(size.x * (0.31f - 0.17f * (i % 3)), middle + 24f, 74f, 6f);
            Grain(size.x * (0.13f * (i % 4) - 0.37f), middle - 27f, 52f, 6f);
        }
        return board;

        void Grain(float x, float y, float length, float thick)
        {
            Image line = NewPicture(board.transform, "Grain", new Vector2(x - 3f, y), new Vector2(length, thick), rule);
            line.color = GrainColor;
        }
    }

    // 펜 선으로 두른 작은 종이. 색은 종이에 물들인다: 흰색이면 종이 그대로다
    public Image NewCard(Transform parent, string name, Vector2 position, Vector2 size, Color tint)
    {
        Image card = TempUi.CreateImage(parent, name, position, size, tint);
        Slice(card, tag);
        return card;
    }

    // 영업 중에 늘 떠 있는 종이(시계, 문패, 할 일)의 뒤에 깔리는 나무 판. 나무와 종이의 가운데가 같아서, 글은 종이에 놓듯이 나무에 놓으면 된다. (새단장 시안 3번)
    public Image NewBackedCard(Transform parent, string name, Vector2 position, Vector2 paperSize, out Image paper)
    {
        Image board = NewBacking(parent, name, position, paperSize);
        paper = NewCard(board.transform, "Paper", Vector2.zero, paperSize, Color.white);
        return board;
    }

    // 종이 없이 나무만. 보이는 것은 종이의 둘레뿐이라 나뭇결은 그리지 않는다
    public Image NewBacking(Transform parent, string name, Vector2 position, Vector2 paperSize)
    {
        Image board = TempUi.CreateImage(parent, name, position, paperSize + BackingRim * 2f, Color.white);
        Slice(board, woodBoard);
        return board;
    }

    // 나무 판을 위에서 매단 끈 두 개
    public static void HangBoard(Image board, float length)
    {
        foreach (float across in new[] { 0.14f, 0.86f })
        {
            RectTransform cord = TempUi.CreateImage(board.transform, "Cord", Vector2.zero, new Vector2(5f, length), CordColor).rectTransform;
            cord.pivot = new Vector2(0.5f, 0f);
            cord.anchorMin = cord.anchorMax = new Vector2(across, 1f);
            cord.anchoredPosition = new Vector2(0f, -3f);
        }
    }

    // 종이를 나무 판에 꽂은 핀. 종이의 위쪽 끝 가운데에 놓는다
    public Image NewPin(Image paper) => NewPicture(paper.transform, "Pin", new Vector2(-3f, paper.rectTransform.sizeDelta.y / 2f - 6f), Vector2.one * 34f, pin);

    // 끈 두 개로 위에서 매단 큰 종이. 안에 넣은 것을 위에서부터 쌓고 그 크기에 맞춰 커지고 작아진다. (숲의 판, 가게의 설정)
    public Image NewHangingPaper(Transform parent, string name, Vector2Int padding)
    {
        Image paper = TempUi.CreateImage(parent, name, Vector2.zero, Vector2.zero, Color.white);
        Slice(paper, widePaper);
        AddHanger(paper.transform, 0.22f);
        AddHanger(paper.transform, 0.78f);
        var layout = paper.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(padding.x, padding.x + 6, padding.y + 10, padding.y + 24);   // 아래는 찢긴 자리와 그늘
        layout.spacing = 34f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var fit = paper.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return paper;
    }

    // 종이를 매단 끈과 집게. 종이의 크기가 바뀌어도 위쪽 끝에 붙어 있다.
    private void AddHanger(Transform paper, float across)
    {
        Image cord = TempUi.CreateImage(paper, "Cord", Vector2.zero, new Vector2(5f, 900f), CordColor);
        cord.rectTransform.pivot = new Vector2(0.5f, 0f);
        foreach (Image part in new[] { cord, NewClip(paper, new Vector2(0f, -4f)) })
        {
            part.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            part.rectTransform.anchorMin = part.rectTransform.anchorMax = new Vector2(across, 1f);
        }
    }

    public static Image NewPicture(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite)
    {
        Image image = TempUi.CreateImage(parent, name, position, size, Color.white);
        image.sprite = sprite;
        return image;
    }

    // 테두리는 그대로 두고 가운데만 늘린다
    public static void Slice(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
    }
}

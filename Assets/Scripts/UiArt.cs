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
    public Sprite CoinOf(Coin coin) => coin == Coin.Gold ? coinGold : coin == Coin.Silver ? coinSilver : coinBronze;

    public static readonly Vector2 ClipSize = new Vector2(32f, 46f);

    public Image NewClip(Transform parent, Vector2 position) => NewPicture(parent, "Clip", position, ClipSize, clip);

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

using UnityEngine;

// 성에서 마녀 대신 앉는 영주 구스토의 몸과 얼굴 그림. 마녀 모델 아래에 꺼진 채로 있다가 WitchView가 성일 때만 켠다. (Docs/가게_초안.md 9장 "성의 규칙")
// 구스토의 뼈는 마녀와 이름과 자리가 같아서 몸만 마녀의 뼈에 입혔다. 그래서 동작, 먹기(WitchMeal), 대화의 카메라가 마녀의 것 그대로 움직인다.
public class LordBody : MonoBehaviour
{
    [Tooltip("몸과 얼굴. 얼굴 재질은 마녀와 같은 칸이다")]
    [SerializeField] private Renderer body;
    [Tooltip("영주가 앉으면 숨길 마녀의 몸과 콧물 방울")]
    [SerializeField] private Renderer[] witchParts = new Renderer[0];

    [Header("얼굴")]
    [SerializeField] private Texture2D hungry;
    [SerializeField] private Texture2D normal;
    [SerializeField] private Texture2D happy;
    [SerializeField] private Texture2D sleep;
    [SerializeField] private Texture2D wake;
    [SerializeField] private Texture2D yuck;
    [SerializeField] private Texture2D blink;
    [SerializeField] private Texture2D bite;
    [SerializeField] private Texture2D chew;
    [SerializeField] private Texture2D chewOther;
    [SerializeField] private Texture2D joy;
    [Tooltip("금니를 보이며 샌드위치를 노리는 얼굴. 아직 쓰는 곳이 없다")]
    [SerializeField] private Texture2D greed;

    public Texture2D Hungry => hungry;
    public Texture2D Normal => normal;
    public Texture2D Happy => happy;
    public Texture2D Sleep => sleep;
    public Texture2D Wake => wake;
    public Texture2D Yuck => yuck;
    public Texture2D Blink => blink;
    public Texture2D Bite => bite;
    public Texture2D Chew => chew;
    public Texture2D ChewOther => chewOther;
    public Texture2D Joy => joy;
    public Texture2D Greed => greed;

    // 마녀 대신 앉는다. 얼굴 그림을 바꿔 끼울 몸을 돌려준다
    public Renderer TakeSeat()
    {
        gameObject.SetActive(true);
        foreach (Renderer part in witchParts)
            part.enabled = false;
        return body;
    }
}

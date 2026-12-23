using System;
using UnityEngine;
using UnityEngine.UI;

// 화면의 동물 하나 (토끼나 거북이). 어디에 어떤 모습으로 있을지는 TurtleRaceView가 매 프레임 정하고, 여기서는 그리기만 한다.
// 몸은 가는 쪽으로 뒤집히고 글자는 뒤집히지 않는다.
// TODO(임시): 동그라미를 겹친 그림. 재미를 확인한 뒤 두 발로 서는 3D 모델로 바꾼다.
public class RaceAnimal
{
    private const float ChewSeconds = 1f;
    private const float DroolSeconds = 1.6f;
    private static readonly Color DroolColor = new Color(0.62f, 0.86f, 1f);

    private readonly RectTransform root;
    private readonly RectTransform body;
    private readonly Text word;
    private readonly Image drool;
    private readonly Vector2 mouth;
    private readonly float wordHeight;
    private float ateAgo = 99f;
    private float droolAgo = 99f;
    private float bite;   // 방금 먹은 양 (0~1). 클수록 통통해진다

    public Vector2 Position => root.anchoredPosition;
    public Vector3 ScreenPosition => root.position;   // 덮어 그리는 캔버스라 화면 픽셀과 같다

    public RaceAnimal(Transform parent, string animalName, Vector2 mouth, float wordHeight, Func<Transform, Vector2, Text> newWord, Action<Transform> paint)
    {
        this.mouth = mouth;
        this.wordHeight = wordHeight;
        root = NewGroup(parent, animalName);
        body = NewGroup(root, "Body");
        paint(body);
        drool = TempUi.CreateImage(body, "Drool", mouth, new Vector2(9f, 13f), DroolColor);
        drool.sprite = TempUi.Circle;
        word = newWord(root, new Vector2(0f, wordHeight));
    }

    public void Reset() => ateAgo = droolAgo = 99f;

    // 얻어먹었다. amount: 샌드위치의 얼마만큼 (0~1)
    public void Eat(float amount)
    {
        ateAgo = 0f;
        droolAgo = 99f;
        bite = amount;
    }

    // 남은 것이 없다: 군침만 흘린다
    public void Drool() => droolAgo = 0f;

    // height: 눌린 정도 (자면 낮아진다). say가 비어 있으면 먹거나 군침 흘리는 말을 한다.
    public void Draw(Vector2 at, float scale, float facing, float hop, float height, float tilt, string say)
    {
        ateAgo += Time.deltaTime;
        droolAgo += Time.deltaTime;
        bool drooling = droolAgo < DroolSeconds;
        float plump = 1f + Mathf.Max(0f, 1f - ateAgo / 0.5f) * Mathf.Lerp(0.2f, 0.6f, bite);

        root.anchoredPosition = at;
        root.localScale = Vector3.one * scale;
        body.anchoredPosition = new Vector2(0f, hop);
        body.localScale = new Vector3(facing * plump, height * plump, 1f);
        body.localRotation = Quaternion.Euler(0f, 0f, drooling ? Mathf.Sin(Time.time * 22f) * 3f : tilt);

        drool.enabled = drooling;
        float fall = Mathf.Repeat(droolAgo, DroolSeconds / 2f) / (DroolSeconds / 2f);
        drool.rectTransform.anchoredPosition = mouth + Vector2.down * (fall * 26f);
        drool.rectTransform.localScale = new Vector3(1f, 1f + fall, 1f);

        word.rectTransform.anchoredPosition = new Vector2(0f, height < 0.8f ? 58f : wordHeight);   // 누우면 몸 바로 위
        word.text = say != "" ? say : ateAgo < ChewSeconds ? "Yum!" : drooling ? "Drool..." : "";
    }

    public void SetAsLastSibling() => root.SetAsLastSibling();

    private static RectTransform NewGroup(Transform parent, string groupName)
    {
        var group = (RectTransform)new GameObject(groupName, typeof(RectTransform)).transform;
        group.SetParent(parent, false);
        return group;
    }
}

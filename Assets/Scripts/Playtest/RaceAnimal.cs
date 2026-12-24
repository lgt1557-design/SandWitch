using System;
using UnityEngine;
using UnityEngine.UI;

// 1~3라운드: 조리대 위에 앉은 동물 하나 (토끼나 거북이). 자리는 TurtleRaceView가 정하고, 여기서는 그리기만 한다.
// 경주하는 3D 동물은 RaceRunner.
// TODO(임시): 동그라미를 겹친 그림. 앉기와 받아먹기 동작을 만들면 3D로 바꾼다.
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
    private float ateAgo = 99f;
    private float droolAgo = 99f;
    private float bite;   // 방금 먹은 양 (0~1). 클수록 통통해진다

    public RaceAnimal(Transform parent, string animalName, Vector2 mouth, float wordHeight, Func<Transform, Vector2, Text> newWord, Action<Transform> paint)
    {
        this.mouth = mouth;
        root = NewGroup(parent, animalName);
        body = NewGroup(root, "Body");
        paint(body);
        drool = TempUi.CreateImage(body, "Drool", mouth, new Vector2(9f, 13f), DroolColor);
        drool.sprite = TempUi.Circle;
        word = newWord(root, new Vector2(0f, wordHeight));
    }

    // 새 라운드. 경주하는 라운드에는 숨긴다
    public void Reset(bool shown)
    {
        ateAgo = droolAgo = 99f;
        root.gameObject.SetActive(shown);
    }

    // 얻어먹었다. amount: 샌드위치의 얼마만큼 (0~1)
    public void Eat(float amount)
    {
        ateAgo = 0f;
        droolAgo = 99f;
        bite = amount;
    }

    // 남은 것이 없다: 군침만 흘린다
    public void Drool() => droolAgo = 0f;

    // height: 숨 쉬느라 늘어난 정도
    public void Draw(Vector2 at, float scale, float height)
    {
        ateAgo += Time.deltaTime;
        droolAgo += Time.deltaTime;
        bool drooling = droolAgo < DroolSeconds;
        float plump = 1f + Mathf.Max(0f, 1f - ateAgo / 0.5f) * Mathf.Lerp(0.2f, 0.6f, bite);

        root.anchoredPosition = at;
        root.localScale = Vector3.one * scale;
        body.localScale = new Vector3(plump, height * plump, 1f);
        body.localRotation = Quaternion.Euler(0f, 0f, drooling ? Mathf.Sin(Time.time * 22f) * 3f : 0f);

        drool.enabled = drooling;
        float fall = Mathf.Repeat(droolAgo, DroolSeconds / 2f) / (DroolSeconds / 2f);
        drool.rectTransform.anchoredPosition = mouth + Vector2.down * (fall * 26f);
        drool.rectTransform.localScale = new Vector3(1f, 1f + fall, 1f);

        word.text = ateAgo < ChewSeconds ? "Yum!" : drooling ? "Drool..." : "";
    }

    private static RectTransform NewGroup(Transform parent, string groupName)
    {
        var group = (RectTransform)new GameObject(groupName, typeof(RectTransform)).transform;
        group.SetParent(parent, false);
        return group;
    }
}

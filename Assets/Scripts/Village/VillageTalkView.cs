using UnityEngine;
using UnityEngine.UI;

// 이웃 머리 위의 "E" 안내와, 화면 아래의 대화창. 보여 주기만 한다. (시안 Docs/UI/마을_시안.html 1번의 아래 대화창, 초상화는 Docs/Art/시안/이웃/대화창_고르기.html의 A)
[RequireComponent(typeof(RectTransform))]
public class VillageTalkView : MonoBehaviour
{
    [SerializeField] private VillageTalk talk;
    [Tooltip("마을 카메라")]
    [SerializeField] private Camera view;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양")]
    [SerializeField, Min(0f)] private float boxHeight = 280f;             // TODO(임시)
    [Tooltip("화면 양옆과 아래에서 떨어진 거리")]
    [SerializeField] private Vector2 boxMargin = new Vector2(135f, 33f);  // TODO(임시)
    [SerializeField, Min(1)] private int textSize = 48;                   // TODO(임시)
    [SerializeField] private Color textColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color hintColor = new Color(1f, 0.945f, 0.81f);
    [Tooltip("이웃의 발에서 안내까지(m)")]
    [SerializeField, Min(0f)] private float hintHeight = 2.2f;            // TODO(임시)

    [Header("초상화")]
    [Tooltip("종이의 왼쪽 아래에서 잰 자리")]
    [SerializeField] private Vector2 portraitAt = new Vector2(18f, 26f);
    [SerializeField, Min(1f)] private float portraitSize = 560f;
    [Tooltip("종이의 왼쪽에서 글과 이름표까지. 초상화를 비켜난다")]
    [SerializeField, Min(0f)] private float textLeft = 538f;
    [SerializeField, Min(0f)] private float tagLeft = 522f;

    private GameObject box;
    private Image portrait;
    private RectTransform nameTag;
    private Text tagText;
    private Text body;
    private Text next;
    private Text hint;

    private void Awake()
    {
        hint = NewText(transform, "TalkHint", 34, hintColor, TextAnchor.MiddleCenter);
        hint.rectTransform.sizeDelta = new Vector2(500f, 60f);
        var rim = hint.gameObject.AddComponent<Outline>();
        rim.effectColor = textColor;
        rim.effectDistance = new Vector2(3f, 3f);

        Image paper = TempUi.CreateImage(transform, "TalkBox", Vector2.zero, Vector2.zero, Color.white);
        UiArt.Slice(paper, art.WidePaper);
        Stretch(paper.rectTransform, Vector2.zero, new Vector2(1f, 0f), boxMargin, new Vector2(-boxMargin.x, boxMargin.y + boxHeight));
        box = paper.gameObject;
        body = NewText(paper.transform, "Text", textSize, textColor, TextAnchor.UpperLeft);
        body.lineSpacing = 1.15f;
        Stretch(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(textLeft, 40f), new Vector2(-84f, -62f));
        next = NewText(paper.transform, "Next", 32, textColor, TextAnchor.LowerRight);
        next.text = "E ▼";
        Stretch(next.rectTransform, Vector2.zero, Vector2.one, new Vector2(84f, 38f), new Vector2(-60f, 0f));

        portrait = TempUi.CreateImage(paper.transform, "Portrait", Vector2.zero, Vector2.one * portraitSize, Color.white);
        RectTransform face = portrait.rectTransform;
        face.anchorMin = face.anchorMax = face.pivot = Vector2.zero;
        face.anchoredPosition = portraitAt;

        Image tagImage = TempUi.CreateImage(paper.transform, "NameTag", Vector2.zero, new Vector2(240f, 84f), Color.white);
        UiArt.Slice(tagImage, art.Tag);
        nameTag = tagImage.rectTransform;
        nameTag.anchorMin = nameTag.anchorMax = nameTag.pivot = new Vector2(0f, 1f);
        nameTag.anchoredPosition = new Vector2(tagLeft, 58f);
        tagText = NewText(nameTag, "Name", 42, textColor, TextAnchor.MiddleCenter);
        Stretch(tagText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-6f, 0f));
        box.SetActive(false);
    }

    private void LateUpdate()
    {
        VillagerTalk now = talk.Now;
        hint.enabled = now == null && talk.Near != null;
        if (hint.enabled)
        {
            hint.text = GameText.Get("town.talk_hint", GameText.Get($"town.name.{talk.Near.Data.id}"));
            hint.rectTransform.position = (Vector2)view.WorldToScreenPoint(talk.Near.transform.position + Vector3.up * hintHeight);
        }
        box.SetActive(now != null);
        if (now == null)
            return;
        VillagerData who = now.Villager.Data;
        portrait.sprite = now.IsFirstLine ? who.portrait : who.happyPortrait;
        tagText.text = now.Name;
        nameTag.sizeDelta = new Vector2(Mathf.Max(180f, tagText.preferredWidth + 70f), nameTag.sizeDelta.y);
        body.text = now.Line.Substring(0, now.Letters);
        next.enabled = now.LineShown;
    }

    private Text NewText(Transform parent, string textName, int size, Color color, TextAnchor anchor)
    {
        Text text = TempUi.CreateText(parent, textName, Vector2.zero, Vector2.zero, size, anchor);
        text.font = font;
        text.color = color;
        return text;
    }

    private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}

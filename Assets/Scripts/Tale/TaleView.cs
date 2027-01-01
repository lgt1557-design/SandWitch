using UnityEngine;
using UnityEngine.UI;

// 이야기 장면의 화면: 검어지는 화면과 아래의 대화창. 보여 주기만 한다. 대화창의 모양은 마을의 대화창(VillageTalkView)과 같다.
// 초상화가 없는 사람은 글이 왼쪽 끝에서 시작하고, 해설은 이름표가 없다.
[RequireComponent(typeof(RectTransform))]
public class TaleView : MonoBehaviour
{
    [SerializeField] private TaleStage stage;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양 (마을의 대화창과 같은 값)")]
    [SerializeField, Min(0f)] private float boxHeight = 280f;             // TODO(임시)
    [Tooltip("화면 양옆과 아래에서 떨어진 거리")]
    [SerializeField] private Vector2 boxMargin = new Vector2(135f, 33f);  // TODO(임시)
    [SerializeField, Min(1)] private int textSize = 48;                   // TODO(임시)
    [SerializeField] private Color textColor = new Color(0.24f, 0.157f, 0.078f);

    [Header("초상화")]
    [Tooltip("종이의 왼쪽 아래에서 잰 자리")]
    [SerializeField] private Vector2 portraitAt = new Vector2(18f, 26f);
    [SerializeField, Min(1f)] private float portraitSize = 560f;
    [Tooltip("종이의 왼쪽에서 글과 이름표까지. 초상화가 있을 때와 없을 때")]
    [SerializeField] private Vector2 textLeft = new Vector2(538f, 84f);   // TODO(임시)
    [SerializeField] private Vector2 tagLeft = new Vector2(522f, 60f);    // TODO(임시)

    private Image black;
    private GameObject box;
    private Image portrait;
    private RectTransform nameTag;
    private Text tagText;
    private Text body;
    private Text hint;

    private void Awake()
    {
        black = TempUi.CreateImage(transform, "Black", Vector2.zero, Vector2.zero, Color.clear);
        Stretch(black.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Image paper = TempUi.CreateImage(transform, "TalkBox", Vector2.zero, Vector2.zero, Color.white);
        UiArt.Slice(paper, art.WidePaper);
        Stretch(paper.rectTransform, Vector2.zero, new Vector2(1f, 0f), boxMargin, new Vector2(-boxMargin.x, boxMargin.y + boxHeight));
        box = paper.gameObject;
        body = NewText(paper.transform, "Text", textSize, TextAnchor.UpperLeft);
        body.lineSpacing = 1.15f;
        hint = NewText(paper.transform, "Hint", 32, TextAnchor.LowerRight);
        Stretch(hint.rectTransform, Vector2.zero, Vector2.one, new Vector2(84f, 38f), new Vector2(-60f, 0f));

        portrait = TempUi.CreateImage(paper.transform, "Portrait", Vector2.zero, Vector2.one * portraitSize, Color.white);
        RectTransform face = portrait.rectTransform;
        face.anchorMin = face.anchorMax = face.pivot = Vector2.zero;
        face.anchoredPosition = portraitAt;

        Image tagImage = TempUi.CreateImage(paper.transform, "NameTag", Vector2.zero, new Vector2(240f, 84f), Color.white);
        UiArt.Slice(tagImage, art.Tag);
        nameTag = tagImage.rectTransform;
        nameTag.anchorMin = nameTag.anchorMax = nameTag.pivot = new Vector2(0f, 1f);
        tagText = NewText(nameTag, "Name", 42, TextAnchor.MiddleCenter);
        Stretch(tagText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-6f, 0f));
        box.SetActive(false);
    }

    private void LateUpdate()
    {
        black.enabled = stage.Darkness > 0f;
        black.color = new Color(0f, 0f, 0f, stage.Darkness);

        TaleLine line = stage.Line;
        box.SetActive(line != null);
        if (line == null)
            return;
        string who = line.Who == TaleLine.Think ? TaleLine.Witch : line.Who;
        TaleCast cast = stage.CastOf(who);
        Sprite face = cast == null ? null : line.Mood == GuestFigure.Mood.Happy && cast.happyPortrait != null ? cast.happyPortrait : cast.portrait;
        portrait.enabled = face != null;
        portrait.sprite = face;

        nameTag.gameObject.SetActive(who != TaleLine.Tell);
        if (who != TaleLine.Tell)
        {
            tagText.text = GameText.Get($"story.name.{who}");
            nameTag.sizeDelta = new Vector2(Mathf.Max(180f, tagText.preferredWidth + 70f), nameTag.sizeDelta.y);
            nameTag.anchoredPosition = new Vector2(face != null ? tagLeft.x : tagLeft.y, 58f);
        }
        Stretch(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(face != null ? textLeft.x : textLeft.y, 40f), new Vector2(-84f, -62f));
        body.fontStyle = line.Who == TaleLine.Think ? FontStyle.Italic : FontStyle.Normal;
        body.text = line.Text.Substring(0, stage.Letters);
        hint.text = GameText.Get("story.ui.hint");
    }

    private Text NewText(Transform parent, string textName, int size, TextAnchor anchor) =>
        TempUi.CreateText(parent, textName, Vector2.zero, Vector2.zero, size, anchor, font, textColor);

    private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}

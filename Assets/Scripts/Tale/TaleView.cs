using UnityEngine;
using UnityEngine.UI;

// 이야기 장면의 화면: 검어지는 화면과 아래의 대화창. 보여 주기만 한다. 대화창의 모양은 마을의 대화창(VillageTalkView)과 같다.
// 눈이 붉게 번쩍이는 줄(꼬리표 glow)에서는 초상화의 눈에 붉은 빛을 얹는다. 화염과 화면의 번쩍임은 TalePowerView가 그린다. 게임이 끝나면 검은 화면에 감사 인사가 나온다.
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

    [Header("모래의 눈빛 (꼬리표 glow)")]
    [Tooltip("초상화의 왼쪽 아래를 0, 오른쪽 위를 1로 잰 두 눈의 자리. 화난 얼굴(UI_Tale_Morae_Angry)에서 쟀다")]
    [SerializeField] private Vector2 leftEye = new Vector2(0.515f, 0.564f), rightEye = new Vector2(0.646f, 0.57f);
    [Tooltip("빛의 크기(픽셀). 번쩍이는 순간에는 더 커진다")]
    [SerializeField, Min(1f)] private float eyeSize = 64f;                // TODO(임시)
    [SerializeField] private Color eyeColor = new Color(1f, 0.08f, 0.05f, 0.85f);   // TODO(임시)

    [Header("감사 화면")]
    [SerializeField, Min(1)] private int thanksSize = 84;                 // TODO(임시)
    [SerializeField] private Color thanksColor = new Color(1f, 0.95f, 0.85f);

    private Image black;
    private GameObject thanks;
    private Text thanksText, thanksHint;
    private Image[] eyes;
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
        eyes = new[] { NewEye(leftEye), NewEye(rightEye) };

        Image tagImage = TempUi.CreateImage(paper.transform, "NameTag", Vector2.zero, new Vector2(240f, 84f), Color.white);
        UiArt.Slice(tagImage, art.Tag);
        nameTag = tagImage.rectTransform;
        nameTag.anchorMin = nameTag.anchorMax = nameTag.pivot = new Vector2(0f, 1f);
        tagText = NewText(nameTag, "Name", 42, TextAnchor.MiddleCenter);
        Stretch(tagText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-6f, 0f));
        box.SetActive(false);

        thanksText = NewText(transform, "Thanks", thanksSize, TextAnchor.MiddleCenter);
        Stretch(thanksText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        thanksText.color = thanksColor;
        thanksHint = NewText(thanksText.transform, "Hint", 36, TextAnchor.LowerCenter);
        Stretch(thanksHint.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 120f), Vector2.zero);
        thanksHint.color = thanksColor;
        thanks = thanksText.gameObject;
        thanks.SetActive(false);
    }

    private Image NewEye(Vector2 at)
    {
        Image eye = TempUi.CreateImage(portrait.transform, "EyeGlow", Vector2.zero, Vector2.one * eyeSize, eyeColor);
        eye.sprite = TalePowerView.SoftSpot;
        eye.rectTransform.anchorMin = eye.rectTransform.anchorMax = at;
        return eye;
    }

    private void DrawEyes(bool on)
    {
        float flash = TalePowerView.FlashAt(stage.LineSeconds);
        foreach (Image eye in eyes)
        {
            eye.enabled = on;
            eye.color = new Color(eyeColor.r, eyeColor.g, eyeColor.b, eyeColor.a * Mathf.Lerp(0.75f + 0.25f * Mathf.Sin(stage.LineSeconds * 5f), 1f, flash));
            eye.rectTransform.sizeDelta = Vector2.one * (eyeSize * (1f + flash));
        }
    }

    private void LateUpdate()
    {
        black.enabled = stage.Darkness > 0f;
        black.color = new Color(0f, 0f, 0f, stage.Darkness);

        thanks.SetActive(stage.IsThanking);
        if (stage.IsThanking)
        {
            thanksText.text = GameText.Get("story.ui.thanks");
            thanksHint.text = GameText.Get("story.ui.to_title");
        }

        TaleLine line = stage.Line;
        box.SetActive(line != null);
        if (line == null)
            return;
        string who = line.Who == TaleLine.Think ? TaleLine.Witch : line.Who;
        TaleCast cast = stage.CastOf(who);
        Sprite face = cast?.PortraitOf(line.Face);
        portrait.enabled = face != null;
        portrait.sprite = face;
        DrawEyes(line.Glows && face != null);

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

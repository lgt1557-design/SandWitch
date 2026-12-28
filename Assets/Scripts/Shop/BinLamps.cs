using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 통 아래쪽에 나란히 달린 동그란 불. 넣을 수만큼 빈 불이 있고, 넣으면 초록, 잘못 넣으면 빨강이 켜진다.
// 많아지면(Most를 넘으면) 불 대신 숫자 하나를 쓴다: 남은 수, 틀렸으면 잘못 넣은 수.
public class BinLamps
{
    private const int Most = 3;
    private const float Size = 30f;       // 통의 글자 크기(LabelSize 120)를 기준으로 한 크기
    private const float Rim = 5f;
    private const float Gap = 4f;
    private const float Bottom = 21f;     // 통 아래 끝에서 불 한가운데까지
    private const float BadgeSize = 46f;

    private static readonly Color RimColor = new Color(0.11f, 0.06f, 0.03f);
    private static readonly Color WrongRimColor = new Color(1f, 0.97f, 0.9f);   // 붉은 통 위에서 빨간불이 묻히지 않게
    private static readonly Color EmptyColor = new Color(0.85f, 0.79f, 0.64f);
    private static readonly Color RightColor = new Color(0.25f, 0.86f, 0.23f);
    private static readonly Color WrongColor = new Color(1f, 0.16f, 0.09f);
    private static readonly Color BadgeColor = new Color(1f, 0.95f, 0.81f);

    private readonly RectTransform root;
    private readonly float width;
    private readonly List<(Image rim, Image light)> lamps = new List<(Image, Image)>();
    private readonly Image badge;
    private readonly Image badgeFace;
    private readonly Text number;

    public BinLamps(RectTransform parent, float width, Font font)
    {
        root = parent;
        this.width = width;
        for (int i = 0; i < Most; i++)
        {
            Image rim = UiArt.NewPicture(root, "Lamp", Vector2.zero, Vector2.one * Size, TempUi.Circle);
            rim.color = RimColor;
            lamps.Add((rim, UiArt.NewPicture(rim.transform, "Light", Vector2.zero, Vector2.one * (Size - Rim * 2f), TempUi.Circle)));
        }
        var corner = new Vector2(width / 2f - BadgeSize * 0.42f, -width / 2f + BadgeSize * 0.45f);
        badge = UiArt.NewPicture(root, "Badge", corner, Vector2.one * BadgeSize, TempUi.Circle);
        badge.color = RimColor;
        badgeFace = UiArt.NewPicture(badge.transform, "Face", Vector2.zero, Vector2.one * (BadgeSize - Rim * 2f), TempUi.Circle);
        number = TempUi.CreateText(badge.transform, "Number", Vector2.zero, Vector2.one * BadgeSize, 32, TextAnchor.MiddleCenter);
        if (font != null)
            number.font = font;
        Show(default);
    }

    public void Show(BinSign sign)
    {
        // 틀린 통에서는 빈 불을 빼고, 맞게 넣은 것과 잘못 넣은 것만 보인다
        int all = sign.Wrong > 0 ? sign.Right + sign.Wrong : sign.Needed;
        int count = sign.Wrong > 0 ? sign.Wrong : sign.Needed - sign.Right;
        bool asNumber = all > Most;
        for (int i = 0; i < lamps.Count; i++)
        {
            bool on = !asNumber && i < all;
            lamps[i].rim.gameObject.SetActive(on);
            if (!on)
                continue;
            lamps[i].rim.rectTransform.anchoredPosition = new Vector2((i - (all - 1) / 2f) * (Size + Gap), -width / 2f + Bottom);
            bool red = i >= sign.Right && sign.Wrong > 0;
            lamps[i].rim.color = red ? WrongRimColor : RimColor;
            lamps[i].light.color = i < sign.Right ? RightColor : red ? WrongColor : EmptyColor;
        }
        badge.gameObject.SetActive(asNumber && count > 0);
        badge.color = sign.Wrong > 0 ? WrongRimColor : RimColor;
        badgeFace.color = sign.Wrong > 0 ? WrongColor : BadgeColor;
        number.color = sign.Wrong > 0 ? Color.white : RimColor;
        number.text = count.ToString();
    }
}

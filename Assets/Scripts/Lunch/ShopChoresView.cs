using System;
using UnityEngine;
using UnityEngine.UI;

// 가게의 잔일(ShopChores)의 안내 글과, 재료 준비를 맡은 조리 직원의 머리 위에 무엇을 써는지. 보여 주기만 한다.
[RequireComponent(typeof(RectTransform))]
public class ShopChoresView : MonoBehaviour
{
    [SerializeField] private ShopChores chores;
    [SerializeField] private VillageTrip trip;
    [SerializeField] private StaffCook[] cooks = Array.Empty<StaffCook>();
    [SerializeField] private Font font;
    [Tooltip("조리 직원의 발에서 안내까지의 높이(m). 음수면 발아래의 바 앞면이다. 머리 위는 평판 게이지와 겹친다")]
    [SerializeField] private float hintHeight = -0.9f;    // TODO(임시)
    [Tooltip("쓰레기에서 안내까지의 높이(m)")]
    [SerializeField, Min(0f)] private float litterHeight = 1f;    // TODO(임시)
    [Tooltip("조리 직원의 발에서 하는 일의 글까지의 높이(m)")]
    [SerializeField, Min(0f)] private float dutyHeight = 2.4f;    // TODO(임시)
    [SerializeField, Min(1)] private int hintSize = 32;           // TODO(임시)
    [SerializeField, Min(1)] private int dutySize = 26;           // TODO(임시)
    [SerializeField] private Color paperColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);

    private Text hint;
    private Text[] duties;

    private void Awake()
    {
        duties = Array.ConvertAll(cooks, _ => NewText("Duty", dutySize));
        hint = NewText("ChoreHint", hintSize);
    }

    private Text NewText(string textName, int size)
    {
        Text text = TempUi.CreateText(transform, textName, Vector2.zero, new Vector2(700f, 60f), size, TextAnchor.MiddleCenter, font, paperColor);
        var rim = text.gameObject.AddComponent<Outline>();
        rim.effectColor = inkColor;
        rim.effectDistance = new Vector2(3f, 3f);
        return text;
    }

    private void LateUpdate()
    {
        StaffCook here = chores.CookHere;
        for (int i = 0; i < cooks.Length; i++)
            Show(duties[i], here == cooks[i] ? "" : DutyOf(cooks[i]), cooks[i].Feet + Vector3.up * dutyHeight);   // 안내가 뜬 동안에는 겹치지 않게 비운다
        if (here != null)
            Show(hint, GameText.Get(here.Assigned.Preps ? "shop.staff.duty.make" : "shop.staff.duty.prep", here.Assigned.Name), here.Feet + Vector3.up * hintHeight);
        else if (chores.LitterHere != null)
            Show(hint, GameText.Get("shop.clean"), chores.LitterHere.At + Vector3.up * litterHeight);
        else
            hint.enabled = false;
    }

    // 재료 준비를 맡은 직원이 지금 하는 일. 만들기를 맡았으면 빈 글
    private static string DutyOf(StaffCook cook)
    {
        if (!cook.IsAtWork)
            return "";
        if (cook.Slicing != null)
            return GameText.Get("shop.staff.prep.now", GameText.Name(cook.Slicing.DisplayName));
        return !cook.Worker.Preps ? "" : GameText.Get(cook.Making != null ? "shop.staff.prep.after" : "shop.staff.prep.none");
    }

    private void Show(Text text, string words, Vector3 at)
    {
        text.enabled = words != "" && !trip.IsOut;
        if (!text.enabled)
            return;
        text.text = words;
        text.rectTransform.position = (Vector2)trip.View.WorldToScreenPoint(at);
    }
}

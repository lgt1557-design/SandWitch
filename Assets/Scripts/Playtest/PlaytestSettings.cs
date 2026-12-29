using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 플레이테스트 설정창의 내용 (기획서 3.3). 마우스로 고른다:
//   Music    < Bossa Nova >   < Cafe 1 >
//   Music Volume  ====|==  60%
//   Sound Volume  ==|====  40%
//   Language < 한국어 >
//               [Back]                   (제목 화면에서 열었을 때)
//      [Resume]  [Retry]  [Quit]            (게임 중, Esc. 가게에는 Retry가 없다)
// 고르기만 한다. 고른 값의 주인은 TypingMusic(음악), SoundVolume(소리 크기), GameText(언어)이고 저장도 거기서 한다.
// 조리대 스킨 고르기는 공모전까지 뺐다. 장소가 이야기를 따라 바뀌므로 늘 기본 스킨이다 (사용자, 2026-12-25)
// 숲(PlaytestView)과 가게(ShopPauseView)가 만들고, 설정창이 떠 있을 때만 켠다. 어떤 버튼이 있고 무엇을 하는지는 만드는 쪽이 정한다.
// TODO(임시): 임시 판 (구현 중 결정 2026-12-22)
public class PlaytestSettings : MonoBehaviour
{
    private const float RowHeight = 80f;
    private const float RowStep = 96f;
    private const float ArrowSize = 64f;
    private const float NameWidth = 290f;
    private const float LabelWidth = 215f;
    private const float Gap = 36f;
    private const float SlotWidth = 576f;
    private const int VolumeSteps = 20;   // 5%씩

    private static readonly Vector2 Size = new Vector2(LabelWidth + (ArrowSize * 2f + NameWidth) * 2f + Gap, 522f);
    public static readonly Color ButtonColor = new Color(0.52f, 0.33f, 0.17f);
    public static readonly Color StartColor = new Color(0.36f, 0.65f, 0.21f);
    public static readonly Color QuitColor = new Color(0.8f, 0.29f, 0.2f);
    private static readonly Color SlotFillColor = new Color(0.49f, 0.77f, 0.25f);
    private static readonly Color ButtonTextColor = new Color(0.98f, 0.93f, 0.8f);

    private Font font;
    private int fontSize;
    private Color textColor;
    private Text genreText;
    private Text trackText;
    private readonly List<GameObject> trackArrows = new List<GameObject>();   // 고를 다른 곡이 있을 때만 보인다
    private Text languageText;
    private readonly List<(Text text, string key)> words = new List<(Text, string)>();   // 언어가 바뀌면 다시 쓸 글
    private UiArt art;
    private GameObject titleButtons;    // 제목 화면에서 열었을 때: Back
    private GameObject inGameButtons;   // 게임 중: Resume, Retry, Quit
    private TypingMusic music;

    public static PlaytestSettings Create(Transform parent, Font font, int fontSize, Color textColor, UiArt art,
        (string key, Color color, Action click)[] titleRow, (string key, Color color, Action click)[] inGameRow)
    {
        var go = new GameObject("PlaytestSettings", typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var layout = go.GetComponent<LayoutElement>();
        layout.preferredWidth = Size.x;
        layout.preferredHeight = Size.y;

        var settings = go.AddComponent<PlaytestSettings>();
        settings.font = font;
        settings.fontSize = fontSize;
        settings.textColor = textColor;
        settings.art = art;
        settings.Build(titleRow, inGameRow);
        return settings;
    }

    public void ShowButtons(bool inGame)
    {
        titleButtons.SetActive(!inGame);
        inGameButtons.SetActive(inGame);
    }

    private void Build((string key, Color color, Action click)[] titleRow, (string key, Color color, Action click)[] inGameRow)
    {
        music = TypingMusic.Active;
        if (CounterSkins.Active != null)
            CounterSkins.Active.UseDefault();   // 전에 다른 스킨을 골라 저장해 둔 컴퓨터에서도

        float left = -Size.x / 2f;
        float first = left + LabelWidth;
        float second = first + ArrowSize * 2f + NameWidth + Gap;
        float musicY = Size.y / 2f - RowHeight / 2f;
        float languageY = musicY - RowStep * 3f;

        Label("settings.music", left, musicY);
        genreText = Stepper(first, musicY, direction => { if (music != null) music.StepGenre(direction); });
        trackText = Stepper(second, musicY, direction => { if (music != null) music.StepTrack(direction); }, trackArrows);
        VolumeRow("settings.musicVolume", musicY - RowStep, SoundVolume.Music, SoundVolume.SetMusic);
        VolumeRow("settings.soundVolume", musicY - RowStep * 2f, SoundVolume.Effects, value =>
        {
            SoundVolume.SetEffects(value);
            if (CounterSkins.Active != null)
                CounterSkins.Active.PlayKey();   // 지금 크기를 바로 들어 보게
        });
        Label("settings.language", left, languageY);
        languageText = Stepper(first, languageY, GameText.Step);

        titleButtons = Buttons("TitleButtons", titleRow);
        inGameButtons = Buttons("InGameButtons", inGameRow);

        if (music != null)
            music.Changed += ShowNames;
        GameText.Changed += ShowNames;
        ShowNames();

        void VolumeRow(string key, float y, float value, Action<float> set)
        {
            Label(key, left, y);
            Text percent = CreateText("Percent", new Vector2(second + ArrowSize + NameWidth / 2f, y), ArrowSize * 2f, TextAnchor.MiddleCenter);   // 곡 이름과 같은 세로줄
            Bar(first, y, value, percent, set);
        }

        // 가운데를 중심으로 한 줄로 놓는다
        GameObject Buttons(string rowName, (string key, Color color, Action click)[] row)
        {
            GameObject made = ButtonRow(rowName);
            for (int i = 0; i < row.Length; i++)
            {
                var position = new Vector2((i - (row.Length - 1) / 2f) * 340f, 0f);
                Button button = CreateButton(made.transform, row[i].key, position, new Vector2(300f, 92f), row[i].color, art.Button, font, fontSize, row[i].click);
                words.Add((button.GetComponentInChildren<Text>(), row[i].key));
            }
            return made;
        }
    }

    private void OnDisable() => SoundVolume.Save();

    private void OnDestroy()
    {
        GameText.Changed -= ShowNames;
        if (music != null)
            music.Changed -= ShowNames;
    }

    private void ShowNames()
    {
        foreach ((Text text, string key) in words)
        {
            text.text = GameText.Get(key);
            Fit(text);
        }
        languageText.text = GameText.Get("language.name");
        genreText.text = NameOr(music != null && music.Genre != null ? music.Genre.englishName : null);
        trackText.text = NameOr(music != null && music.Track != null ? music.Track.englishName : null);
        foreach (GameObject arrow in trackArrows)
            arrow.SetActive(music != null && music.HasOtherTracks);
    }

    private static string NameOr(string value) => string.IsNullOrEmpty(value) ? "-" : GameText.Name(value);

    private void Label(string key, float left, float y)
    {
        Text text = CreateText(key, new Vector2(left + LabelWidth / 2f, y), LabelWidth, TextAnchor.MiddleLeft);
        text.fontStyle = FontStyle.Bold;
        words.Add((text, key));
    }

    // "< 이름 >". 이름 글자를 돌려준다. arrows를 넘기면 만든 화살표 둘을 담아 준다.
    private Text Stepper(float left, float y, Action<int> step, List<GameObject> arrows = null)
    {
        var arrow = new Vector2(ArrowSize, ArrowSize);
        Button previous = CreateButton(transform, "<", new Vector2(left + ArrowSize / 2f, y), arrow, ButtonColor, art.Button, font, fontSize, () => step(-1));
        Text name = CreateText("Name", new Vector2(left + ArrowSize + NameWidth / 2f, y), NameWidth, TextAnchor.MiddleCenter);
        Button next = CreateButton(transform, ">", new Vector2(left + ArrowSize * 1.5f + NameWidth, y), arrow, ButtonColor, art.Button, font, fontSize, () => step(1));
        arrows?.AddRange(new[] { previous.gameObject, next.gameObject });
        return name;
    }

    // 나무 막대. 손잡이를 끌거나 막대를 눌러 맞춘다.
    private void Bar(float left, float y, float value, Text percent, Action<float> set)
    {
        const float knobHalf = 22f;
        Image area = TempUi.CreateImage(transform, "VolumeBar", new Vector2(left + SlotWidth / 2f, y), new Vector2(SlotWidth, 72f), Color.clear);
        area.raycastTarget = true;   // 가는 막대보다 넓게 눌린다
        UiArt.Slice(UiArt.NewPicture(area.transform, "Slot", new Vector2(0f, -3f), new Vector2(SlotWidth + 18f, 48f), art.Slot), art.Slot);   // 그림의 아래와 오른쪽은 그림자라 조금 내린다

        // 손잡이가 오가는 길. 채운 색과 손잡이의 자리는 Slider가 정한다.
        var range = new GameObject("Range", typeof(RectTransform)).GetComponent<RectTransform>();
        range.SetParent(area.transform, false);
        range.sizeDelta = new Vector2(SlotWidth - knobHalf * 2f, 12f);
        Image fill = TempUi.CreateImage(range, "Fill", Vector2.zero, Vector2.zero, SlotFillColor);
        Image knob = UiArt.NewPicture(range, "Knob", Vector2.zero, Vector2.zero, art.Knob);

        var slider = area.gameObject.AddComponent<Slider>();
        slider.navigation = new Navigation { mode = Navigation.Mode.None };   // 누른 뒤에도 선택되지 않아 글자 키가 막대를 움직이지 않는다
        slider.targetGraphic = knob;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = knob.rectTransform;
        fill.rectTransform.offsetMin = new Vector2(6f - knobHalf, 0f);
        fill.rectTransform.offsetMax = Vector2.zero;
        knob.rectTransform.sizeDelta = new Vector2(56f, 84f - range.sizeDelta.y);
        knob.rectTransform.anchoredPosition = new Vector2(0f, -3f);
        slider.wholeNumbers = true;
        slider.maxValue = VolumeSteps;
        slider.SetValueWithoutNotify(Mathf.Round(value * VolumeSteps));
        ShowPercent();
        slider.onValueChanged.AddListener(step =>
        {
            set(step / VolumeSteps);
            ShowPercent();
        });

        void ShowPercent() => percent.text = Mathf.RoundToInt(slider.value * 100f / VolumeSteps) + "%";
    }

    // 자리보다 긴 글은 글자를 줄인다 (영어 Sound Volume)
    private void Fit(Text text)
    {
        text.fontSize = fontSize;
        float room = text.rectTransform.rect.width - 20f;
        if (text.preferredWidth > room)
            text.fontSize = Mathf.FloorToInt(fontSize * room / text.preferredWidth);
    }

    private Text CreateText(string textName, Vector2 position, float width, TextAnchor anchor)
    {
        Text text = TempUi.CreateText(transform, textName, position, new Vector2(width, RowHeight), fontSize, anchor);
        text.color = textColor;
        if (font != null)
            text.font = font;
        return text;
    }

    private GameObject ButtonRow(string rowName)
    {
        var row = new GameObject(rowName, typeof(RectTransform));
        row.transform.SetParent(transform, false);
        ((RectTransform)row.transform).anchoredPosition = new Vector2(0f, -Size.y / 2f + 46f);
        return row;
    }

    // 플레이테스트 화면의 버튼 모양. 게임 중 화면의 설정 버튼(PlaytestView)도 같은 것을 쓴다.
    public static Button CreateButton(Transform parent, string label, Vector2 position, Vector2 size, Color color, Sprite shape, Font font, int fontSize, Action click)
    {
        Text text = TempUi.CreateButton(parent, label, position, size, fontSize, () =>
        {
            // 누른 버튼이 선택된 채 남으면 다음 Enter(확정)가 그 버튼을 또 누른다.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            click();
        });
        text.color = ButtonTextColor;
        text.fontStyle = FontStyle.Bold;
        text.rectTransform.anchoredPosition += new Vector2(-2f, 4f);   // 그림의 오른쪽과 아래는 그늘이다
        if (font != null)
            text.font = font;

        var button = text.GetComponentInParent<Button>();
        button.gameObject.AddComponent<HoverSound>();
        button.image.color = color;
        UiArt.Slice(button.image, shape);
        ColorBlock colors = button.colors;   // 마우스를 올리면 밝게, 누르면 어둡게
        colors.normalColor = new Color(0.85f, 0.85f, 0.85f);
        colors.selectedColor = colors.normalColor;
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.6f, 0.6f, 0.6f);
        button.colors = colors;
        return button;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 플레이테스트 설정창의 내용 (기획서 3.3). 마우스로 고른다:
//   Music    < Bossa Nova >   < Cafe 1 >
//   Counter  < Sand >
//   Language < 한국어 >
//        [Start]  또는  [Continue]  [New Game]   (시작 전. 하던 곳이 있으면 둘)
//      [Resume]  [Retry]  [Quit]            (게임 중, Esc)
// 고르기만 한다. 고른 값의 주인은 TypingMusic(음악), CounterSkins(스킨), GameText(언어)이고 저장도 거기서 한다.
// PlaytestView가 만들고, 설정 화면이나 게임 중 설정창일 때만 켠다.
// TODO(임시): 임시 판 (구현 중 결정 2026-12-22)
public class PlaytestSettings : MonoBehaviour
{
    private const float RowHeight = 80f;
    private const float ArrowSize = 64f;
    private const float NameWidth = 290f;
    private const float LabelWidth = 215f;
    private const float Gap = 36f;

    private static readonly Vector2 Size = new Vector2(LabelWidth + (ArrowSize * 2f + NameWidth) * 2f + Gap, 426f);
    public static readonly Color ButtonColor = new Color(0.52f, 0.33f, 0.17f);
    private static readonly Color StartColor = new Color(0.36f, 0.65f, 0.21f);
    private static readonly Color QuitColor = new Color(0.8f, 0.29f, 0.2f);
    private static readonly Color ButtonTextColor = new Color(0.98f, 0.93f, 0.8f);

    private Font font;
    private int fontSize;
    private Color textColor;
    private Text genreText;
    private Text trackText;
    private readonly List<GameObject> trackArrows = new List<GameObject>();   // 고를 다른 곡이 있을 때만 보인다
    private Text skinText;
    private Text languageText;
    private readonly List<(Text text, string key)> words = new List<(Text, string)>();   // 언어가 바뀌면 다시 쓸 글
    private PlaytestRun run;
    private UiArt art;
    private GameObject beforeButtons;   // 시작 전: Start, 하던 곳이 있으면 Continue와 New Game
    private Button startButton;
    private Button newGameButton;
    private GameObject inGameButtons;   // 게임 중: Resume, Retry, Quit
    private TypingMusic music;
    private CounterSkins skins;

    public static PlaytestSettings Create(Transform parent, Font font, int fontSize, Color textColor, PlaytestRun run, UiArt art)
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
        settings.run = run;
        settings.art = art;
        settings.Build();
        return settings;
    }

    public void ShowButtons(bool inGame)
    {
        beforeButtons.SetActive(!inGame);
        inGameButtons.SetActive(inGame);
        bool saved = run.SavedRound > 0;
        startButton.GetComponentInChildren<Text>().text = GameText.Get(saved ? "button.continue" : "button.start");
        ((RectTransform)startButton.transform).anchoredPosition = saved ? new Vector2(-170f, 0f) : Vector2.zero;
        newGameButton.gameObject.SetActive(saved);
    }

    private void Build()
    {
        music = TypingMusic.Active;
        skins = CounterSkins.Active;

        float left = -Size.x / 2f;
        float first = left + LabelWidth;
        float second = first + ArrowSize * 2f + NameWidth + Gap;
        float musicY = Size.y / 2f - RowHeight / 2f;
        float skinY = musicY - RowHeight - 16f;

        float languageY = skinY - RowHeight - 16f;

        Label("settings.music", left, musicY);
        genreText = Stepper(first, musicY, direction => { if (music != null) music.StepGenre(direction); });
        trackText = Stepper(second, musicY, direction => { if (music != null) music.StepTrack(direction); }, trackArrows);
        Label("settings.counter", left, skinY);
        skinText = Stepper(first, skinY, StepSkin);
        Label("settings.language", left, languageY);
        languageText = Stepper(first, languageY, GameText.Step);

        var big = new Vector2(300f, 92f);
        beforeButtons = ButtonRow("BeforeButtons");
        startButton = CreateButton(beforeButtons.transform, "Start", Vector2.zero, big, StartColor, art.Button, font, fontSize, run.Continue);
        newGameButton = Button(beforeButtons, "button.new", new Vector2(170f, 0f), ButtonColor, run.NewGame);
        inGameButtons = ButtonRow("InGameButtons");
        Button(inGameButtons, "button.resume", new Vector2(-340f, 0f), StartColor, () => run.SetPaused(false));
        Button(inGameButtons, "button.retry", Vector2.zero, ButtonColor, run.Retry);
        Button(inGameButtons, "button.quit", new Vector2(340f, 0f), QuitColor, run.Quit);

        if (music != null)
            music.Changed += ShowNames;
        if (skins != null)
            skins.Changed += ShowNames;
        GameText.Changed += ShowNames;
        ShowNames();

        Button Button(GameObject row, string key, Vector2 position, Color color, Action click)
        {
            Button button = CreateButton(row.transform, key, position, big, color, art.Button, font, fontSize, click);
            words.Add((button.GetComponentInChildren<Text>(), key));
            return button;
        }
    }

    private void OnDestroy()
    {
        GameText.Changed -= ShowNames;
        if (music != null)
            music.Changed -= ShowNames;
        if (skins != null)
            skins.Changed -= ShowNames;
    }

    private void StepSkin(int direction)
    {
        if (skins == null)
            return;
        skins.Step(direction);
        skins.PlayKey();   // 미리 듣기
    }

    private void ShowNames()
    {
        foreach ((Text text, string key) in words)
            text.text = GameText.Get(key);
        languageText.text = GameText.Get("language.name");
        genreText.text = NameOr(music != null && music.Genre != null ? music.Genre.englishName : null);
        trackText.text = NameOr(music != null && music.Track != null ? music.Track.englishName : null);
        foreach (GameObject arrow in trackArrows)
            arrow.SetActive(music != null && music.HasOtherTracks);
        skinText.text = NameOr(skins != null && skins.Current != null ? skins.Current.EnglishName : null);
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

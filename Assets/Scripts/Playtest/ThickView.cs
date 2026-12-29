using System;
using UnityEngine;
using UnityEngine.UI;

// Shift를 누르고 있는 동안: 통의 글자가 노래지고 "두툼하게" 쪽지가 뜬다. 지금 치면 두툼하게 들어간다는 뜻.
// 보여 주기만 한다. 두툼하게 넣는 일은 조리하는 손(MakingController)이 한다.
public class ThickView : MonoBehaviour
{
    [SerializeField] private MakingController controller;
    [SerializeField] private CounterKeyGrid[] counters = Array.Empty<CounterKeyGrid>();
    [SerializeField] private UiArt art;
    [SerializeField] private Font font;
    [Tooltip("쪽지의 자리 (화면 가운데가 0)")]
    [SerializeField] private Vector2 notePosition = new Vector2(-740f, -330f);   // TODO(임시)

    private GameObject note;
    private Text text;

    private void Awake()
    {
        Image paper = TempUi.CreateImage(transform, "Thick", notePosition, new Vector2(270f, 60f), new Color(1f, 0.85f, 0.3f));
        UiArt.Slice(paper, art.Key);
        text = TempUi.CreateText(paper.transform, "Text", Vector2.zero, new Vector2(270f, 60f), 32, TextAnchor.MiddleCenter);
        text.color = new Color(0.14f, 0.08f, 0.04f);
        if (font != null)
            text.font = font;
        note = paper.gameObject;
        note.SetActive(false);
    }

    private void Update()
    {
        bool on = controller.IsInZone && !controller.HandsOff && controller.HoldingThick;
        if (on == note.activeSelf)
            return;
        text.text = GameText.Get("thick.hold");
        note.SetActive(on);
        foreach (CounterKeyGrid counter in counters)
            counter.ShowThick(on);
    }
}

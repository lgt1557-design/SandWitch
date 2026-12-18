using UnityEngine;

// 대사를 말하는 사람 한 명. 게임 중에 바뀌지 않는다. (기획서 4.1 대화창)
// .yarn 파일에서 "샐리: 안녕" 처럼 쓴 앞부분(yarnName)으로 찾는다.
[CreateAssetMenu(menuName = "SandWitch/Story/Speaker", fileName = "Speaker")]
public class SpeakerData : ScriptableObject
{
    public enum Side { Left, Right }

    [Tooltip(".yarn 파일에서 쓰는 이름 (예: 샐리)")]
    [SerializeField] private string yarnName;
    [Tooltip("이름표에 보이는 이름")]
    [SerializeField] private string displayName;
    [Tooltip("대화창 초상화. 비어 있으면 빈 자리 그림(색 상자)")]
    [SerializeField] private Sprite portrait;
    [Tooltip("초상화가 서는 쪽. 주인공은 왼쪽, 상대는 오른쪽")]
    [SerializeField] private Side side = Side.Right;
    [Tooltip("몸속에서 말해 다른 사람은 못 듣는 목소리(모래). 초상화 없이 모래색 상자와 기울임 글씨")]
    [SerializeField] private bool inner;
    [SerializeField] private Color textColor = new Color(0.24f, 0.16f, 0.09f);

    public string YarnName => yarnName;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? yarnName : displayName;
    public Sprite Portrait => portrait;
    public Side StandSide => side;
    public bool Inner => inner;
    public Color TextColor => textColor;
}

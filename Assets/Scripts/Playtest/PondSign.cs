using TMPro;
using UnityEngine;

// 연못에 세운 점수 팻말 하나(토끼 것, 거북이 것). 몇 바퀴째인지 종이에 쓴다. 보여 주기만 한다. (스테이지 기획서 3장 "숲: 토끼와 거북이")
// 바퀴가 오르면 앞 종이가 위로 넘어가며 새 숫자가 드러나고, 팻말이 살짝 흔들린다. 소리는 ForestSounds가 같은 순간에 낸다.
public class PondSign : MonoBehaviour
{
    [Tooltip("물에 박힌 아래 끝을 축으로 흔들리는 팻말 전체 (물결은 빼고)")]
    [SerializeField] private Transform body;
    [Tooltip("늘 보이는 종이의 숫자")]
    [SerializeField] private TMP_Text number;
    [Tooltip("넘어가는 앞 종이. 위 끝이 축이고, 넘어가는 동안만 켠다")]
    [SerializeField] private Transform turningPage;
    [SerializeField] private TMP_Text turningNumber;

    [Header("한 바퀴를 돌았을 때")]
    [SerializeField, Min(0.01f)] private float turnSeconds = 0.22f;   // TODO(임시)
    [Tooltip("새 숫자가 커졌다 돌아오는 정도")]
    [SerializeField, Min(0f)] private float pop = 0.25f;              // TODO(임시)
    [SerializeField, Min(0.01f)] private float popSeconds = 0.38f;    // TODO(임시)
    [SerializeField, Min(0.01f)] private float swaySeconds = 0.65f;   // TODO(임시)
    [Tooltip("흔들리는 각도")]
    [SerializeField, Min(0f)] private float swayAngle = 4f;           // TODO(임시)

    private int shown;      // 지금 쓰인 바퀴. 0이면 아직 안 썼다
    private float since;    // 마지막으로 오른 뒤 지난 시간(초)
    private float lean;     // 가만히 있을 때의 기울기

    private void Awake() => lean = Mathf.DeltaAngle(0f, body.localEulerAngles.z);

    // 경주장이 꺼지면 잊는다. 다음 경주의 첫 숫자는 넘기지 않고 바로 쓴다.
    private void OnDisable() => shown = 0;

    public void Show(int lap, int laps)
    {
        since += Time.deltaTime;
        if (lap != shown)
        {
            since = shown == 0 ? float.MaxValue : 0f;
            turningNumber.text = number.text;
            number.text = $"{lap}<size=52%><color=#8A6A3C>/{laps}</color></size>";
            shown = lap;
        }

        bool turning = since < turnSeconds;
        turningPage.gameObject.SetActive(turning);
        if (turning)
            turningPage.localScale = new Vector3(1f, Mathf.Cos(since / turnSeconds * Mathf.PI / 2f), 1f);

        float popped = Mathf.Clamp01(since / popSeconds);
        number.transform.localScale = Vector3.one * (1f + pop * Mathf.Sin(popped * Mathf.PI));

        float swayed = Mathf.Clamp01(since / swaySeconds);
        float sway = swayAngle * Mathf.Sin(swayed * Mathf.PI * 5f) * Mathf.Pow(1f - swayed, 1.5f);
        body.localRotation = Quaternion.Euler(0f, 0f, lean + sway);
    }
}

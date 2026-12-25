using UnityEngine;

// 아래에 달린 조각들(Zippy 소스의 별)이 하나씩 번갈아 커졌다 사라지며 반짝인다. 보여 주기만 한다.
public class Twinkle : MonoBehaviour
{
    [Tooltip("한 조각이 한 번 반짝이고 다시 반짝일 때까지(초)")]
    [SerializeField, Min(0.1f)] private float period = 1.1f;   // TODO(임시): 사용자 확인 전
    [Tooltip("그중 보이는 동안의 비율")]
    [SerializeField, Range(0.1f, 1f)] private float litShare = 0.7f;

    private Vector3[] sizes;

    private void Awake()
    {
        sizes = new Vector3[transform.childCount];
        for (int i = 0; i < sizes.Length; i++)
            sizes[i] = transform.GetChild(i).localScale;
    }

    private void Update()
    {
        for (int i = 0; i < sizes.Length; i++)
        {
            float share = Mathf.Repeat(Time.time / period + (float)i / sizes.Length, 1f) / litShare;
            transform.GetChild(i).localScale = sizes[i] * (share < 1f ? Mathf.Sin(share * Mathf.PI) : 0f);
        }
    }
}

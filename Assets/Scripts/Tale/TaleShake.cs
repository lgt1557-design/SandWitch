using UnityEngine;

// 물건이 부서질 때 가게 카메라를 짧게 흔든다. 카메라에 붙인다. 언제 흔들지는 TaleStage가 정한다.
// 카메라의 자리는 AreaCamera의 것이다. 그리기 바로 전에만 옮겼다가 다음 프레임에 되돌려서, 흔들린 자리를 제자리로 잘못 알지 않게 한다.
[DefaultExecutionOrder(100)]   // AreaCamera가 이 프레임의 자리를 정한 뒤
public class TaleShake : MonoBehaviour
{
    [SerializeField, Min(0f)] private float seconds = 0.35f;      // TODO(임시)
    [Tooltip("처음에 흔들리는 폭(m). 점점 줄어든다")]
    [SerializeField, Min(0f)] private float distance = 0.28f;     // TODO(임시)
    [Tooltip("1초에 오가는 횟수")]
    [SerializeField, Min(0f)] private float perSecond = 17f;      // TODO(임시)

    private float left;
    private Vector3 moved;   // 지금 옮겨 놓은 만큼

    public void Hit() => left = seconds;

    private void Update() => PutBack();

    private void LateUpdate()
    {
        if (left <= 0f)
            return;
        left -= Time.deltaTime;
        float size = distance * Mathf.Clamp01(left / seconds), turn = left * perSecond * Mathf.PI * 2f;
        moved = transform.right * (Mathf.Sin(turn) * size) + transform.up * (Mathf.Cos(turn * 0.8f) * size * 0.6f);
        transform.position += moved;
    }

    private void OnDisable() => PutBack();

    private void PutBack()
    {
        transform.position -= moved;
        moved = Vector3.zero;
    }
}

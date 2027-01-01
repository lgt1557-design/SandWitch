using DG.Tweening;
using UnityEngine;

// 바 위의 팁 항아리: 산 다음 날부터 놓이고, 팁을 받을 때마다 통통 튄다. 튀는 순간을 알린다(소리는 ShopCueSounds).
public class TipJarView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private ShopItem item;
    [Tooltip("바 위에 놓은 항아리의 모형. 이 물체와 달라야 한다(꺼지면 다시 켤 수 없다)")]
    [SerializeField] private Transform jar;
    [Tooltip("팁을 받을 때 튀는 크기와 시간(초)")]
    [SerializeField] private Vector3 punch = new Vector3(0.18f, -0.14f, 0.18f);   // TODO(임시)
    [SerializeField, Min(0.01f)] private float punchSeconds = 0.3f;               // TODO(임시)

    public event System.Action Tipped;   // 팁이 들어와 항아리가 튄다

    private int shownTips;

    private void OnDestroy() => jar.DOKill();

    private void LateUpdate()
    {
        jar.gameObject.SetActive(day.IsInUse(item));
        int tips = run.Ledger.Tips;
        if (tips > shownTips && jar.gameObject.activeSelf)
        {
            jar.DOKill(true);
            jar.DOPunchScale(Vector3.Scale(jar.localScale, punch), punchSeconds, 2, 0.5f);
            Tipped?.Invoke();
        }
        shownTips = tips;   // 새 날에는 0으로 돌아간다
    }
}

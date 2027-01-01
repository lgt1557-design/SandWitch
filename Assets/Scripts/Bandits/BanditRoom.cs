using System;
using UnityEngine;

// 강도단을 먹이는 동안의 가게 안: 숲처럼 상을 마주 보므로, 내려다볼 때 쓰는 낮은 벽 대신 높은 벽을 세우고 손님 탁자 대신 긴 상을 놓는다. 끝나면 되돌린다.
// 보여 주기만 한다. 물건을 끄지 않고 그리기만 바꿔서, 가게의 크기와 가구를 맡은 부품은 그대로 돈다.
public class BanditRoom : MonoBehaviour
{
    [SerializeField] private BanditRun run;
    [Tooltip("강도단이 앉는 긴 상")]
    [SerializeField] private GameObject table;
    [Tooltip("먹이는 동안에만 그릴 것 (높은 벽, 마루, 등)")]
    [SerializeField] private Renderer[] shown = Array.Empty<Renderer>();
    [Tooltip("먹이는 동안 그리지 않을 것들의 부모 (낮은 벽, 첫 줄의 손님 탁자, 모래)")]
    [SerializeField] private Transform[] hidden = Array.Empty<Transform>();

    private bool isSet;

    private void LateUpdate()
    {
        if (isSet != run.IsPlaying)
            Set(run.IsPlaying);
    }

    private void Set(bool on)
    {
        isSet = on;
        table.SetActive(on);
        foreach (Renderer part in shown)
            part.enabled = on;
        foreach (Transform parent in hidden)
            foreach (Renderer part in parent.GetComponentsInChildren<Renderer>(true))
                part.forceRenderingOff = on;
    }
}

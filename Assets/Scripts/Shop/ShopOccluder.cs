using System.Collections.Generic;
using UnityEngine;

// 카메라와 플레이어 사이를 가리는 물체를 반투명하게 바꾸고, 비키면 되돌린다.
// 매장을 걸을 때만 한다. 구역에 들어가면 모두 되돌린다.
public class ShopOccluder : MonoBehaviour
{
    [SerializeField] private PlayerMover player;
    [SerializeField] private Material fadedMaterial;
    [Tooltip("플레이어 주변을 이만큼 넉넉하게 검사한다(m)")]
    [SerializeField, Min(0.01f)] private float checkRadius = 0.6f;

    private readonly Dictionary<Renderer, Material> faded = new Dictionary<Renderer, Material>();   // 반투명해진 물체 → 원래 재질
    private readonly HashSet<Renderer> blocking = new HashSet<Renderer>();
    private readonly List<Renderer> cleared = new List<Renderer>();

    private void LateUpdate()
    {
        blocking.Clear();
        if (player.enabled)
            FindBlocking();

        foreach (Renderer target in blocking)
        {
            if (faded.ContainsKey(target))
                continue;
            faded.Add(target, target.sharedMaterial);
            target.sharedMaterial = fadedMaterial;
        }

        cleared.Clear();
        foreach (Renderer target in faded.Keys)
            if (!blocking.Contains(target))
                cleared.Add(target);
        foreach (Renderer target in cleared)
        {
            target.sharedMaterial = faded[target];
            faded.Remove(target);
        }
    }

    private void FindBlocking()
    {
        Vector3 toPlayer = player.transform.position + Vector3.up - transform.position;
        // 플레이어 바로 앞에서 멈춘다. 끝까지 가면 바닥까지 걸린다.
        float distance = toPlayer.magnitude - checkRadius * 2f;
        foreach (RaycastHit hit in Physics.SphereCastAll(transform.position, checkRadius, toPlayer, distance))
            if (hit.collider.TryGetComponent(out Renderer target))
                blocking.Add(target);
    }
}

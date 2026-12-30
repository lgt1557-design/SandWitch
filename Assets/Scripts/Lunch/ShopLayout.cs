using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 가게의 모습. 크기마다 보이는 벽과 바닥, 문과 손님이 드나드는 길의 자리, 고치기 전의 낡은 재질을 안다. 언제 커지고 고쳐지는지는 모른다: 아침마다 ShopDay가 알려 준다. (Docs/가게_초안.md 9장)
// 평판의 단계와는 다른 것이다. 크기는 목수에게 산다(ShopItem.Wider).
public class ShopLayout : MonoBehaviour
{
    [Serializable]
    public class Size
    {
        public string name = "";
        [Tooltip("이 크기에서만 보이는 것 (벽, 문 앞, 막는 상자, 벽등). 여러 크기에 함께 넣어도 된다")]
        public GameObject[] shown = Array.Empty<GameObject>();
    }

    [Serializable]
    public class Mover
    {
        public Transform what;
        [Tooltip("크기마다의 자리(월드). sizes와 같은 순서")]
        public Vector3[] at = Array.Empty<Vector3>();
    }

    // 모델은 그대로 두고 재질만 바꾼다. 낡은 가게는 가장 작은 크기에만 있다: 다 고쳐야 넓힐 수 있다
    [Serializable]
    public class Surface
    {
        public ShopPart part;
        public Renderer shape;
        public Material mended, worn;
    }

    [Tooltip("작은 것부터")]
    [SerializeField] private Size[] sizes = Array.Empty<Size>();
    [Tooltip("크기에 따라 자리가 바뀌는 것 (문, 손님의 길)")]
    [SerializeField] private Mover[] movers = Array.Empty<Mover>();

    [Tooltip("고치기 전에 낡아 보이는 것 (메뉴 '가게 크기를 씬에 넣기'가 채운다)")]
    [SerializeField] private Surface[] surfaces = Array.Empty<Surface>();

    public int Now { get; private set; }   // 0이 가장 작다
    public int Largest => sizes.Length - 1;

    public void SetSize(int size)
    {
        Now = Mathf.Clamp(size, 0, Largest);
        var shown = new HashSet<GameObject>(sizes[Now].shown);
        foreach (GameObject piece in sizes.SelectMany(each => each.shown).Distinct())
            piece.SetActive(shown.Contains(piece));
        foreach (Mover mover in movers)
            mover.what.position = mover.at[Now];
    }

    public void SetMended(ShopPart mended)
    {
        foreach (Surface surface in surfaces)
            surface.shape.sharedMaterial = mended.HasFlag(surface.part) ? surface.mended : surface.worn;
    }
}

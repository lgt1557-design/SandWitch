using System;
using UnityEngine;

// 직원의 색 번호마다 모형에 입힐 재질. 서빙 직원과 조리 직원이 하나씩 가진다. 번호는 ShopWorker가 가지고 저장된다.
// 재질의 색을 곱하지 않고 그림을 따로 쓴다. 곱하면 눈의 흰자와 거북이의 살까지 함께 물든다. (Docs/이어하기/직원색_넘겨주기.md)
[Serializable]
public class StaffColors
{
    [Serializable]
    private class Look
    {
        [Tooltip("모형의 재질 칸과 같은 차례 (몸, 얼굴)")]
        public Material[] materials = new Material[0];
    }

    [Tooltip("색 번호 차례. 비우면 모형의 원래 색으로 보인다")]
    [SerializeField] private Look[] looks = new Look[0];

    public void Wear(Component body, int color)
    {
        if (looks.Length > 0)
            body.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterials = looks[color % looks.Length].materials;
    }
}

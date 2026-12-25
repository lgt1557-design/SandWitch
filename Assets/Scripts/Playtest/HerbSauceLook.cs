using System;
using System.Collections.Generic;
using UnityEngine;

// 4라운드 약초 소스 두 가지의 생김새 (게임 중에 안 변함). 약초는 재료가 아니라서 SandwichLook·BinFoodLook에 섞지 않는다.
// 모형은 Docs/Art/모델/만들기/herbsauces_export.py가 만든다 (Food_Herbs.fbx). 자리는 프리팹 안에서 맞춘다.
[CreateAssetMenu(menuName = "Making/Herb Sauce Look")]
public class HerbSauceLook : ScriptableObject
{
    [Serializable]
    public class Sauce
    {
        public Herb herb;
        [Tooltip("통에 담긴 모습. 원점이 통의 원점")]
        public GameObject bin;
        [Tooltip("뿌린 모습. 원점이 아래 빵 자른 면의 가운데")]
        public GameObject spread;
        [Tooltip("덮은 뒤 흘러내린 모습. 원점이 아래 빵 자른 면의 가운데")]
        public GameObject drip;
    }

    [SerializeField] private List<Sauce> sauces = new List<Sauce>();

    public IReadOnlyList<Sauce> Sauces => sauces;

    public Sauce Find(Herb herb) => sauces.Find(sauce => sauce.herb == herb);
}

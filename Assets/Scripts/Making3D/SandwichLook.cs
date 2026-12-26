using System;
using System.Collections.Generic;
using UnityEngine;

// 3D 샌드위치의 모양 데이터 (게임 중에 안 변함). 모형은 Docs/Art/모델/만들기/basicfoods_export.py가 만든다 (Food_Basic.fbx).
// 자리 값(높이·깊이)은 모형과 같은 값이라 모형을 다시 만들지 않으면 건드리지 않는다.
// 시간 값은 플레이 테스트로 바꾼다.
[CreateAssetMenu(menuName = "Making/Sandwich Look")]
public class SandwichLook : ScriptableObject
{
    [Serializable]
    public class Piece
    {
        public IngredientData ingredient;
        [Tooltip("키 한 번에 올라가는 한 몫의 모형. 빵의 앞뒤를 채운다")]
        public Mesh mesh;
        [Tooltip("비우면 공용 재질. 조각이 아주 작은 재료는 외곽선이 가는 재질을 쓴다")]
        public Material material;
        [Tooltip("TODO(임시): 모형이 없는 재료는 비슷한 모형에 색만 입힌다")]
        public Color tint = Color.white;
        [Tooltip("빵 자른 면에서 이 재료 층까지의 높이(m)")]
        public float height;
        [Tooltip("앞뒤 자리(m). +가 앞")]
        public float depth;
        [Tooltip("같은 재료끼리의 간격(m). 많으면 좁아진다")]
        [Min(0f)] public float spacing = 0.15f;
        [Tooltip("다 구우면 넓게 퍼지는 정도 (치즈가 녹음)")]
        [Min(0.5f)] public float meltSpread = 1f;
    }

    [Serializable]
    public class BreadShape
    {
        public BreadData bread;
        public Mesh bottom;
        public Mesh top;
    }

    [Header("모형")]
    [Tooltip("빵 종류마다의 모형. 목록에 없는 빵은 첫 번째 모형을 쓴다")]
    [SerializeField] private List<BreadShape> breads = new List<BreadShape>();
    [SerializeField] private Material rawMaterial;
    [SerializeField] private Material toastedMaterial;
    [Tooltip("굽는 중: 굽기 전 위에 구운 그림을 점점 진하게 겹친다 (투명)")]
    [SerializeField] private Material toastFadeMaterial;
    [SerializeField] private List<Piece> pieces = new List<Piece>();

    [Header("빵 모양 (모형과 같은 값)")]
    [SerializeField] private float halfWidth = 0.09f;
    [Tooltip("두 빵이 맞닿는 모서리의 높이: 펼쳤을 때 / 덮었을 때")]
    [SerializeField] private float openHeight = 0.054f;
    [SerializeField] private float closedHeight = 0.136f;
    [Tooltip("펼쳤을 때 위 빵이 앞을 보게 기운 각도")]
    [SerializeField] private float openAngle = 17f;
    [SerializeField] private float closedAngle = 173f;
    [Tooltip("두 빵이 겹치는 폭. 잇는 띠 없이 바로 맞닿는다 (2026-12-24)")]
    [SerializeField] private float joinOverlap = 0.006f;
    [SerializeField] private float vegBase = 0.054f;
    [SerializeField] private float maxSpan = 0.44f;
    [Tooltip("덮은 뒤 흘러내리는 약초 소스의 위쪽 끝 높이(m). 아래 빵 자른 면에서 잰다")]
    [SerializeField] private float dripTop = 0.066f;

    [Header("움직임")]
    [Tooltip("떠 있는 재료 중 가장 낮은 줄의 높이(m). 그 구역 맨 위 층에서 잰다")]
    [SerializeField] private float floatHeight = 0.06f;
    [Tooltip("떠 있는 재료는 종류마다 한 줄씩 높이가 다르다. 줄 사이 간격(m)")]
    // TODO(임시): 사용자 확인 전
    [SerializeField] private float floatTierGap = 0.035f;
    [Tooltip("순서가 있는 주문(1·2단계)은 누른 순서대로 쌓인다. 한 장마다 올라가는 높이(m)")]
    // TODO(임시): 사용자 확인 전
    [SerializeField] private float orderedLayerGap = 0.004f;
    [SerializeField] private float popSeconds = 0.14f;
    [Tooltip("Enter 때 재료끼리 떨어지는 시간차")]
    [SerializeField] private float dropStagger = 0.05f;
    [SerializeField] private float dropSeconds = 0.24f;
    [Tooltip("위 빵이 접혀 덮이는 시간 (기획서 4.2: 약 0.4초)")]
    [SerializeField] private float foldSeconds = 0.4f;
    [Tooltip("덮인 뒤 눌렸다 멈추는 시간 (기획서 4.2: 약 0.4초)")]
    [SerializeField] private float settleSeconds = 0.4f;
    [Header("다른 곳으로 보내기 (기획서 4.2)")]
    [Tooltip("Enter 뒤 빵과 재료가 옆으로 비키는 시간")]
    [SerializeField] private float slideSeconds = 0.25f;
    [Tooltip("비킨 뒤 재료가 떨어지기 전까지 멈추는 시간. 비키기와 쌓기가 따로 보이게 한다. TODO(임시): 플레이 테스트로 정한다")]
    [SerializeField, Min(0f)] private float slidePauseSeconds = 0.15f;
    [Tooltip("90도 돌며 작아지는 시간")]
    [SerializeField] private float turnSeconds = 0.3f;
    [Tooltip("다음 곳까지 날아가는 시간")]
    [SerializeField] private float flySeconds = 0.6f;
    [Tooltip("날지 않고 조리대 위를 미끄러져 나갈 때 걸리는 시간(초). 튜토리얼")]
    [SerializeField, Min(0.01f)] private float slideOutSeconds = 0.4f;   // TODO(임시)
    [Tooltip("미끄러져 나가기 전에 반대쪽으로 움츠리는 거리(m)")]
    [SerializeField, Min(0f)] private float slideOutPullBack = 0.06f;   // TODO(임시)
    [Tooltip("미끄러져 나가기 전에 움츠리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float slideOutPullSeconds = 0.14f;   // TODO(임시)
    [Tooltip("날아갈 때 그리는 포물선 높이(m)")]
    [SerializeField] private float flyHeight = 0.4f;
    [Tooltip("옮길 때와 화덕 안에서의 크기 (도마 위 = 1)")]
    // TODO(임시): 사용자 확인 전
    [SerializeField, Range(0.5f, 1f)] private float travelScale = 0.85f;

    [Header("마녀가 베어 먹기")]
    [Tooltip("입 모양 자국이 있는 셰이더 (Sandwich/Toon Prop Bitten). 한 입 먹으면 바꿔 끼운다")]
    [SerializeField] private Shader bittenShader;
    [Tooltip("베어 문 자리로 보이는 빵 속살")]
    [SerializeField] private Color crumbColor = new Color(0.984f, 0.906f, 0.745f);

    [Header("굽기")]
    [Tooltip("구운 그림에 곱하는 색. 굽기 차이를 더 진하게 보이게 한다")]
    // TODO(임시): 구운 그림이 조명에 묻혀 옅어서 곱한다. 값은 사용자 확인 전
    [SerializeField] private Color toastTint = new Color(0.82f, 0.68f, 0.55f);
    [Tooltip("다 탄 색")]
    [SerializeField] private Color burntColor = new Color(0.3f, 0.2f, 0.15f);

    public Material RawMaterial => rawMaterial;
    public Material ToastedMaterial => toastedMaterial;
    public Material ToastFadeMaterial => toastFadeMaterial;
    public float HalfWidth => halfWidth;
    public float OpenHeight => openHeight;
    public float ClosedHeight => closedHeight;
    public float OpenAngle => openAngle;
    public float ClosedAngle => closedAngle;
    public float JoinOverlap => joinOverlap;
    public float VegBase => vegBase;
    public float MaxSpan => maxSpan;
    public float DripTop => dripTop;
    public float FloatHeight => floatHeight;
    public float FloatTierGap => floatTierGap;
    public float OrderedLayerGap => orderedLayerGap;
    public float PopSeconds => popSeconds;
    public float DropStagger => dropStagger;
    public float DropSeconds => dropSeconds;
    public float FoldSeconds => foldSeconds;
    public float SettleSeconds => settleSeconds;
    public float SlideSeconds => slideSeconds;
    public float SlidePauseSeconds => slidePauseSeconds;
    public float TurnSeconds => turnSeconds;
    public float FlySeconds => flySeconds;
    public float SlideOutSeconds => slideOutSeconds;
    public float SlideOutPullBack => slideOutPullBack;
    public float SlideOutPullSeconds => slideOutPullSeconds;
    public float FlyHeight => flyHeight;
    public float TravelScale => travelScale;
    public Shader BittenShader => bittenShader;
    public Color CrumbColor => crumbColor;
    public Color ToastTint => toastTint;
    public Color BurntColor => burntColor;

    public BreadShape ShapeOf(BreadData bread) => breads.Find(shape => shape.bread == bread) ?? breads[0];

    public Piece Find(IngredientData ingredient) => pieces.Find(piece => piece.ingredient == ingredient);

    // 그 구역 재료 중 가장 높은 층의 높이 (빵 자른 면 기준)
    public float TopOf(ZoneType zone)
    {
        float top = 0f;
        foreach (Piece piece in pieces)
            if (piece.ingredient != null && piece.ingredient.Zone == zone)
                top = Mathf.Max(top, piece.height);
        return top;
    }
}

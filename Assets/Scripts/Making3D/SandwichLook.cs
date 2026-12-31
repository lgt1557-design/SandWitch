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
        [Tooltip("낮을수록 아래에 놓는 재료. 직원이 쌓는 차례에 쓴다")]
        public float height;
        [Tooltip("앞뒤 자리(m). +가 앞")]
        public float depth;
        [Tooltip("한 몫을 빵에 맞게 키우는 정도 (길이, 두께, 폭)")]
        public Vector3 size = Vector3.one;
        [Tooltip("한 몫에 모형을 몇 개 이어 놓나")]
        [Min(1)] public int copies = 1;
        [Tooltip("이어 놓은 모형 사이의 거리(m)")]
        [Min(0f)] public float copyGap = 0.14f;
        [Tooltip("다음에 올라오는 재료를 이만큼 띄운다(m)")]
        [Min(0f)] public float thickness = 0.012f;
        [Tooltip("아래 재료의 울퉁불퉁한 윗면에 파묻히지 않게 띄우는 높이(m)")]
        [Min(0f)] public float lift;
        [Tooltip("놓지 않고 왼쪽부터 발린다 (에그마요, 참치, 소스)")]
        public bool smear;
        [Tooltip("한 몫이 빵 전체를 지난다 (소스 줄)")]
        public bool wholeBread;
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

    private const float CopyWobble = 0.003f;
    private readonly Dictionary<(Piece piece, bool whole), Mesh> portions = new Dictionary<(Piece, bool), Mesh>();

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
    [Tooltip("덮은 뒤 흘러내리는 약초 소스의 위쪽 끝 높이(m). 아래 빵 자른 면에서 잰다")]
    [SerializeField] private float dripTop = 0.066f;

    [Header("움직임")]
    [Tooltip("같은 재료를 몇 번 치면 빵 한 줄이 차나. 왼쪽부터 채우고, 넘으면 윗줄로 올라간다 (사용자가 고름 2026-12-31)")]
    [SerializeField, Min(1)] private int columns = 2;
    [Tooltip("한 자리에서 옆자리까지(m)")]
    [SerializeField, Min(0f)] private float columnGap = 0.27f;                // TODO(임시)
    [Tooltip("재료가 아무리 많아도 이보다 높이 쌓지 않는다(m): 위 빵(고기) / 아래 빵(야채)")]
    [SerializeField] private Vector2 highest = new Vector2(0.05f, 0.075f);    // TODO(임시)
    [Tooltip("재료가 이만큼 위에서 떨어져 놓인다(m)")]
    [SerializeField, Min(0f)] private float dropHeight = 0.12f;               // TODO(임시)
    [SerializeField] private float popSeconds = 0.14f;
    [Tooltip("재료 하나가 떨어져 놓이거나 발리는 시간")]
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
    public float DripTop => dripTop;
    public int Columns => columns;
    public float ColumnGap => columnGap;
    public float HighestOf(ZoneType zone) => zone == ZoneType.Meat ? highest.x : highest.y;
    public float DropHeight => dropHeight;
    public float PopSeconds => popSeconds;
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

    private void OnValidate() => portions.Clear();   // 크기를 고치면 다시 만든다

    // 한 몫의 모형: 재료 모형을 빵에 맞게 키우고 이어 붙인 것. 가운데가 0이다. 한 번 만들어 돌려쓴다.
    // whole: 빵 한 줄을 다 덮게 자리 수만큼 더 이어 붙인다.
    public Mesh PortionOf(Piece piece, bool whole)
    {
        if (portions.TryGetValue((piece, whole), out Mesh portion) && portion != null)
            return portion;
        Bounds one = piece.mesh.bounds;
        var parts = new CombineInstance[whole ? piece.copies * columns : piece.copies];
        float gap = whole ? columnGap / piece.copies : piece.copyGap;
        for (int i = 0; i < parts.Length; i++)
        {
            float x = ((parts.Length - 1) * 0.5f - i) * gap;
            float z = (i % 2 == 0 ? 1f : -1f) * (parts.Length > 1 ? CopyWobble : 0f);   // 겹친 자리가 깜빡이지 않게
            parts[i].mesh = piece.mesh;
            parts[i].transform = Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.identity, piece.size)
                                 * Matrix4x4.Translate(new Vector3(-one.center.x, 0f, -one.center.z));
        }
        portion = new Mesh { name = piece.mesh.name + " (한 몫)", hideFlags = HideFlags.DontSave };
        portion.CombineMeshes(parts, mergeSubMeshes: true);
        return portions[(piece, whole)] = portion;
    }
}

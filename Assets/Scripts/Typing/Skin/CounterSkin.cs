using UnityEngine;

// 조리대 스킨 하나: 모양은 그대로 두고 재질과 소리만 바꾼다. (기획서 4.16)
// 낮(제조·포장·손질)과 밤(전투)의 키 격자가 같은 스킨을 쓴다.
[CreateAssetMenu(fileName = "NewCounterSkin", menuName = "Sandwich/Counter Skin")]
public class CounterSkin : ScriptableObject
{
    [SerializeField] private string displayName;

    [Header("모습")]
    [Tooltip("3D 조리대(몸통·통·뚜껑) 재질. 비우면 모형의 원래 재질")]
    [SerializeField] private Material counterMaterial;
    [Tooltip("3D 조리대 윗면 도마 재질. 비우면 조리대 재질과 같게")]
    [SerializeField] private Material boardMaterial;
    [Tooltip("화면 키 격자(손질·전투)의 열린 칸 색")]
    [SerializeField] private Color cellColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    [Header("소리")]
    [Tooltip("맞는 키. 여러 개면 번갈아 낸다 (연타해도 귀가 덜 피곤하게)")]
    [SerializeField] private AudioClip[] keySounds = new AudioClip[0];
    [Tooltip("틀린 키: 막히는 느낌")]
    [SerializeField] private AudioClip wrongSound;
    [Tooltip("확정(Enter로 완성됐을 때): 키 소리보다 조금 더 긴 소리")]
    [SerializeField] private AudioClip confirmSound;
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;   // TODO(임시): 플레이 테스트로 조정
    [Tooltip("낼 때마다 높이를 이만큼 안에서 흔든다 (0.06 = ±6%)")]
    [SerializeField, Range(0f, 0.3f)] private float pitchJitter = 0.06f;   // TODO(임시)

    public string DisplayName => displayName;
    public Material CounterMaterial => counterMaterial;
    public Material BoardMaterial => boardMaterial != null ? boardMaterial : counterMaterial;
    public Color CellColor => cellColor;
    public AudioClip[] KeySounds => keySounds;
    public AudioClip WrongSound => wrongSound;
    public AudioClip ConfirmSound => confirmSound;
    public float Volume => volume;
    public float PitchJitter => pitchJitter;
}

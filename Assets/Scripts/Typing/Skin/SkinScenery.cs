using System;
using UnityEngine;

// 스킨에 딸린 바깥 풍경(바다 스킨 = 해변). 잘 칠수록 단계가 올라가며 가게가 이 풍경으로 바뀐다. (기획서 4.16)
[CreateAssetMenu(fileName = "NewSkinScenery", menuName = "Sandwich/Skin Scenery")]
public class SkinScenery : ScriptableObject
{
    [Serializable]
    public class Stage
    {
        public Texture2D picture;
        [Tooltip("이 단계에 막 들어왔을 때 풍경이 보이는 정도. 0 = 가게만, 1 = 풍경만")]
        [Range(0f, 1f)] public float strength;
    }

    [Tooltip("0번 = 평소 가게. 단계 기준은 음악과 같은 것을 쓴다")]
    [SerializeField] private Stage[] stages = new Stage[0];
    [Tooltip("다음 단계로 가는 동안 다음 단계 진하기의 어디까지 미리 비치나. 나머지는 단계가 바뀔 때 한 번에")]
    [SerializeField, Range(0f, 1f)] private float previewShare = 0.5f;   // TODO(임시)

    [Header("소리")]
    [Tooltip("계속 도는 소리(파도). 풍경이 진할수록 커진다")]
    [SerializeField] private AudioClip loopSound;
    [SerializeField, Range(0f, 1f)] private float loopVolume = 0.8f;     // TODO(임시)
    [Tooltip("가끔 나는 소리(갈매기). 단계가 올라가는 순간에도 한 번")]
    [SerializeField] private AudioClip[] callSounds = new AudioClip[0];
    [SerializeField, Range(0f, 1f)] private float callVolume = 0.5f;     // TODO(임시)
    [Tooltip("이 단계부터 가끔 난다")]
    [SerializeField, Min(1)] private int callsFromStage = 2;
    [Tooltip("가끔 나는 간격(초): 이 둘 사이에서 무작위")]
    [SerializeField] private Vector2 callEvery = new Vector2(9f, 18f);   // TODO(임시)

    public AudioClip LoopSound => loopSound;
    public float LoopVolume => loopVolume;
    public AudioClip[] CallSounds => callSounds;
    public float CallVolume => callVolume;
    public int CallsFromStage => callsFromStage;
    public Vector2 CallEvery => callEvery;

    // 이 단계에서 보일 그림. 비어 있으면 다음 단계의 그림(0단계에서 미리 비치는 것)
    public Texture2D PictureOf(int stage)
    {
        for (int i = Clamp(stage); i >= 0 && i < stages.Length; i++)
            if (stages[i].picture != null)
                return stages[i].picture;
        return null;
    }

    public float StrengthOf(int stage, float progress)
    {
        if (stages.Length == 0)
            return 0f;
        float now = stages[Clamp(stage)].strength;
        return Mathf.Lerp(now, stages[Clamp(stage + 1)].strength, progress * previewShare);
    }

    private int Clamp(int stage) => Mathf.Clamp(stage, 0, stages.Length - 1);
}

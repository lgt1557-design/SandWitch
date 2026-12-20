using System;
using System.Collections.Generic;
using UnityEngine;

// 곡 하나(B 방식: 빠르기별 파일을 마디에 맞춰 바꿔 튼다). 게임 중에 안 바뀌는 데이터. (기획서 4.16)
// 파일은 원곡 하나를 음 높이는 그대로, 빠르기만 바꿔 만든다. 모든 파일은 첫 마디의 첫 박에서 시작하고 같은 마디 수만큼 돌아야 한다.
[CreateAssetMenu(fileName = "NewMusicTrack", menuName = "Sandwich/Music Track")]
public class MusicTrack : ScriptableObject
{
    [Serializable]
    public class Variant
    {
        public AudioClip clip;
        [Tooltip("원곡 대비 빠르기. 1 = 원곡, 1.2 = 20% 빠름")]
        [Min(0.1f)] public float tempo = 1f;
    }

    [Tooltip("설정창에 보이는 곡 이름")]
    public string displayName = "곡";
    [Tooltip("원곡(빠르기 1)의 BPM")]
    [Min(1f)] public float bpm = 110f;
    [Min(1)] public int beatsPerBar = 4;
    [Tooltip("원곡의 마디 수(한 바퀴). 모든 빠르기 파일이 같은 마디 수여야 같은 자리에서 이어진다")]
    [Min(1)] public int bars = 32;

    [Tooltip("빠르기별 파일. 들어 보며 고르려고 여러 개를 둔다")]
    public List<Variant> variants = new List<Variant>();

    [Tooltip("단계마다 쓸 파일(위 목록의 번호). 0 = 보통, 1 = 빠름, 2 = 최고. Play 중에 바꿔 들어 볼 수 있다")]
    public int[] stageVariants = { 0, 2, 4 };   // TODO(임시): 들어 보고 정한다

    public int TotalBeats => bars * beatsPerBar;

    public Variant ForStage(int stage)
    {
        if (variants.Count == 0 || stageVariants.Length == 0)
            return null;
        int index = stageVariants[Mathf.Clamp(stage, 0, stageVariants.Length - 1)];
        return variants[Mathf.Clamp(index, 0, variants.Count - 1)];
    }

    // 이 빠르기에서 한 박의 길이(초)
    public float SecondsPerBeat(Variant variant) => 60f / (bpm * variant.tempo);
}

using System;
using UnityEngine;

// 판정을 말해 주는 마녀 할머니의 목소리. 스킨 확정 소리 위에 얹는다. (구현 중 결정 2026-12-23)
// 등급마다 소리를 넣고, 비운 등급은 조용하다. 규칙은 모른다. 등급과 콤보는 조리하는 손(MakingController)에게서 읽는다.
[RequireComponent(typeof(AudioSource))]
public class VerdictVoice : MonoBehaviour
{
    [Serializable]
    private class Line
    {
        public TypingGrade grade;
        [Tooltip("여러 개면 번갈아 말한다")]
        public AudioClip[] clips = new AudioClip[0];
        [Tooltip("켜면 이 등급이 된 순간에만 말하고, 같은 등급이 이어지는 동안은 조용하다")]
        public bool onlyWhenReached;
    }

    [SerializeField] private MakingController controller;
    [SerializeField] private Line[] lines = new Line[0];
    [SerializeField, Range(0f, 1f)] private float volume = 1f;       // TODO(임시)
    [Tooltip("1보다 작으면 낮고 느려져 더 늙게 들린다")]
    [SerializeField, Range(0.5f, 1.5f)] private float pitch = 1f;    // TODO(임시)

    private AudioSource source;
    private TypingGrade? lastGrade;
    private int nextClip;

    public AudioClip LastPlayed { get; private set; }   // 확인용

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
    }

    private void Start() => controller.ZoneSubmitted += Speak;

    private void OnDestroy()
    {
        if (controller != null)
            controller.ZoneSubmitted -= Speak;
    }

    private void Speak(ZoneWork work)
    {
        TypingGrade grade = controller.LastGrade;
        // 콤보가 1이면 새로 시작한 것이라 앞 판의 마지막 등급과 같아도 새로 된 것으로 본다
        bool reached = grade != lastGrade || controller.Combo.Combo <= 1;
        lastGrade = grade;

        Line line = Array.Find(lines, l => l.grade == grade);
        if (line == null || line.clips.Length == 0 || (line.onlyWhenReached && !reached))
            return;

        // 빨리 쳐서 앞말이 안 끝났으면 끊고 새로 말한다. 목소리가 겹치지 않는다
        source.Stop();
        source.clip = line.clips[nextClip++ % line.clips.Length];
        source.volume = volume;
        source.pitch = pitch;
        source.Play();
        LastPlayed = source.clip;
    }
}

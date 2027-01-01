using System;
using UnityEngine;
using Random = UnityEngine.Random;

// 걷는 발소리(가게는 나무, 마을은 돌)와, 마을에 나가 있는 동안 깔리는 낮의 새소리와 밤의 풀벌레. 들려주기만 한다.
// 고른 것은 사용자(2027-01-01, Docs/Sound/가게/듣기_새소리.html). 마을의 낮은 다시 뽑은 새소리 3번이다 (듣기_새소리2.html).
public class ShopAmbience : MonoBehaviour
{
    [SerializeField] private PlayerMover player;
    [SerializeField] private VillageTrip trip;
    [SerializeField] private ShopDay day;

    [Header("발소리")]
    [SerializeField] private AudioClip[] woodSteps = Array.Empty<AudioClip>();
    [SerializeField] private AudioClip[] stoneSteps = Array.Empty<AudioClip>();
    [Tooltip("발을 딛는 사이(초). 걷기가 빨라지면 그만큼 짧아진다")]
    [SerializeField, Min(0.05f)] private float stepSeconds = 0.3f;          // TODO(임시)
    [SerializeField, Range(0f, 1f)] private float stepVolume = 0.35f;       // TODO(임시)
    [SerializeField, Range(0f, 0.3f)] private float stepShake = 0.06f;      // TODO(임시)

    [Header("마을의 낮과 밤. 이음매 없이 되풀이된다")]
    [SerializeField] private AudioClip dayLoop;
    [SerializeField] private AudioClip nightLoop;
    [SerializeField, Range(0f, 1f)] private float dayVolume = 0.35f;        // TODO(임시)
    [SerializeField, Range(0f, 1f)] private float nightVolume = 0.5f;       // TODO(임시)
    [Tooltip("낮의 소리에서 밤의 소리로 넘어가는 시각. 빛이 바뀌는 때와 같다")]
    [SerializeField] private Vector2 duskHours = new Vector2(17f, 21.5f);
    [Tooltip("마을을 드나들 때 커지고 작아지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.8f;          // TODO(임시)

    private AudioSource steps, dayAir, nightAir;
    private float nextStepIn;   // 다음 발까지 남은 시간
    private int lastStep = -1;
    private float outside;      // 마을에 있는 정도(0~1)

    private void Awake()
    {
        steps = NewSource(null);
        dayAir = NewSource(dayLoop);
        nightAir = NewSource(nightLoop);
    }

    private void Update()
    {
        Walk();
        Breathe();
    }

    private void Walk()
    {
        if (!player.IsWalking)
        {
            nextStepIn = 0f;   // 걷기 시작하면 바로 첫 발
            return;
        }
        nextStepIn -= Time.deltaTime * player.SpeedRate;
        AudioClip[] clips = trip.IsOut ? stoneSteps : woodSteps;
        if (nextStepIn > 0f || clips.Length == 0 || Time.deltaTime == 0f)
            return;
        nextStepIn = stepSeconds;
        lastStep = (lastStep + Random.Range(1, Mathf.Max(2, clips.Length))) % clips.Length;   // 같은 발소리가 이어지지 않게
        steps.pitch = Random.Range(1f - stepShake, 1f + stepShake);
        steps.PlayOneShot(clips[lastStep], stepVolume);
    }

    private void Breathe()
    {
        outside = Mathf.MoveTowards(outside, trip.IsOut ? 1f : 0f, Time.deltaTime / fadeSeconds);
        float night = Mathf.InverseLerp(duskHours.x, duskHours.y, day.MinuteOfDay / 60f);   // 자정 뒤에도 이어서 센다
        Blow(dayAir, dayVolume * outside * (1f - night));
        Blow(nightAir, nightVolume * outside * night);
    }

    private static void Blow(AudioSource air, float volume)
    {
        air.volume = volume;
        if (volume > 0f == air.isPlaying || air.clip == null)
            return;
        if (volume > 0f)
            air.Play();
        else
            air.Stop();
    }

    private AudioSource NewSource(AudioClip loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop != null;
        source.clip = loop;
        return source;
    }
}

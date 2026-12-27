using System;
using UnityEngine;

// 플레이어가 설정창에서 맞춘 음악과 효과음의 크기. 0~1이고, 1이 게임이 정한 원래 크기다(줄이기만 한다). 저장한다.
// 효과음은 "귀"(AudioListener)의 크기로 한꺼번에 줄인다. 그래서 소리를 내는 곳들은 이 값을 몰라도 되고, 새 소리를 더해도 저절로 따른다.
// 음악만 귀의 크기를 따르지 않고(ignoreListenerVolume) TypingMusic이 Music을 읽어 스스로 줄인다.
public static class SoundVolume
{
    private const string MusicKey = "VolumeMusic";
    private const string EffectsKey = "VolumeEffects";

    public static float Music { get; private set; } = 1f;
    public static float Effects { get; private set; } = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        Music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
        Effects = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 1f));
        AudioListener.volume = Effects;
    }

    public static void SetMusic(float value)
    {
        Music = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicKey, Music);
    }

    public static void SetEffects(float value)
    {
        Effects = Mathf.Clamp01(value);
        AudioListener.volume = Effects;
        PlayerPrefs.SetFloat(EffectsKey, Effects);
    }

    // 막대를 끄는 동안에는 적어만 두고, 설정창이 닫힐 때 한 번 저장한다.
    public static void Save() => PlayerPrefs.Save();
}

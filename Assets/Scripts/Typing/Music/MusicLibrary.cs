using System;
using System.Collections.Generic;
using UnityEngine;

// 고를 수 있는 음악 전체: 장르 목록, 장르마다 곡 목록. 게임 중에 안 바뀌는 데이터. (기획서 4.16)
// 지금 무엇을 고른 상태인지는 여기 없다. 그건 TypingMusic이 가진다.
[CreateAssetMenu(fileName = "MusicLibrary", menuName = "Sandwich/Music Library")]
public class MusicLibrary : ScriptableObject
{
    [Serializable]
    public class Genre
    {
        public string displayName = "장르";
        [Tooltip("영어 화면(플레이테스트)에 쓰는 이름")]
        public string englishName = "";
        public List<MusicTrack> tracks = new List<MusicTrack>();
    }

    [Tooltip("첫 번째 장르의 첫 곡이 기본")]
    public List<Genre> genres = new List<Genre>();
}

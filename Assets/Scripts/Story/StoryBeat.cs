using System;
using UnityEngine;
using UnityEngine.Video;

public enum StoryBeatKind
{
    Dialogue,   // 대화창 (Yarn 노드)
    Cutscene,   // 인게임 컷신 (Timeline)
    Video       // 영상 (힉스필드 등). 클립이 없으면 검은 화면 위에 글 노드를 띄운다
}

public enum StoryTrigger
{
    PhaseStarted,   // N일차의 어느 시간대가 시작될 때
    NightWon        // N일차 밤 전투에서 이긴 뒤 (전투 화면을 닫기 전)
}

// 사건 순서표의 한 줄: 언제, 무엇을 보여 줄지. (기획서 3.0, 3.1 2단계)
[Serializable]
public class StoryBeat
{
    [Tooltip("사람이 읽는 메모. 예: 엠마와 만남")]
    public string label;

    [Header("언제")]
    public StoryTrigger trigger = StoryTrigger.PhaseStarted;
    [Min(1)] public int day = 1;
    [Tooltip("PhaseStarted일 때만 쓴다")]
    public DayPhase phase = DayPhase.Prep;

    [Header("무엇을")]
    public StoryBeatKind kind = StoryBeatKind.Dialogue;
    [Tooltip("대화: 띄울 노드. 영상: 클립이 없을 때 대신 띄울 글 노드")]
    public string yarnNode;
    [Tooltip("컷신: 겹쳐 불러올 씬 이름. 비우면 지금 열린 씬에서 찾는다")]
    public string cutsceneScene;
    [Tooltip("컷신: Cutscene 컴포넌트의 id")]
    public string cutsceneId;
    [Tooltip("영상 클립. 비어 있으면 글 노드로 대신한다")]
    public VideoClip video;
}

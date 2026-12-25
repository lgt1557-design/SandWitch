// 먹히는 장면의 시각(초). 2026-12-25에 확정한 시안(Docs/Art/시안/패배장면 6차, 토끼먹힘 2차)과 같다.
// 빵·재료·소스의 움직임은 모형(Eaten_Wrap.fbx) 안에 이 시각으로 들어 있다. 시각을 바꾸면 모형도 다시 뽑는다 (Docs/Art/모델/만들기/eaten_export.py)
public static class EatenTimeline
{
    // 토끼가 먼저 나올 때. 0초가 토끼 장면의 시작
    public const float HareTerror = 0.42f;    // 당황한 얼굴 → 공포에 질린 얼굴
    public const float HareSeconds = 1.59f;   // 여기서 마녀로 바뀐다
    private const float HareJoinsAt = 0.96f;  // 토끼 뒤에는 마녀에게 다 다가간 때부터 이어진다

    // 먹히는 장면. 0초가 마녀에게 다가가기 시작할 때
    public const float Evil = 0.92f;
    public const float BreadCloses = 2.2f;
    public const float MayoStarts = 3.35f;
    public const float MayoEnds = 4.15f;
    public const float ChiliStarts = 3.7f;
    public const float ChiliEnds = 4.5f;
    public const float MouthOpens = 4.65f;
    public const float SuckStarts = 5.15f;
    public const float Gulp = 5.92f;
    public const float Dark = 6.14f;
    private const float End = 6.5f;

    // 토끼 장면이 앞에 있으면, 지난 시간을 먹히는 장면의 시각으로 바꾼다. 토끼가 나오는 동안은 HareJoinsAt보다 작다
    public static float ToEating(float seconds, bool hareFirst) => hareFirst ? seconds - HareSeconds + HareJoinsAt : seconds;
    public static float SecondsOf(bool hareFirst) => hareFirst ? HareSeconds + End - HareJoinsAt : End;
}

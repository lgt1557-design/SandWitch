using System;

// 가게에서 타이핑으로 번 점수와 거기에 걸린 시간: 평균 초당 점수를 낸다. 축제의 상대가 이것으로 빠르기를 정한다.
// 옛 기록은 조금씩 옅어져서, 요즘의 솜씨에 가깝다. 저장은 ShopProgress와 함께 된다.
public class PaceRecord
{
    public float Points { get; private set; }
    public float Seconds { get; private set; }

    public PaceRecord(float points = 0f, float seconds = 0f)
    {
        if (!(points >= 0f) || !(seconds > 0f))   // 깨진 값(NaN)도 여기서 걸러진다
            return;
        Points = points;
        Seconds = seconds;
    }

    // keepSeconds: 이 시간만큼의 기록만 남긴다. 넘치면 평균은 그대로 두고 옛 기록의 무게를 줄인다
    public void Add(float points, float seconds, float keepSeconds)
    {
        if (!(points >= 0f) || !(seconds > 0f))
            return;
        Points += points;
        Seconds += seconds;
        float rate = Math.Min(1f, keepSeconds / Seconds);
        Points *= rate;
        Seconds *= rate;
    }

    // 평균 초당 점수. 기록이 minSeconds보다 짧거나 점수가 없으면 0
    public float Average(float minSeconds) => Seconds >= minSeconds && Seconds > 0f ? Points / Seconds : 0f;
}

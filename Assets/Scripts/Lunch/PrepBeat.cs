using System;
using System.Linq;

public enum PrepKind { Meat, Vegetable, Pour, Mix }   // Mix는 치는 만큼 저어서 아래의 박자표가 없다

// 손질의 박자. 동작(PrepWorkView)과 소리(PrepWorkSounds)가 같은 표를 읽어 서로 어긋나지 않는다. (시안 Docs/UI/손질느낌_시안.html, 2026-12-30 사용자가 고름)
// 시간은 덩어리 하나를 Seconds초에 써는 것으로 적고, 규칙표의 써는 시간이 달라지면 함께 늘거나 준다.
public static class PrepBeat
{
    public const float Seconds = 4f;

    public readonly struct Hit
    {
        public readonly float Time;
        public readonly int Index;   // 마디 안에서 몇 번째 칼인가
        public Hit(float time, int index) => (Time, Index) = (time, index);
    }

    private static readonly float[] Bars = { 0.8f, 0.8f, 2f };   // 한 마디의 길이. PrepKind의 차례대로
    private static readonly float[][] Beats = { new[] { 0.55f }, new[] { 0.1f, 0.22f, 0.34f, 0.46f }, new[] { 0.45f } };   // 마디 안에서 칼이 닿는(병을 기울이는) 때
    private static readonly Hit[][] AllHits = Enumerable.Range(0, Bars.Length).Select(kind =>
        Enumerable.Range(0, (int)Math.Round(Seconds / Bars[kind])).SelectMany(bar => Beats[kind].Select((beat, i) => new Hit(bar * Bars[kind] + beat, i))).ToArray()).ToArray();

    public static PrepKind KindOf(CuttingBoard board) =>
        board.IsMixing ? PrepKind.Mix : board.Current.IsPoured ? PrepKind.Pour : board.Zone == ZoneType.Meat ? PrepKind.Meat : PrepKind.Vegetable;

    public static float Bar(PrepKind kind) => Bars[(int)kind];
    public static Hit[] Hits(PrepKind kind) => AllHits[(int)kind];
}

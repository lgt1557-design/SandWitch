using System;
using System.Collections.Generic;

public enum TalkResult
{
    WillVisit,         // 이번 말로 다음 날 오기로 했다
    AlreadyPromised,   // 오늘 이미 말을 걸어서 오기로 되어 있다
    Full               // 다음 날 올 이웃이 다 찼다
}

// 누가 오기로 했고 오늘 누가 오는가. 가게의 진행 상태(ShopProgress)의 한 부분이라 함께 저장된다.
// 규칙: 말을 건 이웃은 다음 날 꼭 온다. 하루에 정해진 수까지, 먼저 말을 건 순서대로. 또 오게 하려면 또 말을 건다.
public class NeighborVisits
{
    private readonly List<string> promised;   // 마지막 아침 뒤에 말을 건 이웃. 다음 아침에 visitors가 된다
    private readonly List<string> visitors;
    private int visitDay;                     // visitors가 며칠째의 손님인가

    public IReadOnlyList<string> Promised => promised;
    public IReadOnlyList<string> Visitors => visitors;   // 오늘 올 이웃의 id. 말을 건 순서대로

    public NeighborVisits() : this(new ShopSaveData()) { }

    public NeighborVisits(ShopSaveData data)
    {
        promised = new List<string>(data.promisedNeighbors);
        visitors = new List<string>(data.visitingNeighbors);
        visitDay = data.visitDay;
    }

    public void WriteTo(ShopSaveData data)
    {
        data.promisedNeighbors = new List<string>(promised);
        data.visitingNeighbors = new List<string>(visitors);
        data.visitDay = visitDay;
    }

    // 마을에서 말을 걸었다. 결과에 맞는 대사는 부르는 쪽이 고른다.
    public TalkResult Talk(string villagerId, int maxPerDay)
    {
        if (string.IsNullOrEmpty(villagerId))
            throw new ArgumentException("마을 사람의 id가 비어 있다", nameof(villagerId));
        if (promised.Contains(villagerId))
            return TalkResult.AlreadyPromised;
        if (promised.Count >= maxPerDay)
            return TalkResult.Full;
        promised.Add(villagerId);
        return TalkResult.WillVisit;
    }

    // 아침에 부른다. 저장을 다시 읽고 같은 날을 또 열어도 오늘 올 이웃은 그대로다.
    // 그래서 문 열기 전 아침에 말을 걸면 오늘이 아니라 내일 온다.
    public void StartDay(int day)
    {
        if (day == visitDay)
            return;
        visitDay = day;
        visitors.Clear();
        visitors.AddRange(promised);
        promised.Clear();
    }
}

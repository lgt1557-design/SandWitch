using UnityEngine;

// 직원이 하는 일 하나. 어디로 가서 무엇을 하는지 안다. (제조 MakeJob, 통 나르기 CarryJob, 손질 PrepJob)
// 어떤 일을 할지 고르는 것과 걷는 것은 StaffManager와 StaffMember가 한다.
public abstract class StaffJob
{
    public Vector3 Destination { get; private set; }
    public Vector3 Facing { get; private set; }   // 도착해서 보는 쪽. 0이면 걷던 쪽 그대로
    public string Label { get; protected set; } = "";   // 머리 위에 보이는 글자

    protected void GoTo(Transform spot) => GoTo(spot.position, spot.forward);

    protected void GoTo(Vector3 position, Vector3 facing)
    {
        Destination = position;
        Facing = facing;
    }

    // 도착한 뒤 시간을 흘린다. 일이 끝났으면 true. 다른 곳으로 가야 하면 Destination을 바꾸고 false.
    public abstract bool Work(float seconds);

    // 하던 일을 그만둔다(새 날). 손에 있던 것을 제자리에 돌려준다.
    public virtual void Cancel() { }
}

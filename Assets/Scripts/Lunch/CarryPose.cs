using System;
using UnityEngine;

// 샌드위치를 든 자세: 두 팔을 앞으로 뻗어 받치고, 다 놓으면 팔을 내린다. 주인공(Waiter)과 서빙 직원(StaffServer)이 함께 쓴다. 보여 주기만 한다.
// 걷거나 달리는 동작은 그대로 두고 팔만 고쳐 놓는다. 든 것이 어디에 놓이는지도 여기서 정해서 손과 샌드위치가 어긋나지 않는다(SandwichesView가 읽는다).
public class CarryPose : MonoBehaviour
{
    [Tooltip("팔의 뼈가 든 모형")]
    [SerializeField] private Transform model;
    [Tooltip("켜면 둘부터 왼손, 오른손, 머리에 하나씩 든다. 끄면 두 손 위에 쌓는다")]
    [SerializeField] private bool spread;

    [Header("드는 자리 (발에서부터, 앞이 +z)")]
    [Tooltip("두 손으로 앞에 드는 자리")]
    [SerializeField] private Vector3 front = new Vector3(0f, 0.8f, 0.5f);        // TODO(임시)
    [Tooltip("그 자리의 가운데에서 받치는 손까지(m)")]
    [SerializeField, Min(0f)] private float grip = 0.2f;                         // TODO(임시)
    [Tooltip("여러 개를 쌓는 간격(m)")]
    [SerializeField, Min(0f)] private float stackHeight = 0.18f;                 // TODO(임시)
    [Tooltip("오른손에 하나만 드는 자리. 왼손은 반대쪽이다")]
    [SerializeField] private Vector3 side = new Vector3(0.52f, 0.85f, 0.3f);     // TODO(임시)
    [Tooltip("머리뼈에서 머리에 얹는 자리까지")]
    [SerializeField] private Vector3 onHead = new Vector3(0f, 0.94f, -0.3f);     // TODO(임시)

    [Header("움직임")]
    [Tooltip("팔을 뻗고 내리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float raiseSeconds = 0.14f;             // TODO(임시)
    [Tooltip("팔이 짧아 닿지 않을 때 늘이는 한도")]
    [SerializeField, Min(1f)] private float maxStretch = 1.4f;                   // TODO(임시)

    private ArmReach right, left;
    private Transform head;
    private float raised, parted;   // 0이면 내린 팔, 1이면 뻗은 팔 / 0이면 두 손으로 앞에, 1이면 한 손에 하나씩

    public int Count { get; set; }   // 든 개수. 드는 쪽이 정한다
    public Quaternion Facing => model.rotation;

    private void Awake()
    {
        Transform[] bones = model.GetComponentsInChildren<Transform>(true);
        right = new ArmReach(bones, "Right");
        left = new ArmReach(bones, "Left");
        head = Array.Find(bones, bone => bone.name == "Head");
    }

    // number번째(0부터)로 든 것의 자리
    public Vector3 SpotOf(int number)
    {
        if (!spread)
            return At(front + Vector3.up * (stackHeight * number));
        return number == 0 ? At(Vector3.Lerp(front, LeftSide, Parted)) : number == 1 ? At(side) : head.position + Facing * onHead;
    }

    private float Parted => Mathf.SmoothStep(0f, 1f, parted);
    private Vector3 LeftSide => new Vector3(-side.x, side.y, side.z);

    // 동작 재생기(Animator)가 뼈를 놓은 다음에 팔만 고쳐 놓는다
    private void LateUpdate()
    {
        if (Count == 0 && raised <= 0f)
            return;
        raised = Mathf.MoveTowards(raised, Count > 0 ? 1f : 0f, Time.deltaTime / raiseSeconds);
        if (Count > 0)   // 팔을 내리는 동안에는 들고 있던 모양 그대로 내린다
            parted = Mathf.MoveTowards(parted, spread && Count > 1 ? 1f : 0f, Time.deltaTime / raiseSeconds);
        right.Reset();
        left.Reset();
        if (raised <= 0f)
            return;
        float weight = Mathf.SmoothStep(0f, 1f, raised);
        right.Reach(At(Vector3.Lerp(front + Vector3.right * grip, side, Parted)), weight, maxStretch);
        left.Reach(At(Vector3.Lerp(front + Vector3.left * grip, LeftSide, Parted)), weight, maxStretch);
    }

    private Vector3 At(Vector3 offset) => model.position + model.rotation * offset;
}

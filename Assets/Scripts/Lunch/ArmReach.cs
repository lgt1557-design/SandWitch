using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 모형의 팔 하나를 어느 자리까지 뻗는다. 동작 재생기(Animator)가 뼈를 놓은 다음(LateUpdate)에 부른다. 손질(PrepWorkView)과 나르기(CarryPose)가 함께 쓴다.
public class ArmReach
{
    private const float Palm = 0.05f;   // 손목에서 손바닥까지(m)

    private readonly Transform upper, fore, hand;
    private readonly Quaternion foreStraight, handStraight;   // 팔을 곧게 편 모양(뼈대의 처음 자세)
    private readonly Vector3 along;                           // 팔이 뻗은 축. 늘일 때 쓴다

    // side: "Left"나 "Right". 동작이 시작되기 전(Awake)에 만들어야 곧게 편 모양을 안다
    public ArmReach(IReadOnlyList<Transform> bones, string side)
    {
        upper = bones.First(bone => bone.name == side + "Arm");
        fore = bones.First(bone => bone.name == side + "ForeArm");
        hand = bones.First(bone => bone.name == side + "Hand");
        foreStraight = fore.localRotation;
        handStraight = hand.localRotation;
        Vector3 way = fore.localPosition;
        Vector3 size = new Vector3(Mathf.Abs(way.x), Mathf.Abs(way.y), Mathf.Abs(way.z));
        along = size.x > size.y && size.x > size.z ? Vector3.right : size.y > size.z ? Vector3.up : Vector3.forward;
    }

    // 늘인 팔을 되돌린다. 재생기가 되돌려 놓지 않아서, 뻗기 전에 부르지 않으면 프레임마다 쌓인다
    public void Reset() => upper.localScale = Vector3.one;

    // weight: 0이면 동작 그대로, 1이면 target까지. 돌려주는 것은 손바닥의 자리
    public Vector3 Reach(Vector3 target, float weight, float maxStretch)
    {
        target = Vector3.Lerp(hand.position, target, weight);
        fore.localRotation = Quaternion.Slerp(fore.localRotation, foreStraight, weight);
        hand.localRotation = Quaternion.Slerp(hand.localRotation, handStraight, weight);
        Vector3 now = hand.position - upper.position, want = target - upper.position;
        upper.rotation = Quaternion.FromToRotation(now, want) * upper.rotation;
        float stretch = Mathf.Lerp(1f, Mathf.Clamp(want.magnitude / (now.magnitude + Palm), 1f, maxStretch), weight);
        upper.localScale = Vector3.one + along * (stretch - 1f);
        return hand.position + want.normalized * Palm;
    }
}

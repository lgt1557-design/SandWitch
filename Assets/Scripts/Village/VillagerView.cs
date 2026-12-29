using UnityEngine;

// 마을 사람의 모습: 걸으면 걷는 동작을, 서면 서 있는 동작을 틀고, 말을 듣는 동안 웃는다. 보여 주기만 한다.
[RequireComponent(typeof(Villager))]
public class VillagerView : MonoBehaviour
{
    [SerializeField] private GuestFigure figure;

    private Villager villager;
    private bool? walking;   // 아직 아무 동작도 안 틀었으면 null

    private void Awake() => villager = GetComponent<Villager>();

    // 마을 밖에 나가 꺼져 있던 동안 동작이 처음으로 돌아갔다
    private void OnEnable() => walking = null;

    private void Update()
    {
        figure.Show(villager.IsListening ? GuestFigure.Mood.Happy : GuestFigure.Mood.Normal);
        bool walks = villager.IsWalking && !villager.IsListening;
        if (walks == walking)
            return;
        walking = walks;
        if (walks)
            figure.PlayWalk(villager.WalkSpeed);
        else
            figure.Play(GuestFigure.Idle);
    }
}

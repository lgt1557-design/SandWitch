using System;
using UnityEngine;

// 3라운드 뒤의 대화에 나오는 토끼와 거북이. 앉아서 마녀를 보다가, "더 먹고 싶지?"에 차례로 일어서고, 속삭인 말을 듣고 충격받아 이쪽을 돌아본다.
// 보여 주기만 한다. 어느 대목인지는 PlaytestRun의 Talk에서 읽고, 동작은 CounterAnimal이 한다. 마녀가 숙이고 속삭이는 것과 카메라는 WitchTalkView.
public class TalkGuests : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [Tooltip("일어서는 차례대로")]
    [SerializeField] private CounterAnimal[] guests = new CounterAnimal[0];
    [Tooltip("하나가 일어서고 다음이 일어서기까지(초)")]
    [SerializeField, Min(0f)] private float standGap = 0.3f;   // TODO(임시)

    public event Action<int> StoodUp;   // 몇 번째(0부터)가 일어섰다. 소리는 ForestSounds가 낸다
    public event Action Shocked;        // 둘이 충격받았다

    private bool seated;
    private int stood;        // 일어선 수
    private float standing;   // 일어서는 대목이 지난 시간
    private bool shocked;

    private void Update()
    {
        GuestCue cue = run.Talk != null ? run.Talk.Guests : GuestCue.None;
        if (cue == GuestCue.None)
        {
            seated = false;
            return;
        }
        if (!seated)
        {
            seated = true;
            stood = 0;
            shocked = false;
            standing = 0f;
            foreach (CounterAnimal guest in guests)
                guest.Show(comes: false);   // 라운드가 끝날 때 먹던 중이었을 수 있다
        }
        if (cue == GuestCue.Shocked && !shocked)
        {
            shocked = true;
            foreach (CounterAnimal guest in guests)
                guest.Shock(Camera.main.transform);
            Shocked?.Invoke();
        }
        else if (cue is GuestCue.Standing or GuestCue.Whispering)
        {
            while (stood < guests.Length && standing >= stood * standGap)
            {
                guests[stood].StandUp();
                StoodUp?.Invoke(stood++);
            }
            standing += Time.deltaTime;
        }
        foreach (CounterAnimal guest in guests)
            guest.Draw(ready: true);   // 이때는 TurtleRaceView가 꺼져 있다
    }
}

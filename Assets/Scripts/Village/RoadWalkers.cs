using System.Collections.Generic;
using UnityEngine;

// 길을 오가는 사람들: 가게 손님의 모델이 마을 길의 두 줄을 따라 지나가기만 한다. 말을 걸 수 없고 시간표도 없다. (Docs/공모전_스토리.md 2장)
// 걸음은 RoadTraffic이 셈하고, 여기는 주인공과 이웃의 자리를 알려 주고 모델을 그 자리에 세운다. 마을이 켜질 때마다 길 위에 새로 나온다.
// 가게를 마감하면 더 나오지 않는다. 걷던 사람은 마저 지나간다. (사용자, 2027-01-01)
public class RoadWalkers : MonoBehaviour
{
    private class Person
    {
        public GuestFigure Figure;
        public RoadTraffic.Walker Walker;
        public float? Shown;   // 지금 튼 동작의 빠르기. 아직 아무 동작도 안 틀었으면 null
    }

    [SerializeField] private Village village;
    [SerializeField] private PlayerMover player;
    [Tooltip("가게. 마감했는지만 읽는다")]
    [SerializeField] private LunchRun run;
    [Tooltip("오가는 사람. 이 아래에 놓인 모델이고, 한 모델은 한 번에 한 사람만 나온다")]
    [SerializeField] private GuestFigure[] people = new GuestFigure[0];
    [SerializeField] private RoadTraffic.Rules rules = new RoadTraffic.Rules();
    [Tooltip("몸을 돌리는 빠르기(1초에 몇 도)")]
    [SerializeField, Min(1f)] private float turnSpeed = 180f;   // TODO(임시)
    [Header("걷는 줄 (마을 안의 x, z. 끝은 화면 밖)")]
    [SerializeField] private Vector2[] toRight = new Vector2[0];
    [SerializeField] private Vector2[] toLeft = new Vector2[0];

    private readonly Dictionary<int, Person> walking = new Dictionary<int, Person>();
    private readonly List<RoadTraffic.Other> others = new List<RoadTraffic.Other>();
    private RoadTraffic traffic;

    private bool ShopIsDone => run.IsEvening || !run.IsWorking || run.IsOpen && !run.IsDoorOpen;   // 마감 버튼을 누른 때부터 정산이 끝날 때까지. 안에 손님이 남아 있어도 마감이다

    private void Awake()
    {
        traffic = new RoadTraffic(rules, people.Length, System.Environment.TickCount, toRight, toLeft);
        traffic.Entered += Show;
        traffic.Left += walker => Hide(walker.Who);
    }

    private void OnEnable()
    {
        walking.Clear();
        foreach (GuestFigure figure in people)
            figure.gameObject.SetActive(false);
        traffic.IsClosed = ShopIsDone;
        traffic.Fill();
    }

    private void Update()
    {
        others.Clear();
        others.Add(new RoadTraffic.Other(InVillage(player.transform.position), Vector2.zero));
        foreach (Villager villager in village.Villagers)
            if (villager.isActiveAndEnabled)
            {
                Vector3 velocity = villager.IsWalking && !villager.IsListening ? villager.transform.forward * villager.WalkSpeed : Vector3.zero;
                others.Add(new RoadTraffic.Other(InVillage(villager.transform.position), new Vector2(velocity.x, velocity.z)));
            }
        traffic.IsClosed = ShopIsDone;
        traffic.Step(Time.deltaTime, others);

        foreach (Person person in walking.Values)
        {
            RoadTraffic.Walker walker = person.Walker;
            Transform body = person.Figure.transform;
            body.localPosition = OnRoad(walker.At);
            body.localRotation = Quaternion.RotateTowards(body.localRotation, Quaternion.LookRotation(OnRoad(walker.Forward)), turnSpeed * Time.deltaTime);
            if (person.Shown == walker.Pace)
                continue;
            person.Shown = walker.Pace;
            if (walker.Pace > 0f)
                person.Figure.PlayWalk(walker.Pace);
            else
                person.Figure.Play(GuestFigure.Idle);
        }
    }

    private void Show(RoadTraffic.Walker walker)
    {
        GuestFigure figure = people[walker.Who];
        figure.transform.localPosition = OnRoad(walker.At);
        figure.transform.localRotation = Quaternion.LookRotation(OnRoad(walker.Forward));
        figure.gameObject.SetActive(true);
        figure.Wear(Random.Range(0, 100));   // 옷의 수로 나눈 나머지를 입는다
        figure.Show(GuestFigure.Mood.Normal);
        walking[walker.Who] = new Person { Figure = figure, Walker = walker };
    }

    private void Hide(int who)
    {
        walking[who].Figure.gameObject.SetActive(false);
        walking.Remove(who);
    }

    private Vector2 InVillage(Vector3 world)
    {
        Vector3 at = transform.InverseTransformPoint(world);
        return new Vector2(at.x, at.z);
    }

    private static Vector3 OnRoad(Vector2 at) => new Vector3(at.x, 0f, at.y);

    // 장면을 꾸밀 때만 보인다
    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        foreach ((Vector2[] lane, Color color) in new[] { (toRight, Color.red), (toLeft, Color.blue) })
        {
            Gizmos.color = color;
            for (int i = 1; i < lane.Length; i++)
                Gizmos.DrawLine(OnRoad(lane[i - 1]), OnRoad(lane[i]));
        }
    }
}

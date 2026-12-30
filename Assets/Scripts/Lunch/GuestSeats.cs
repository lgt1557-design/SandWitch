using System;
using UnityEngine;

// 매장의 손님 자리들. 어디에 있고 몇 개를 쓰는지만 알고, 누가 앉았는지는 손님(LunchGuest.Seat)이 안다.
public class GuestSeats : MonoBehaviour
{
    [Serializable]
    public class Seat
    {
        [Tooltip("앉는 자리. 손님은 이 자리의 앞쪽을 본다")]
        public Transform sit;
        [Tooltip("샌드위치를 놓는 자리. 서빙할 때의 거리도 여기까지 잰다")]
        public Transform dish;
        [Tooltip("통로에서 자리까지 차례로 지나는 곳. 나갈 때는 거꾸로 간다")]
        public Transform[] way = Array.Empty<Transform>();
        [Tooltip("이 자리를 쓰는 날에만 보이는 것 (탁자, 촛불)")]
        public GameObject[] furniture = Array.Empty<GameObject>();
    }

    [SerializeField] private Seat[] seats = Array.Empty<Seat>();
    [Tooltip("포장 손님이 서는 자리(sit)와 받아 가는 바 위(dish). 앉지 않는다")]
    [SerializeField] private Seat takeout = new Seat();

    public int Count { get; private set; }   // 오늘 쓰는 자리의 수. 앞에서부터 쓴다
    public Seat Of(LunchGuest guest) => guest.IsTakeout ? takeout : seats[guest.Seat];

    public Seat At(int number) => seats[number];

    // 탁자를 앞에서부터 이만큼만 놓는다. 하루를 시작할 때 LunchRun이 부른다.
    public void SetTables(int tables)
    {
        Count = Mathf.Min(tables, seats.Length);
        for (int i = 0; i < seats.Length; i++)
            foreach (GameObject piece in seats[i].furniture)
                piece.SetActive(i < Count);
    }
}

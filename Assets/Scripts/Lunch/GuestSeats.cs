using System;
using UnityEngine;

// 매장의 손님 자리들. 어디에 있고 몇 개를 쓰는지만 알고, 누가 앉았는지는 손님(LunchGuest.Table)이 안다.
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

    [Tooltip("테이블마다 바 쪽의 자리. 혼자 온 손님은 여기 앉아 얼굴이 보인다")]
    [SerializeField] private Seat[] seats = Array.Empty<Seat>();
    [Tooltip("테이블마다 일행이 마주 앉는 문 쪽의 자리. 위와 같은 차례. 비어 있으면 손님은 늘 혼자 온다 (메뉴 Sandwich > 손님 일행과 줄을 씬에 넣기)")]
    [SerializeField] private Seat[] across = Array.Empty<Seat>();
    [Tooltip("포장 손님이 줄의 맨 앞에서 서는 자리(sit)와 받아 가는 바 위(dish). 앉지 않는다")]
    [SerializeField] private Seat takeout = new Seat();
    [Tooltip("그 뒤에 서는 자리들. 앞에서부터. 비어 있으면 한 명만 선다 (메뉴 Sandwich > 손님 일행과 줄을 씬에 넣기)")]
    [SerializeField] private Seat[] takeoutBehind = Array.Empty<Seat>();

    public int Count { get; private set; }   // 오늘 쓰는 테이블의 수. 앞에서부터 쓴다
    public bool HasPairs => across.Length >= seats.Length && across.Length > 0;   // 마주 앉을 자리가 있다
    public int LineLength => 1 + takeoutBehind.Length;   // 바 앞에 서는 포장 손님의 수
    public Seat Of(LunchGuest guest) => guest.IsTakeout ? TakeoutAt(guest.LinePlace) : guest.IsAcross ? across[guest.Table] : seats[guest.Table];

    public Seat At(int table) => seats[table];   // 그 테이블의 바 쪽 자리
    public Seat TakeoutAt(int place) => place == 0 ? takeout : takeoutBehind[place - 1];   // 바 앞의 줄에서 그 자리. 맨 앞이 0

    // 탁자를 앞에서부터 이만큼만 놓는다. 하루를 시작할 때 LunchRun이 부른다.
    public void SetTables(int tables)
    {
        Count = Mathf.Min(tables, seats.Length);
        for (int i = 0; i < seats.Length; i++)
            foreach (GameObject piece in seats[i].furniture)
                piece.SetActive(i < Count);
    }
}

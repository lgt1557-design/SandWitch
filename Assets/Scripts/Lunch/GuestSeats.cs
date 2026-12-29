using System;
using UnityEngine;

// 매장의 손님 자리들. 어디에 있는지만 알고, 누가 앉았는지는 손님(LunchGuest.Seat)이 안다.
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
    }

    [SerializeField] private Seat[] seats = Array.Empty<Seat>();

    public int Count => seats.Length;
    public Seat Of(LunchGuest guest) => seats[guest.Seat];
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 장면이 나올 수 있는 때. 가게를 열기 전이거나, 영업을 마친 뒤다
public enum TaleTime { Morning, Evening }

// 장면이 끝나며 바뀌는 것
public enum TaleGift
{
    None,
    FirstStaff,   // 토비가 데려온 첫 직원
    Villa         // 영주의 별장으로 떠난다. 거기서 다 이기고 돌아와야 본 장면이 된다
}

// 이야기 장면 하나가 언제 나오나. 대사는 번역표의 "story.이름."에 있다
[Serializable]
public class Tale
{
    [Tooltip("장면의 이름. 저장과 번역표에 적히므로 바꾸지 않는다")]
    [SerializeField] private string id = "";
    [SerializeField] private TaleTime time;
    [Tooltip("장사를 마친 날이 이만큼은 되어야 한다. 저녁 장면이면 오늘도 센다")]
    [SerializeField, Min(0)] private int tradedDays;
    [Tooltip("평판이 이만큼은 되어야 한다. 모든 해금은 LunchRules의 마지막 단계의 평판이다")]
    [SerializeField, Min(0)] private int reputation;
    [Tooltip("이 장면을 본 뒤에만 나온다. 비어 있으면 상관없다")]
    [SerializeField] private string after = "";
    [Tooltip("장면이 끝나며 바뀌는 것")]
    [SerializeField] private TaleGift gift;

    public string Id => id;
    public TaleGift Gift => gift;

    public Tale(string id, TaleTime time, int tradedDays = 0, int reputation = 0, string after = "", TaleGift gift = TaleGift.None)
    {
        this.id = id;
        this.time = time;
        this.tradedDays = tradedDays;
        this.reputation = reputation;
        this.after = after;
        this.gift = gift;
    }

    public bool IsDue(ShopProgress progress, TaleTime now) =>
        now == time && !progress.HasSeen(id) && progress.TradedDays >= tradedDays && progress.Reputation >= reputation && (string.IsNullOrEmpty(after) || progress.HasSeen(after));
}

// 장면에 나오는 사람 하나의 모습
[Serializable]
public class TaleCast
{
    [Tooltip("대사에 적는 이름 (toby, 그리고 in_ 뒤에 적는 hare...). 화면의 이름은 번역표의 story.name.이름")]
    public string who = "";
    [Tooltip("걸어 들어오는 모형. 모래는 플레이어라서 비워 둔다")]
    public GameObject prefab;
    [Tooltip("발에서 머리 위까지(m). 문에서 스르르 나타날 때 쓴다")]
    [Min(0.1f)] public float height = 2.6f;                // TODO(임시)
    [Tooltip("표정이 없는 모형(직원 토끼)이 걷는 동작의 빠르기 배율. 손님 모형은 스스로 맞춘다")]
    [Min(0.1f)] public float moveRate = 1.6f;              // TODO(임시): StaffCommute와 같은 값
    [Tooltip("대화창의 초상화. 비어 있으면 글만 나온다. 중요한 사람만 있다")]
    public Sprite portrait;
    [Tooltip("표정이 있는 초상화. 없는 표정은 위의 보통 얼굴로 나온다")]
    public List<TaleFace> faces = new List<TaleFace>();

    // mood: 대사의 얼굴 꼬리표. 보통 얼굴이면 null
    public Sprite PortraitOf(string mood) => faces.Find(face => face.mood == mood) is TaleFace made && made.portrait != null ? made.portrait : portrait;
}

// 한 사람의 표정 하나
[Serializable]
public class TaleFace
{
    [Tooltip("대사의 꼬리표와 같은 이름 (happy, angry, sad, surprised)")]
    public string mood = "";
    public Sprite portrait;
}

[Serializable]
public class TaleSound
{
    [Tooltip("대사의 꼬리표와 같은 이름 (growl, knock, crash)")]
    public string name = "";
    [Tooltip("비어 있으면 소리 없이 지나간다")]
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 0.7f;            // TODO(임시)
    [Tooltip("켜면 줄의 글자가 다 나온 뒤에 난다")]
    public bool afterText;
}

// 이야기의 표: 어느 장면이 언제 나오고, 누가 나오나. 게임 중에 안 바뀐다. (Docs/공모전_스토리.md)
// 어느 장면을 봤는지는 ShopProgress가 가진다. 장면을 더하려면 여기에 한 줄, 번역표에 대사를 더한다.
[CreateAssetMenu(menuName = "SandWitch/Tale Rules")]
public class TaleRules : ScriptableObject
{
    [Tooltip("위에서부터 보고, 때가 된 첫 장면이 나온다")]
    [SerializeField] private List<Tale> tales = new List<Tale>
    {
        new Tale("prologue", TaleTime.Morning),
        new Tale("rabbit", TaleTime.Evening, tradedDays: 1, after: "prologue", gift: TaleGift.FirstStaff),
        new Tale("guards", TaleTime.Evening, tradedDays: 3, after: "rabbit", gift: TaleGift.Villa),   // TODO(임시): 날 수
    };
    [Tooltip("토비가 데려오는 첫 직원. 계약금은 없고 시급은 점수대로다. 특성은 뽑을 때처럼 무작위다")]
    [SerializeField] private ShopWorker firstStaff = new ShopWorker(ShopJob.Server, 0, 0, 2, 2);   // TODO(임시): 점수
    [SerializeField] private List<TaleCast> cast = new List<TaleCast>();
    [SerializeField] private List<TaleSound> sounds = new List<TaleSound> { new TaleSound { name = "growl", afterText = true } };

    public IReadOnlyList<Tale> Tales => tales;
    public ShopWorker FirstStaff => firstStaff;

    public Tale NextFor(ShopProgress progress, TaleTime now) => tales.Find(tale => tale.IsDue(progress, now));   // 지금 나올 장면. 없으면 null
    public bool StaffIsOpen(ShopProgress progress) => tales.All(tale => tale.Gift != TaleGift.FirstStaff || progress.HasSeen(tale.Id));   // 첫 직원을 소개받았다
    public TaleCast CastOf(string who) => cast.Find(each => each.who == who);
    public TaleSound SoundOf(string soundName) => sounds.Find(each => each.name == soundName);
}

using System;
using System.Collections.Generic;

// 저장 파일에 적히는 모양. 칸 이름이 그대로 파일에 들어가므로 이름을 바꾸면 옛 저장을 못 읽는다.
// 칸을 더할 때: 여기에 기본값과 함께 더하고(옛 저장에는 그 칸이 없어 기본값이 남는다) CurrentVersion을 1 올린다.
[Serializable]
public class ShopSaveData
{
    public const int CurrentVersion = 16;   // 2: 이웃 손님(없앰), 3: 재료, 4: 시계와 브론즈 단위의 돈, 5: 번 돈의 합과 알려 준 주문, 6: 사는 탁자(ownedItems), 7: 평판과 오늘 산 물건, 8: 가게의 크기(ownedItems), 9: 직원과 지원자, 10: 오늘까지인 직원과 내일부터인 직원, 11: 더 느리게 열리는 평판, 12: 하루에 하나씩 열리게 한 번 더 늦춘 평판, 13: 영주의 성과 최근의 벌이, 14: 직원의 특성과 숙련도와 맡은 일, 15: 플레이어의 스킬, 16: 본 이야기 장면과 장사한 날의 수

    // version과 day에는 기본값을 주지 않는다. 0이면 칸이 빠진 파일이라는 뜻이다.
    public int version;
    public int day;
    public int money;   // 브론즈. 버전 3까지는 1브론즈가 10이었다
    public int totalEarned;   // 지금까지 번 돈. 브론즈
    public List<string> ownedItems = new List<string>();
    public int reputation;    // 손님에게 주고 쌓은 평판
    public List<string> boughtToday = new List<string>();   // ownedItems 가운데 오늘 산 것. 자고 나야 쓴다
    public List<string> knownOrders = new List<string>();   // 방법을 알려 준 주문의 id
    public float minute = VillageDay.Start;   // 하루의 시각. 0시부터 지난 분
    public bool traded;                       // 오늘 영업을 마쳤다
    public List<Ingredient> stock = new List<Ingredient>();       // 비었으면 아직 재료를 가진 적이 없다
    public List<ShopWorker> staff = new List<ShopWorker>();        // 고용한 직원
    public List<int> leavingStaff = new List<int>();               // staff 가운데 오늘까지만 일하는 직원의 차례(0부터)
    public List<ShopWorker> joiningStaff = new List<ShopWorker>(); // 내일부터 일할 사람. staff에는 없다
    public List<ShopWorker> applicants = new List<ShopWorker>();   // 오늘 남은 지원자
    public int applicantDay;                                       // 지원자를 뽑은 날. 0이면 뽑은 적이 없다
    public List<int> recentEarnings = new List<int>();             // 최근에 장사한 날마다 번 돈. 브론즈. 오래된 것부터
    public int castleTripDay;                                      // 영주의 성에 가기로 한 날. 0이면 없다
    public int castleServantDay;                                   // 하인이 이날 저녁부터 온다. 0이면 아직 정해지지 않았다
    public bool castleWon;                                         // 성에서 한 번이라도 이겼다
    public bool castleWonLast;                                     // 지난번에 성에서 이겼다
    public List<string> castleGuides = new List<string>();         // 성에서 이미 본 안내 (PlaytestGuide의 이름)
    public List<Skill> skills = new List<Skill>();                 // 플레이어가 올린 스킬. 받은 포인트는 평판으로 센다

    public List<string> seenTales = new List<string>();            // 본 이야기 장면의 이름 (Tale의 id)
    public int tradedDays;                                         // 장사를 마친 날의 수

    [Serializable]
    public class Skill
    {
        public string id;    // ShopSkillData의 id
        public int level;    // 올린 횟수
    }

    [Serializable]
    public class Ingredient
    {
        public string id;    // IngredientData의 id
        public int chunks;   // 아직 안 썬 덩어리
        public int slices;   // 썰어서 조리대에 있는 것
    }

    // 더 새 버전의 저장도 읽지 않는다. 모르는 칸을 버린 채 덮어쓰게 되기 때문이다.
    public bool IsReadable =>
        version >= 1 && !IsNewer && day >= 1 && money >= 0 && ownedItems != null;

    // 더 새 게임이 쓴 저장. 깨진 것이 아니므로 건드리지 않는다.
    public bool IsNewer => version > CurrentVersion;
}

using UnityEngine;
using UnityEngine.InputSystem;

// 이웃에게 말 걸기: 다가가 E를 누르면 이웃이 멈춰 이쪽을 보고, E나 Enter로 줄을 넘기고 Esc로 그만둔다. 말하는 동안 주인공은 걷지 않는다.
// 시계는 멈추지 않는다. 시계의 주인은 ShopDay다. (Docs/가게_초안.md 8장)
public class VillageTalk : MonoBehaviour, IEscWindow
{
    [SerializeField] private Village village;
    [SerializeField] private PlayerMover player;
    [Tooltip("이만큼 다가오면 말을 걸 수 있다(m)")]
    [SerializeField, Min(0.1f)] private float radius = 1.9f;              // TODO(임시)
    [Tooltip("1초에 나오는 글자 수")]
    [SerializeField, Min(1f)] private float lettersPerSecond = 40f;       // TODO(임시)

    public Villager Near { get; private set; }     // 지금 말을 걸 수 있는 이웃. 없으면 null
    public VillagerTalk Now { get; private set; }  // 하고 있는 대화. 없으면 null
    public bool IsOpen => Now != null;

    private void Update()
    {
        if (Time.timeScale == 0f)   // 일시정지. 하던 대화는 그대로 두고 키만 듣지 않는다
            return;
        Keyboard keyboard = Keyboard.current;
        bool e = keyboard != null && keyboard.eKey.wasPressedThisFrame;
        if (Now != null)
        {
            Now.Tick(Time.deltaTime * lettersPerSecond);
            bool enter = keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
            if ((e || enter) && !Now.Next())
                End();
            return;
        }
        Near = FindNear();
        if (e && Near != null)
            Begin(Near);
    }

    // 말하다가 마을을 떠나게 되면(새벽 3시) 대화도 끝난다
    private void OnDisable()
    {
        End();
        Near = null;
    }

    private Villager FindNear()
    {
        Villager nearest = null;
        float least = radius;
        foreach (Villager villager in village.Villagers)
        {
            float distance = player.DistanceTo(villager.transform.position);
            if (!villager.isActiveAndEnabled || villager.Data == null || distance > least)
                continue;
            nearest = villager;
            least = distance;
        }
        return nearest;
    }

    private void Begin(Villager villager)
    {
        var talk = new VillagerTalk(villager, village.Today);
        if (talk.IsEmpty)
        {
            Debug.LogWarning($"[마을] {villager.Data.id}의 대사가 번역표에 없습니다.");
            return;
        }
        Now = talk;
        player.Held = true;
        Vector3 way = Vector3.ProjectOnPlane(villager.transform.position - player.transform.position, Vector3.up);
        if (way != Vector3.zero)
            player.transform.forward = way;
        villager.Listen(player.transform.position);
    }

    public void Close() => End();

    private void End()
    {
        if (Now == null)
            return;
        if (Now.Villager != null)
            Now.Villager.StopListening();
        player.Held = false;
        Now = null;
    }
}

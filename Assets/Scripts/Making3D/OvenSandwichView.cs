using System.Collections.Generic;
using UnityEngine;

// 화덕 벨트 위의 샌드위치를 3D로 보여 준다. 보여 주기만 한다. 굽는 시간은 MakingLine의 Oven이 센다. (기획서 4.2, 4.3 오븐)
//  - 고기 조리대에서 날아온 모형을 받아, 펼친 채 세로로(조금 작게) 고기 쪽에서 야채 쪽으로 옮긴다. 가는 동안 서서히 구워진다.
//    직원이 만든 것처럼 날아온 모형이 없으면 입구에 새로 만든다.
//  - 다 구웠는데 야채 구역 줄이 꽉 차면 벨트 끝에 멈춰 기다리고(뒤의 것은 그 뒤에 줄을 선다), 탈 때가 가까워질수록 검어진다.
//  - 화덕에서 나가면 놓아준다. 야채 도마가 바로 받아 가지 않으면 사라진다.
public class OvenSandwichView : MonoBehaviour
{
    [SerializeField] private SandwichLook look;
    [SerializeField] private MakingLine line;
    [Tooltip("샌드위치가 올라가는 곳 (화덕 기준, m). 고기 조리대 쪽 벨트 철판 윗면")]
    [SerializeField] private Vector3 entry = new Vector3(-0.82f, 1.13f, 0f);
    [Tooltip("다 구워져 멈추는 곳 (화덕 기준, m). 야채 조리대 쪽")]
    [SerializeField] private Vector3 exit = new Vector3(0.82f, 1.13f, 0f);
    [Tooltip("줄을 설 때 샌드위치 사이 간격(m). 펼친 폭 0.36 × 옮길 때 크기보다 조금 넓게")]
    [SerializeField, Min(0.1f)] private float gap = 0.38f;
    [Tooltip("줄이 당겨질 때 따라가는 빠르기(m/초)")]
    [SerializeField, Min(0.1f)] private float catchUpSpeed = 1f;
    [Tooltip("화덕에서 나간 모형을 야채 도마가 받아 가기를 기다리는 시간(초). 지나면 사라진다")]
    [SerializeField, Min(0f)] private float handOffSeconds = 0.5f;

    private readonly Dictionary<Sandwich, SandwichModel> models = new Dictionary<Sandwich, SandwichModel>();
    private readonly List<Sandwich> gone = new List<Sandwich>();

    public Vector3 EntryPosition => transform.TransformPoint(entry);
    public Vector3 ExitPosition => transform.TransformPoint(exit);
    public Quaternion BeltRotation => transform.rotation * Quaternion.Euler(0f, 90f, 0f);   // 세로로: 빵 길이가 벨트를 가로지른다

    private void Update()
    {
        Oven oven = line.Oven;
        float bake = Mathf.Max(oven.BakeSeconds, 0.01f);
        Vector3 ahead = Vector3.zero;
        bool first = true;
        Vector3 along = (exit - entry).normalized;

        foreach (OvenSlot slot in oven.Slots)   // 먼저 들어간 것이 앞이다
        {
            SandwichModel model = Adopt(slot.Sandwich, out bool created);
            if (model.Moving)
                continue;   // 조리대에서 날아오는 중

            float progress = slot.Elapsed / bake;
            Vector3 target = Vector3.Lerp(entry, exit, progress);
            if (!first && Vector3.Dot(ahead - gap * along - target, along) < 0f)
                target = ahead - gap * along;   // 앞 샌드위치에 막혀 줄을 선다
            Transform t = model.transform;
            t.localPosition = created ? target : Vector3.MoveTowards(t.localPosition, target, catchUpSpeed * Time.deltaTime);
            ahead = t.localPosition;
            first = false;

            float burnt = oven.HoldSeconds > 0f ? (slot.Elapsed - bake) / oven.HoldSeconds : 0f;
            model.SetToast(progress, burnt);
        }

        // 다 구워 야채 구역으로 넘어갔거나 탄 것은 놓아준다
        gone.Clear();
        foreach (Sandwich sandwich in models.Keys)
            if (!ContainsSlot(oven, sandwich))
                gone.Add(sandwich);
        foreach (Sandwich sandwich in gone)
        {
            SandwichModel model = models[sandwich];
            if (model != null && model.Holder == (Object)this)
                model.Release(handOffSeconds);
            models.Remove(sandwich);
        }
    }

    // 이 샌드위치의 모형을 맡는다. 조리대에서 날아오는 것이 있으면 그것을, 없으면 입구에 새로 만든다.
    private SandwichModel Adopt(Sandwich sandwich, out bool created)
    {
        created = false;
        if (models.TryGetValue(sandwich, out SandwichModel model) && model != null)
            return model;

        model = SandwichModel.For(sandwich);
        if (model == null)
        {
            created = true;
            model = SandwichModel.Create(look, transform, sandwich);
            model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            model.transform.localScale = Vector3.one * look.TravelScale;
            model.ShowStacked(sandwich.Confirmed);
        }
        else
        {
            model.transform.SetParent(transform, true);
        }
        model.Holder = this;
        models[sandwich] = model;
        return model;
    }

    private static bool ContainsSlot(Oven oven, Sandwich sandwich)
    {
        foreach (OvenSlot slot in oven.Slots)
            if (slot.Sandwich == sandwich)
                return true;
        return false;
    }
}

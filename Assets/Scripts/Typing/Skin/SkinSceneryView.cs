using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 고른 스킨의 풍경을 조리대 뒤에 보여 주고 풍경 소리를 낸다. (기획서 4.16)
// 조리대 바로 뒤에 세운 막에 풍경을 그린다. 막이 진해질수록 뒤의 홀·탁자·벽이 비쳐 사라진다.
// 막보다 앞에 있는 것(옆벽, 화덕 등)은 비치게 할 수 없어서 정한 단계부터 안 그린다.
// 단계는 스스로 정하지 않는다. Show로 받은 것을 그린다(플레이테스트: PlaytestRun).
public class SkinSceneryView : MonoBehaviour
{
    [Serializable]
    private class HiddenGroup
    {
        [Tooltip("이 단계부터 안 그린다")]
        [Min(1)] public int fromStage = 3;
        public Transform[] roots = new Transform[0];
        [NonSerialized] public Renderer[] Renderers;
    }

    [Tooltip("조리대 뒤에 세운 막 (Skin Scenery 셰이더)")]
    [SerializeField] private Renderer backdrop;
    [SerializeField] private HiddenGroup[] hiddenGroups = new HiddenGroup[0];
    [Tooltip("가게 배경을 어둡게 누르는 화면 띠. 풍경이 진해질수록 걷힌다")]
    [SerializeField] private Graphic[] dimmers = new Graphic[0];
    [Tooltip("한 단계 안에서 천천히 진해지고 흐려지는 빠르기 (1초에)")]
    [SerializeField, Min(0.01f)] private float driftPerSecond = 0.15f;   // TODO(임시)
    [Tooltip("단계가 바뀔 때 확 바뀌는 시간(초)")]
    [SerializeField, Min(0.01f)] private float jumpSeconds = 0.25f;      // TODO(임시)

    private static readonly int PictureId = Shader.PropertyToID("_BaseMap");
    private static readonly int StrengthId = Shader.PropertyToID("_Strength");

    private MaterialPropertyBlock block;
    private AudioSource loop;
    private AudioSource calls;
    private SkinScenery scenery;
    private float[] dimmerAlphas;
    private int stage;
    private float progress;
    private float jumpLeft;    // 확 바뀌는 중이면 남은 시간
    private float nextCall;
    private int lastCall = -1;

    public float Strength { get; private set; }   // 지금 풍경이 보이는 정도 (0~1)

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        loop = gameObject.AddComponent<AudioSource>();
        loop.playOnAwake = false;
        loop.loop = true;
        calls = gameObject.AddComponent<AudioSource>();
        calls.playOnAwake = false;
        dimmerAlphas = Array.ConvertAll(dimmers, dimmer => dimmer.color.a);
        foreach (HiddenGroup group in hiddenGroups)
        {
            var found = new List<Renderer>();
            foreach (Transform root in group.roots)
                if (root != null)
                    found.AddRange(root.GetComponentsInChildren<Renderer>(true));
            group.Renderers = found.ToArray();
        }
    }

    private void Start()
    {
        if (CounterSkins.Active != null)
            CounterSkins.Active.Changed += OnSkinChanged;
        OnSkinChanged();
    }

    private void OnDestroy()
    {
        if (CounterSkins.Active != null)
            CounterSkins.Active.Changed -= OnSkinChanged;
    }

    // newProgress: 다음 단계까지 얼마나 왔나 (0~1)
    public void Show(int newStage, float newProgress)
    {
        progress = newProgress;
        if (newStage == stage)
            return;
        bool up = newStage > stage;
        stage = newStage;
        jumpLeft = jumpSeconds;
        ApplyStage();
        if (up)
            Call();
    }

    private void OnSkinChanged()
    {
        CounterSkin skin = CounterSkins.Active != null ? CounterSkins.Active.Current : null;
        scenery = skin != null ? skin.Scenery : null;
        loop.Stop();
        loop.clip = scenery != null ? scenery.LoopSound : null;
        Strength = Target;
        jumpLeft = 0f;
        ApplyStage();
        ApplyStrength();
    }

    private float Target => scenery != null ? scenery.StrengthOf(stage, progress) : 0f;

    private void Update()
    {
        if (scenery == null)
            return;

        float delta = Time.unscaledDeltaTime;
        if (jumpLeft > 0f)
        {
            Strength = Mathf.Lerp(Strength, Target, Mathf.Clamp01(delta / jumpLeft));
            jumpLeft -= delta;
        }
        else
        {
            Strength = Mathf.MoveTowards(Strength, Target, driftPerSecond * delta);
        }
        ApplyStrength();

        if (stage >= scenery.CallsFromStage && Time.unscaledTime >= nextCall)
            Call();
    }

    // 단계마다 다른 그림, 안 그릴 물건.
    private void ApplyStage()
    {
        // 한 물건이 두 묶음에 있을 수 있다(벽은 건물의 일부). 모두 되살린 뒤 숨길 것을 숨긴다.
        SetHidden(group => true, false);
        if (scenery != null)
            SetHidden(group => stage >= group.fromStage, true);

        Texture2D picture = scenery != null ? scenery.PictureOf(stage) : null;
        if (picture != null)
            block.SetTexture(PictureId, picture);
    }

    private void SetHidden(Predicate<HiddenGroup> which, bool hide)
    {
        foreach (HiddenGroup group in hiddenGroups)
            if (which(group))
                foreach (Renderer target in group.Renderers)
                    if (target != null)
                        target.forceRenderingOff = hide;   // enabled는 ShopCamera가 쓴다
    }

    private void ApplyStrength()
    {
        block.SetFloat(StrengthId, Strength);
        backdrop.SetPropertyBlock(block);
        backdrop.enabled = Strength > 0.001f;
        for (int i = 0; i < dimmers.Length; i++)
        {
            Color color = dimmers[i].color;
            color.a = dimmerAlphas[i] * (1f - Strength);
            dimmers[i].color = color;
        }

        loop.volume = scenery != null ? scenery.LoopVolume * Strength : 0f;
        if (loop.clip != null && Strength > 0.001f && !loop.isPlaying)
            loop.Play();
        else if (Strength <= 0.001f && loop.isPlaying)
            loop.Stop();
    }

    // 같은 소리가 연달아 나지 않게 다른 것을 고른다.
    private void Call()
    {
        if (scenery == null)
            return;
        nextCall = Time.unscaledTime + UnityEngine.Random.Range(scenery.CallEvery.x, scenery.CallEvery.y);
        int count = scenery.CallSounds.Length;
        if (count == 0)
            return;
        lastCall = count > 1 && lastCall >= 0
            ? (lastCall + UnityEngine.Random.Range(1, count)) % count
            : UnityEngine.Random.Range(0, count);
        calls.PlayOneShot(scenery.CallSounds[lastCall], scenery.CallVolume);
    }
}

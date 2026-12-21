using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

// 전투의 3D 무대 (밤 아지트). 보여 주기만 한다. 정보는 BattleController의 Battle에서 읽는다. (밤전투 2장, 3장)
// - 적 자리 4개와 플레이어 자리 4개에 인물을 세우고, 상태가 바뀌면 동작을 튼다.
// - 카메라는 플레이어 등 뒤에서 전장 가운데를 본다. 플레이어가 옮기면 가운데를 축으로 같이 돈다.
// - 카메라 쪽 벽(과 그 벽에 붙은 물건)은 숨긴다.
// 움직임은 DOTween이라 설정창이 열리면(DOTween.PauseAll) 같이 멈춘다. 동작은 SetSpeed로 멈춘다.
public class BattleStage : MonoBehaviour
{
    [Serializable]
    private class EnemyLook
    {
        public EnemyData enemy;
        [Tooltip("같은 적이 여러 명이면 차례대로 쓴다 (근거리 둘 = 못 몽둥이, 단검)")]
        public BattleActor[] prefabs;
    }

    [SerializeField] private BattleController controller;
    [Tooltip("전장 가운데. 카메라가 이것을 축으로 돈다")]
    [SerializeField] private Transform center;
    [Tooltip("적 자리 0~3 (0 = 시작 위치 앞, 1 = 왼쪽, 2 = 반대편, 3 = 오른쪽)")]
    [SerializeField] private Transform[] enemySeats = new Transform[4];
    [Tooltip("플레이어 자리 0~3 (순서는 적 자리와 같음)")]
    [SerializeField] private Transform[] playerSpots = new Transform[4];
    [Tooltip("플레이어 자리마다 그 뒤(카메라 쪽)에 있어서 숨길 벽")]
    [SerializeField] private GameObject[] wallBehindSpot = new GameObject[4];
    [SerializeField] private BattleActor player;
    [SerializeField] private List<EnemyLook> looks = new List<EnemyLook>();

    [Header("카메라 (TODO(임시): 플레이 테스트로 정함)")]
    [SerializeField] private Transform cameraRig;
    [Tooltip("카메라 돌기 축(가운데)에서 본 카메라 자리")]
    [SerializeField] private Vector3 cameraOffset = new Vector3(0f, 3.6f, -6.6f);
    [Tooltip("카메라가 보는 점. 가운데에서 플레이어 반대쪽(+Z)으로 조금 앞")]
    [SerializeField] private Vector3 lookOffset = new Vector3(0f, 0.5f, 0.6f);

    [Header("연출 (TODO(임시): 입력을 막지 않는다)")]
    [Tooltip("적이 옆자리로 옮겨 가는 시간 (규칙상 이동은 순간이고, 이것은 보이는 모습만)")]
    [SerializeField, Min(0.05f)] private float enemyMoveSeconds = 0.45f;
    [Tooltip("주인공 공격 동작이 아직 없어서, 그 대신 앞으로 튀어 나갔다 오는 거리 (m)")]
    [SerializeField, Min(0f)] private float lungeMeters = 0.5f;
    [SerializeField, Min(0f)] private float hitShake = 0.12f;
    [SerializeField, Min(0f)] private float turnSpeed = 720f;

    [Header("밤 조명")]
    [Tooltip("무대가 열린 동안의 주변광. 매장 씬 위에 겹쳐 열려도 아지트가 밤처럼 보이게 한다")]
    [SerializeField] private Color nightAmbient = new Color(0.10f, 0.11f, 0.16f);

    private readonly List<Light> dimmedLights = new List<Light>();
    private UnityEngine.Rendering.AmbientMode savedAmbientMode;
    private Color savedAmbient;

    private class EnemyActor
    {
        public BattleEnemy Enemy;
        public BattleActor Actor;
        public int ShownSeat;
        public bool WasAttacking, WasDefending, WasAlive = true;
        public Tween Move;
    }

    private readonly List<EnemyActor> enemyActors = new List<EnemyActor>();
    private Battle battle;
    private float playerAngle;   // 가운데에서 본 플레이어 각도 (도). 카메라도 이 각도를 따른다
    private Tween playerTween;

    private void Awake()
    {
        controller.BattleStarted += OnBattleStarted;
    }

    private void OnDestroy()
    {
        if (controller != null)
            controller.BattleStarted -= OnBattleStarted;
        Unhook();
    }

    private void OnBattleStarted()
    {
        Unhook();
        battle = controller.Battle;
        battle.StepStarted += OnStepStarted;
        battle.EnemyDamaged += OnEnemyDamaged;
        battle.EnemyBlocked += OnEnemyBlocked;
        battle.PlayerDamaged += OnPlayerDamaged;

        foreach (EnemyActor e in enemyActors)
        {
            e.Move?.Kill();
            Destroy(e.Actor.gameObject);
        }
        enemyActors.Clear();

        var used = new Dictionary<EnemyData, int>();
        foreach (BattleEnemy enemy in battle.Enemies)
        {
            EnemyLook look = looks.FirstOrDefault(l => l.enemy == enemy.Data);
            if (look == null || look.prefabs.Length == 0)
            {
                Debug.LogWarning($"[전투 무대] {enemy.Data.name}의 모습이 없습니다. BattleStage의 looks에 넣어 주세요.");
                continue;
            }
            used.TryGetValue(enemy.Data, out int n);
            used[enemy.Data] = n + 1;
            BattleActor actor = Instantiate(look.prefabs[n % look.prefabs.Length], transform);
            actor.transform.position = enemySeats[enemy.Seat].position;
            enemyActors.Add(new EnemyActor { Enemy = enemy, Actor = actor, ShownSeat = enemy.Seat });
            actor.Play(BattleActor.Idle);
        }

        playerTween?.Kill();
        playerAngle = AngleOf(playerSpots[battle.Spot].position);
        PlacePlayer(playerAngle);
        player.Play(BattleActor.Idle);
        player.transform.rotation = FacingCenter(player.transform.position);
        foreach (EnemyActor e in enemyActors)
            e.Actor.transform.rotation = Facing(e.Actor.transform.position, player.transform.position);
    }

    private void Unhook()
    {
        if (battle == null)
            return;
        battle.StepStarted -= OnStepStarted;
        battle.EnemyDamaged -= OnEnemyDamaged;
        battle.EnemyBlocked -= OnEnemyBlocked;
        battle.PlayerDamaged -= OnPlayerDamaged;
        battle = null;
    }

    private void LateUpdate()
    {
        if (battle == null)
            return;

        float speed = controller.IsPaused ? 0f : controller.Speed;
        player.SetSpeed(speed);
        foreach (EnemyActor e in enemyActors)
        {
            e.Actor.SetSpeed(speed);
            SyncEnemy(e);
        }

        PlaceCamera();
        ShowWalls();
    }

    // ---------- 플레이어 ----------

    private void OnStepStarted(BattleStep step)
    {
        float seconds = SecondsOf(step.Action) / Mathf.Max(0.01f, controller.Speed);
        switch (step.Action)
        {
            case BattleAction.Move:
                // 규칙상 자리는 이동이 끝날 때 바뀐다. 그동안 가운데를 돌아 걸어간다.
                float from = playerAngle;
                float to = from + Mathf.DeltaAngle(from, AngleOf(playerSpots[battle.MoveDestination(step.MovePresses)].position));
                if (step.MovePresses % 3 == 2)   // 반대편: 왼쪽으로 돈다 (DeltaAngle이 ±180을 아무 쪽으로나 고르지 않게)
                    to = from + 180f;
                playerTween?.Kill(true);
                player.Play(BattleActor.Walk);
                playerTween = DOVirtual.Float(from, to, seconds, PlacePlayer).SetEase(Ease.InOutSine)
                    .OnComplete(() => player.Play(BattleActor.Idle)).SetTarget(this);
                break;

            case BattleAction.Skill1:
            case BattleAction.Skill2:
                // TODO(임시): 주인공 공격 동작이 없어서 앞으로 튀어 나갔다 돌아온다
                playerTween?.Kill(true);
                Vector3 forward = (center.position - player.transform.position).normalized * lungeMeters;
                playerTween = player.transform.DOPunchPosition(forward, seconds, 1, 0f).SetTarget(this);
                break;
        }
    }

    private float SecondsOf(BattleAction action) => action switch
    {
        BattleAction.Move => battle.Rules.moveSeconds,
        BattleAction.Skill1 => battle.Rules.skill1.seconds,
        BattleAction.Skill2 => battle.Rules.skill2.seconds,
        BattleAction.Heal => battle.Rules.healSeconds,
        _ => 0f
    };

    private void PlacePlayer(float angle)
    {
        playerAngle = angle;
        float radius = Flat(playerSpots[0].position - center.position).magnitude;
        Vector3 pos = center.position + Quaternion.Euler(0f, angle, 0f) * Vector3.back * radius;
        pos.y = playerSpots[0].position.y;
        Vector3 step = pos - player.transform.position;
        player.transform.position = pos;
        // 걷는 동안은 가는 쪽을, 서 있을 때는 가운데를 본다
        Quaternion look = step.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(Flat(step)) : FacingCenter(pos);
        player.transform.rotation = look;
        if (playerTween == null || !playerTween.IsActive() || playerTween.IsComplete())
            player.transform.rotation = FacingCenter(pos);
    }

    private void OnPlayerDamaged(int damage)
    {
        player.Play(BattleActor.Hit);   // 주인공은 아직 맞는 동작이 없어서 건너뛴다
        player.transform.DOShakePosition(0.25f, hitShake, 20).SetTarget(this);
    }

    // ---------- 적 ----------

    private void SyncEnemy(EnemyActor e)
    {
        BattleEnemy enemy = e.Enemy;
        Transform t = e.Actor.transform;

        if (e.WasAlive && !enemy.IsAlive)
        {
            e.WasAlive = false;
            e.Move?.Kill(true);
            e.Actor.Play(BattleActor.Death);
            return;
        }
        if (!enemy.IsAlive)
            return;

        if (enemy.Seat != e.ShownSeat)
        {
            // 플레이어에게서 보아 오른쪽으로 가면 오른쪽 옆걸음 (적은 플레이어를 보고 있으므로 좌우가 반대)
            Vector3 from = t.position, to = enemySeats[enemy.Seat].position;
            Vector3 side = Vector3.Cross(Vector3.up, Flat(player.transform.position - from).normalized);
            bool toTheirRight = Vector3.Dot(Flat(to - from), side) < 0f;
            e.ShownSeat = enemy.Seat;
            e.Move?.Kill();
            if (!enemy.IsBusy)
                e.Actor.Play(toTheirRight ? BattleActor.StepRight : BattleActor.StepLeft);
            float a0 = AngleOf(from), a1 = a0 + Mathf.DeltaAngle(a0, AngleOf(to));
            float r0 = Flat(from - center.position).magnitude, r1 = Flat(to - center.position).magnitude;
            e.Move = DOVirtual.Float(0f, 1f, enemyMoveSeconds / Mathf.Max(0.01f, controller.Speed), k =>
            {
                Vector3 p = center.position + Quaternion.Euler(0f, Mathf.Lerp(a0, a1, k), 0f) * Vector3.back * Mathf.Lerp(r0, r1, k);
                p.y = to.y;
                t.position = p;
            }).SetEase(Ease.InOutSine).OnComplete(() =>
            {
                if (!e.Enemy.IsBusy && e.Enemy.IsAlive)
                    e.Actor.Play(BattleActor.Idle);
            }).SetTarget(this);
        }

        if (enemy.IsAttacking && !e.WasAttacking)
            e.Actor.PlayAttack(enemy.Data.AttackMotionSeconds);
        else if (!enemy.IsAttacking && e.WasAttacking)
            e.Actor.Play(e.Actor.Has(BattleActor.Release) ? BattleActor.Release : BattleActor.Idle);

        if (enemy.IsDefending && !e.WasDefending)
            e.Actor.Play(BattleActor.Block);
        else if (!enemy.IsDefending && e.WasDefending)
            e.Actor.Play(BattleActor.Idle);

        e.WasAttacking = enemy.IsAttacking;
        e.WasDefending = enemy.IsDefending;

        // 언제나 플레이어를 본다
        t.rotation = Quaternion.RotateTowards(t.rotation, Facing(t.position, player.transform.position), turnSpeed * Time.deltaTime);
    }

    private void OnEnemyDamaged(BattleEnemy enemy, int damage)
    {
        EnemyActor e = enemyActors.FirstOrDefault(x => x.Enemy == enemy);
        if (e == null || !enemy.IsAlive)
            return;   // 쓰러진 적은 SyncEnemy가 쓰러지는 동작을 튼다
        e.Actor.Play(BattleActor.Hit);
        e.Actor.transform.DOShakePosition(0.2f, hitShake, 20).SetTarget(this);
    }

    private void OnEnemyBlocked(BattleEnemy enemy)
    {
        EnemyActor e = enemyActors.FirstOrDefault(x => x.Enemy == enemy);
        e?.Actor.transform.DOPunchPosition(Flat(e.Actor.transform.position - player.transform.position).normalized * 0.15f, 0.2f, 1, 0f).SetTarget(this);
    }

    // ---------- 카메라와 벽 ----------

    private void PlaceCamera()
    {
        if (cameraRig == null)
            return;
        Quaternion yaw = Quaternion.Euler(0f, playerAngle, 0f);
        cameraRig.position = center.position + yaw * cameraOffset;
        cameraRig.rotation = Quaternion.LookRotation(center.position + yaw * lookOffset - cameraRig.position);
    }

    private void ShowWalls()
    {
        // 지금 카메라 각도에 가장 가까운 플레이어 자리의 뒤쪽 벽만 숨긴다
        int nearest = 0;
        float best = float.MaxValue;
        for (int i = 0; i < playerSpots.Length; i++)
        {
            float d = Mathf.Abs(Mathf.DeltaAngle(playerAngle, AngleOf(playerSpots[i].position)));
            if (d < best) { best = d; nearest = i; }
        }
        for (int i = 0; i < wallBehindSpot.Length; i++)
            if (wallBehindSpot[i] != null && wallBehindSpot[i].activeSelf != (i != nearest))
                wallBehindSpot[i].SetActive(i != nearest);
    }

    // ---------- 도우미 ----------

    // 가운데에서 본 각도. 자리 0(시작 위치, 가운데의 -Z 쪽)이 0도
    private float AngleOf(Vector3 world)
    {
        Vector3 d = Flat(world - center.position);
        return Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg;
    }

    private Quaternion FacingCenter(Vector3 from) => Facing(from, center.position);

    private static Quaternion Facing(Vector3 from, Vector3 to)
    {
        Vector3 d = Flat(to - from);
        return d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d) : Quaternion.identity;
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    // ---------- 밤 조명 ----------
    // 전투 씬은 매장 씬 위에 겹쳐 열린다. 매장의 해와 낮 주변광이 아지트를 비추지 않게, 무대가 열린 동안만 밤 조명으로 바꾼다.

    private void OnEnable()
    {
        savedAmbientMode = RenderSettings.ambientMode;
        savedAmbient = RenderSettings.ambientLight;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = nightAmbient;
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional && l.enabled && l.gameObject.scene != gameObject.scene)
            {
                l.enabled = false;
                dimmedLights.Add(l);
            }
        }
    }

    private void OnDisable()
    {
        DOTween.Kill(this);
        RenderSettings.ambientMode = savedAmbientMode;
        RenderSettings.ambientLight = savedAmbient;
        foreach (Light l in dimmedLights)
            if (l != null)
                l.enabled = true;
        dimmedLights.Clear();
    }
}

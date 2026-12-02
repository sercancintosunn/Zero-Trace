using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Muhafız: devriye → şüphelenme → kovalama → arama → devriyeye dönüş.
/// Ses duyunca ya da kamera alarmında o noktaya gidip bakar (Investigate).
/// Görmek için VisionSensor, yürümek için GridPathfinder kullanır.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(VisionSensor))]
public class GuardAI : MonoBehaviour, IDetector
{
    public enum State { Patrol, Suspicious, Chase, Search, Return, Investigate }

    private const float ArriveDistance = 0.15f;
    private const float RepathInterval = 0.4f;
    private const float StuckTimeout = 1f;

    [Header("Devriye")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField, Min(0f)] private float patrolSpeed = 2f;
    [SerializeField, Min(0f)] private float waitAtPoint = 1f;
    [SerializeField, Min(0f)] private float turnSpeed = 270f;

    [Header("Fark etme")]
    [Tooltip("Görüş mesafesinin ucunda tam fark etme süresi (saniye). Yakında daha hızlı.")]
    [SerializeField, Min(0.05f)] private float detectionTime = 0.6f;
    [Tooltip("Çok yakındayken süre bu oranla çarpılır.")]
    [SerializeField, Range(0.1f, 1f)] private float closeRangeMultiplier = 0.4f;
    [SerializeField, Min(0.05f)] private float detectionDecayTime = 1.5f;

    [Header("Kovalama ve arama")]
    [SerializeField, Min(0f)] private float chaseSpeed = 4f;
    [SerializeField, Min(0f)] private float catchDistance = 0.9f;
    [SerializeField, Min(0f)] private float searchDuration = 3f;

    [Header("Duyma ve alarm")]
    [Tooltip("Ses yarıçapı bu oranla çarpılır. 0 = sağır.")]
    [SerializeField, Min(0f)] private float hearingMultiplier = 1f;
    [Tooltip("Ses ile muhafız arasında duvar varsa duyma mesafesi bu oranla çarpılır.")]
    [SerializeField, Range(0f, 1f)] private float wallMuffle = 0.5f;
    [SerializeField, Min(0f)] private float investigateSpeed = 2.6f;
    [Tooltip("Ses duyunca sesin geldiği yerin bu kadar ötesine kadar yürür (oyuncu arkasından geçebilsin).")]
    [SerializeField, Min(0f)] private float noiseOvershoot = 5f;
    [Tooltip("Sese bakmaya gidince orada etrafına bakınma süresi.")]
    [SerializeField, Min(0f)] private float noiseSearchDuration = 8f;
    [Tooltip("Kamera alarmına bu mesafedeki muhafızlar koşar.")]
    [SerializeField, Min(0f)] private float alarmResponseRadius = 14f;

    [Header("Akıllı devriye (varsayılan kapalı; zor bölümlerde açılır)")]
    [Tooltip("Devriye noktasında beklerken başını iki yana çevirip etrafına bakar.")]
    [SerializeField] private bool lookAround;
    [SerializeField, Range(10f, 120f)] private float lookAroundAngle = 70f;
    [Tooltip("Bir noktaya varınca bu olasılıkla geri dönüp az önce geçtiği yeri kontrol eder.")]
    [SerializeField, Range(0f, 1f)] private float doubleBackChance;
    [Tooltip("Seni kaybettiği yere, devriyeye döndükten sonra bir kez daha uğrar.")]
    [SerializeField] private bool recheckLastSeen;
    [SerializeField, Min(0f)] private float recheckLookTime = 3f;

    private readonly List<Vector2> path = new List<Vector2>();
    private PlayerHiding playerHiding;
    private Vector2 investigatePosition;
    private float currentInvestigateSpeed;
    private bool seenLastFrame;
    private bool wasHidden;
    private bool knowsHidingSpot;

    private Rigidbody2D body;
    private VisionSensor sensor;
    private Rigidbody2D playerBody;
    private Vector2[] patrolPositions;
    private Vector2 startPosition;
    private float startFacing;
    private float agentRadius;

    private Vector2 lastKnownPlayerPosition;
    private Vector2 pathGoal;
    private int pathIndex;
    private float repathTimer;
    private float stuckTimer;
    private float stateTimer;
    private int patrolIndex;
    private float arrivalFacing;
    private bool lastLegWasDoubleBack;
    private Vector2 recheckPosition;
    private bool hasRecheck, recheckArmed;

    public State CurrentState { get; private set; } = State.Patrol;
    public float Detection { get; private set; }
    public bool IsAlerted => CurrentState == State.Chase;
    public bool IsSearching => CurrentState == State.Search || CurrentState == State.Investigate;

    /// <summary>Durum değişince tetiklenir (ileride müzik ve HUD dinleyecek).</summary>
    public event Action<State> StateChanged;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sensor = GetComponent<VisionSensor>();
        body.gravityScale = 0f;
        body.freezeRotation = true;

        CircleCollider2D circle = GetComponent<CircleCollider2D>();
        float scale = Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);
        agentRadius = circle != null ? circle.radius * scale : 0.4f;

        startPosition = body.position;
        startFacing = sensor.FacingAngle;

        int count = patrolPoints != null ? patrolPoints.Length : 0;
        var positions = new List<Vector2>(count);
        for (int i = 0; i < count; i++)
        {
            if (patrolPoints[i] != null) positions.Add(patrolPoints[i].position);
        }
        patrolPositions = positions.ToArray();

        GameObject player = GameObject.FindWithTag("Player");
        if (player == null || !player.TryGetComponent(out playerBody))
        {
            Debug.LogError("GuardAI: 'Player' etiketli Rigidbody2D bulunamadı.", this);
            enabled = false;
            return;
        }
        playerHiding = player.GetComponent<PlayerHiding>();
    }

    /// <summary>Sahnedeki etkin muhafızlar (ekran uyarısı gibi genel sistemler için).</summary>
    public static readonly List<GuardAI> Active = new List<GuardAI>();

    private void OnEnable()
    {
        if (!Active.Contains(this)) Active.Add(this);
        SecurityEvents.PlayerCaught += ResetToStart;
        SecurityEvents.AlarmRaised += OnAlarm;
        NoiseSystem.NoiseMade += OnNoise;
    }

    private void OnDisable()
    {
        Active.Remove(this);
        SecurityEvents.PlayerCaught -= ResetToStart;
        SecurityEvents.AlarmRaised -= OnAlarm;
        NoiseSystem.NoiseMade -= OnNoise;
    }

    private void FixedUpdate()
    {
        bool seesPlayer = UpdateSight();
        if (seesPlayer) lastKnownPlayerPosition = playerBody.position;

        repathTimer -= Time.fixedDeltaTime;

        switch (CurrentState)
        {
            case State.Patrol: UpdatePatrol(seesPlayer); break;
            case State.Suspicious: UpdateSuspicious(seesPlayer); break;
            case State.Chase: UpdateChase(seesPlayer); break;
            case State.Search: UpdateSearch(seesPlayer); break;
            case State.Return: UpdateReturn(seesPlayer); break;
            case State.Investigate: UpdateInvestigate(seesPlayer); break;
        }
    }

    /// <summary>
    /// Oyuncuyu görüyor mu? Dolaptaki oyuncu görünmez; ama muhafız onu dolaba girerken
    /// görüyorduysa nerede olduğunu bilir ve takibi bırakmaz.
    /// </summary>
    private bool UpdateSight()
    {
        bool hidden = playerHiding != null && playerHiding.IsHidden;

        if (hidden && !wasHidden)
        {
            bool tracking = CurrentState == State.Chase || CurrentState == State.Suspicious;
            knowsHidingSpot = seenLastFrame && tracking;
            if (knowsHidingSpot) Detection = 1f;
        }
        if (!hidden) knowsHidingSpot = false;
        wasHidden = hidden;

        bool sees;
        if (CheckpointManager.PlayerProtected) sees = false; // doğuş koruması
        else sees = hidden ? knowsHidingSpot : sensor.CanSee(playerBody);
        seenLastFrame = sees;
        return sees;
    }

    // ---------- Ses ve alarm ----------

    private void OnNoise(Vector2 position, float radius)
    {
        if (CurrentState == State.Chase || CurrentState == State.Suspicious) return;

        float hearing = radius * hearingMultiplier;
        float distance = Vector2.Distance(body.position, position);
        if (distance > hearing) return;

        // Arada duvar varsa: ses açık kapı ve geçitlerden dolaşarak gelebiliyorsa duyulur;
        // yoksa duvarın içinden sadece kısıtlı mesafede (wallMuffle) duyulur.
        if (!GridPathfinder.HasClearPath(body.position, position, 0.05f))
        {
            bool throughWall = distance <= hearing * wallMuffle;
            bool aroundWall = !throughWall && GridPathfinder.PathLength(body.position, position, 0.2f) <= hearing;
            if (!throughWall && !aroundWall) return;
        }

        StartInvestigate(OvershootTarget(position), investigateSpeed, noiseSearchDuration);
    }

    private void OnAlarm(Vector2 position)
    {
        if (CurrentState == State.Chase) return;
        if (Vector2.Distance(body.position, position) > alarmResponseRadius) return;

        StartInvestigate(position, chaseSpeed, searchDuration);
    }

    private void StartInvestigate(Vector2 position, float speed, float searchTime)
    {
        investigatePosition = position;
        currentInvestigateSpeed = speed;
        currentSearchDuration = searchTime;
        path.Clear();
        ChangeState(State.Investigate);
    }

    private static readonly float[] OvershootAngles = { 0f, 25f, -25f, 50f, -50f, 75f, -75f };

    /// <summary>
    /// Sesin geldiği noktanın, muhafızdan bakınca ötesindeki bir hedef. Önce tam ötesine bakar;
    /// orada duvar varsa yanlara açılarak denenen yönlerden en uzağa gidilebileni seçer.
    /// Böylece muhafız bir duvara takılmadan odadan iyice uzaklaşır.
    /// </summary>
    private Vector2 OvershootTarget(Vector2 noisePosition)
    {
        Vector2 direction = noisePosition - body.position;
        if (noiseOvershoot <= 0f || direction.sqrMagnitude < 0.01f) return noisePosition;

        float baseAngle = VisionSensor.Angle(direction);
        Vector2 best = noisePosition;
        float bestExtra = 0f;

        foreach (float offset in OvershootAngles)
        {
            Vector2 dir = VisionSensor.Direction(baseAngle + offset);
            for (float extra = noiseOvershoot; extra > bestExtra + 0.25f; extra -= 0.5f)
            {
                Vector2 candidate = noisePosition + dir * extra;
                if (!GridPathfinder.HasClearPath(noisePosition, candidate, agentRadius)) continue;

                best = candidate;
                bestExtra = extra;
                break;
            }
            if (bestExtra >= noiseOvershoot - 0.25f) break; // tam mesafe bulundu
        }
        return best;
    }

    private void UpdateInvestigate(bool seesPlayer)
    {
        if (seesPlayer)
        {
            ChangeState(State.Suspicious);
            return;
        }

        if (MoveTo(investigatePosition, currentInvestigateSpeed))
        {
            stateTimer = currentSearchDuration;
            startFacingForSearch = sensor.FacingAngle;
            ChangeState(State.Search, keepTimer: true);
        }
    }

    // ---------- Durumlar ----------

    private void UpdatePatrol(bool seesPlayer)
    {
        if (seesPlayer)
        {
            ChangeState(State.Suspicious);
            return;
        }
        Decay();

        if (patrolPositions.Length == 0)
        {
            Stop();
            TurnTowards(startFacing);
            return;
        }

        if (stateTimer > 0f)
        {
            stateTimer -= Time.fixedDeltaTime;
            Stop();
            float elapsed = waitAtPoint - stateTimer;
            float sweep = waitAtPoint * 0.75f;
            if (lookAround && elapsed < sweep)
                // Etrafına bak: geldiği yönden iki yana yumuşakça döner.
                sensor.FacingAngle = arrivalFacing + Mathf.Sin(elapsed / sweep * Mathf.PI * 2f) * lookAroundAngle;
            else
                TurnTowards(AngleTo(patrolPositions[patrolIndex]));
            return;
        }

        if (MoveTo(patrolPositions[patrolIndex], patrolSpeed))
        {
            arrivalFacing = sensor.FacingAngle;
            stateTimer = waitAtPoint;

            // Seni kaybettiği yere bir kez daha uğra.
            if (recheckLastSeen && hasRecheck && recheckArmed)
            {
                hasRecheck = recheckArmed = false;
                StartInvestigate(recheckPosition, patrolSpeed, recheckLookTime);
                return;
            }

            int n = patrolPositions.Length;
            bool doubleBack = n > 1 && !lastLegWasDoubleBack && UnityEngine.Random.value < doubleBackChance;
            lastLegWasDoubleBack = doubleBack;
            patrolIndex = doubleBack ? (patrolIndex - 1 + n) % n : (patrolIndex + 1) % n;
        }
    }

    private void UpdateSuspicious(bool seesPlayer)
    {
        Stop();
        TurnTowards(AngleTo(lastKnownPlayerPosition));

        if (seesPlayer)
        {
            Detection = Mathf.Clamp01(Detection + Time.fixedDeltaTime / CurrentDetectionTime());
            if (Detection >= 1f) ChangeState(State.Chase);
        }
        else
        {
            Decay();
            if (Detection <= 0f) ChangeState(State.Return);
        }
    }

    private void UpdateChase(bool seesPlayer)
    {
        if (Vector2.Distance(body.position, playerBody.position) <= catchDistance)
        {
            Stop();
            SecurityEvents.RaisePlayerCaught();
            return;
        }

        bool arrived = MoveTo(lastKnownPlayerPosition, chaseSpeed);
        if (!seesPlayer && arrived)
        {
            currentSearchDuration = searchDuration;
            stateTimer = searchDuration;
            if (recheckLastSeen) { recheckPosition = lastKnownPlayerPosition; hasRecheck = true; recheckArmed = false; }
            startFacingForSearch = sensor.FacingAngle;
            ChangeState(State.Search, keepTimer: true);
        }
    }

    private float startFacingForSearch;
    private float currentSearchDuration;

    private void UpdateSearch(bool seesPlayer)
    {
        Stop();
        if (seesPlayer)
        {
            Detection = 1f;
            ChangeState(State.Chase);
            return;
        }

        stateTimer -= Time.fixedDeltaTime;
        float elapsed = currentSearchDuration - stateTimer;
        sensor.FacingAngle = startFacingForSearch + Mathf.Sin(elapsed * 2.2f) * 90f;

        if (stateTimer <= 0f)
        {
            Detection = 0f;
            ChangeState(State.Return);
        }
    }

    private void UpdateReturn(bool seesPlayer)
    {
        if (seesPlayer)
        {
            ChangeState(State.Suspicious);
            return;
        }
        Decay();

        Vector2 target = patrolPositions.Length > 0 ? patrolPositions[patrolIndex] : startPosition;
        if (MoveTo(target, patrolSpeed))
        {
            if (hasRecheck) recheckArmed = true;   // bir sonraki noktada son görülen yere uğrayacak
            ChangeState(State.Patrol);
        }
    }

    // ---------- Yardımcılar ----------

    private float CurrentDetectionTime()
    {
        float distance = Vector2.Distance(body.position, playerBody.position);
        float t = Mathf.Clamp01(distance / Mathf.Max(sensor.ViewDistance, 0.01f));
        return detectionTime * Mathf.Lerp(closeRangeMultiplier, 1f, t);
    }

    private void Decay()
    {
        Detection = Mathf.Clamp01(Detection - Time.fixedDeltaTime / detectionDecayTime);
    }

    /// <summary>Hedefe yol bularak yürür. Vardıysa (ya da tamamen sıkıştıysa) true döner.</summary>
    private bool MoveTo(Vector2 goal, float speed)
    {
        Vector2 position = body.position;
        if (Vector2.Distance(position, goal) <= ArriveDistance)
        {
            Stop();
            return true;
        }

        bool goalMoved = (goal - pathGoal).sqrMagnitude > 0.25f;
        if (path.Count == 0 || goalMoved || repathTimer <= 0f)
        {
            Repath(position, goal);
        }

        // Yol bulunamazsa düz yürü (duvar varsa sıkışma sayacı devreye girer).
        Vector2 waypoint = path.Count > 0 ? path[pathIndex] : goal;

        // Bir sonraki ara nokta doğrudan görünüyorsa zikzak yapmadan ona geç.
        while (pathIndex + 1 < path.Count &&
               GridPathfinder.HasClearPath(position, path[pathIndex + 1], agentRadius * 0.9f))
        {
            pathIndex++;
            waypoint = path[pathIndex];
        }

        if (Vector2.Distance(position, waypoint) <= ArriveDistance && pathIndex + 1 < path.Count)
        {
            pathIndex++;
            waypoint = path[pathIndex];
        }

        Vector2 direction = (waypoint - position).normalized;
        bool blocked = body.linearVelocity.magnitude < speed * 0.1f;
        stuckTimer = blocked ? stuckTimer + Time.fixedDeltaTime : 0f;
        if (stuckTimer >= StuckTimeout)
        {
            stuckTimer = 0f;
            Stop();
            return true;
        }

        body.linearVelocity = direction * speed;
        TurnTowards(VisionSensor.Angle(direction));
        return false;
    }

    private void Repath(Vector2 from, Vector2 goal)
    {
        pathGoal = goal;
        repathTimer = RepathInterval;
        pathIndex = 0;
        GridPathfinder.FindPath(from, goal, agentRadius, path);
    }

    private void ChangeState(State newState, bool keepTimer = false)
    {
        if (CurrentState == newState) return;
        CurrentState = newState;
        if (!keepTimer) stateTimer = 0f;
        stuckTimer = 0f;
        path.Clear();
        StateChanged?.Invoke(newState);
    }

    private void ResetToStart()
    {
        transform.position = startPosition;
        body.position = startPosition;
        body.linearVelocity = Vector2.zero;
        sensor.FacingAngle = startFacing;
        patrolIndex = 0;
        hasRecheck = recheckArmed = lastLegWasDoubleBack = false;
        Detection = 0f;
        knowsHidingSpot = false;
        seenLastFrame = false;
        path.Clear();
        stateTimer = 0f;
        ChangeState(State.Patrol);
    }

    private void Stop() => body.linearVelocity = Vector2.zero;

    private void TurnTowards(float angle)
    {
        sensor.FacingAngle = Mathf.MoveTowardsAngle(sensor.FacingAngle, angle, turnSpeed * Time.fixedDeltaTime);
    }

    private float AngleTo(Vector2 target) => VisionSensor.Angle(target - body.position);

    private void OnDrawGizmos()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.9f);
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            Transform a = patrolPoints[i];
            Transform b = patrolPoints[(i + 1) % patrolPoints.Length];
            if (a == null || b == null) continue;
            Gizmos.DrawWireSphere(a.position, 0.2f);
            if (patrolPoints.Length > 1) Gizmos.DrawLine(a.position, b.position);
        }
    }
}

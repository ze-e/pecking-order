using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(ChickenStatsComponent))]
public class ChickenController : MonoBehaviour
{
    // =========================================================
    // 1) CHICKEN STATS (required)
    // =========================================================
    private ChickenStatsComponent statsComponent;
    private ChickenStats Stats => statsComponent.RuntimeStats;

    // =========================================================
    // 2) MOVEMENT (random wander within exploration range)
    // =========================================================
    [Header("Movement")]
    [SerializeField] private bool autonomous = true;

    [Tooltip("Home anchor used to keep chickens from drifting too far.")]
    [SerializeField] private Transform homeAnchor;

    [Tooltip("Base roam radius (added to by flitiness).")]
    [SerializeField] private float baseRoamRadius = 2.5f;

    [Tooltip("Max roam radius delta when flitiness = +10 (and -delta when flitiness = -10).")]
    [SerializeField] private float maxRoamBonusRadius = 6.0f;

    [Tooltip("Home pull multiplier at flitiness = -10 (more homebound).")]
    [SerializeField] private float homePullAtMinFlitiness = 2.5f;

    [Tooltip("Home pull multiplier at flitiness = +10 (more roaming).")]
    [SerializeField] private float homePullAtMaxFlitiness = 0.6f;


    [Tooltip("Seconds spent idle between wander moves.")]
    [SerializeField] private Vector2 idleDurationRange = new Vector2(0.3f, 1.1f);

    [Tooltip("Seconds between wander target picks while wandering.")]
    [SerializeField] private Vector2 wanderRetargetRange = new Vector2(0.8f, 2.2f);

    [Tooltip("How close to a wander target counts as 'reached'.")]
    [SerializeField] private float wanderTargetReachDistance = 0.15f;

    [Header("Pecking")]
    [SerializeField] private Vector2 peckDurationRange = new Vector2(1.0f, 2.0f);



    // =========================================================
    // 3) ANIMATION (boilerplate parameters)
    // =========================================================
    [Header("Animator Parameters")]
    [SerializeField] private string animIsMoving = "IsMoving";
    [SerializeField] private string animMoveX = "MoveX";
    [SerializeField] private string animMoveY = "MoveY";
    [SerializeField] private string animIsPecking = "IsPecking";

    // =========================================================
    // 4) STATE LOOP (basic)
    // =========================================================
    private enum ChickenState
    {
        Idle,
        Wander,
        Peck
        // Future:  Fly, Fighting, Carried, Sleeping, Nesting, Eating, Socializing, etc.
    }

    [Header("Debug")]
    [SerializeField] private ChickenState state = ChickenState.Idle;



    // =========================================================
    // Cached components
    // =========================================================
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer sr;

    // =========================================================
    // Runtime
    // =========================================================
    private float stateTimer;
    private float retargetTimer;
    private Vector2 wanderTarget;
    private Vector2 lastNonZeroMoveDir = Vector2.down;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        statsComponent = GetComponent<ChickenStatsComponent>();


        if (statsComponent == null)
        {
            Debug.LogError($"{name}: Missing ChickenStatsComponent (required).", this);
            enabled = false;
            return;
        }

        // Create a default home anchor if none provided.
        if (homeAnchor == null)
        {
            var home = new GameObject($"{name}_Home");
            home.transform.position = transform.position;
            homeAnchor = home.transform;
        }
        ApplyBreedVisuals();
        EnterIdle();
    }

    private void Update()
    {
        if (!autonomous) return;

        stateTimer -= Time.deltaTime;
        retargetTimer -= Time.deltaTime;

        switch (state)
        {
            case ChickenState.Idle:
                if (stateTimer <= 0f)
                    EnterWander();
                break;

            case ChickenState.Wander:
                if (retargetTimer <= 0f)
                    PickNewWanderTarget();

                // If we reached the wander target, pick a new one (keeps movement continuous).
                if (Vector2.Distance(rb.position, wanderTarget) <= wanderTargetReachDistance)
                {
                    EnterPeck();
                    break;
                }
                // Optional: occasionally return to idle
                // (keeps movement from being constant and robotic)
                if (stateTimer <= 0f)
                    EnterIdle();

                break;

            case ChickenState.Peck:
                if (stateTimer <= 0f)
                {
                    if (!string.IsNullOrWhiteSpace(animIsPecking))
                        animator.SetBool(animIsPecking, false);

                    PickNewWanderTarget();
                    EnterWander();
                }
                break;


        }
    }

    private void FixedUpdate()
    {
        switch (state)
        {
            case ChickenState.Idle:
                rb.linearVelocity = Vector2.zero;
                UpdateAnimator(Vector2.zero);
                break;

            case ChickenState.Wander:
                WanderFixed();
                break;

            case ChickenState.Peck:
                rb.linearVelocity = Vector2.zero;
                UpdateAnimator(Vector2.zero);
                break;
 
        }
    }

    // =========================================================
    // State transitions
    // =========================================================
    private void EnterIdle()
    {
        state = ChickenState.Idle;
        stateTimer = Random.Range(idleDurationRange.x, idleDurationRange.y);
        rb.linearVelocity = Vector2.zero;
        UpdateAnimator(Vector2.zero);
    }

    private void EnterWander()
    {
        state = ChickenState.Wander;
        stateTimer = Random.Range(wanderRetargetRange.x, wanderRetargetRange.y); // reuse as "wander phase duration"
        PickNewWanderTarget();
    }

    private void EnterPeck()
    {
        state = ChickenState.Peck;
        stateTimer = Random.Range(peckDurationRange.x, peckDurationRange.y);

        rb.linearVelocity = Vector2.zero;
        UpdateAnimator(Vector2.zero);

        // Fire peck animation once
        if (!string.IsNullOrWhiteSpace(animIsPecking))
            animator.SetBool(animIsPecking, true);
    }


    // =========================================================
    // Movement
    // =========================================================

    private float ComputeHomePullStrength()
    {
        float flit01 = Mathf.InverseLerp(-10f, 10f, Stats.flitiness); // 0..1
        return Mathf.Lerp(homePullAtMinFlitiness, homePullAtMaxFlitiness, flit01);
    }
    private void WanderFixed()
    {
        Vector2 pos = rb.position;

        float maxRadius = ComputeRoamRadius();
        Vector2 toHome = (Vector2)homeAnchor.position - pos;
        float distFromHome = toHome.magnitude;

        // Primary target direction
        Vector2 toTarget = wanderTarget - pos;
        Vector2 desiredDir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.zero;

        // Soft pull back toward home as we approach the edge
        if (distFromHome > maxRadius * 0.65f)
        {
            Vector2 homeDir = toHome.sqrMagnitude > 0.0001f ? toHome.normalized : Vector2.zero;
            float pull = ComputeHomePullStrength();
            desiredDir = Vector2.Lerp(desiredDir, homeDir, Time.fixedDeltaTime * pull);
        }

        // Hard clamp: if beyond max radius, force direction home
        if (distFromHome > maxRadius)
        {
            desiredDir = toHome.sqrMagnitude > 0.0001f ? toHome.normalized : Vector2.zero;
        }

        float speed = ComputeWalkSpeed();
        Vector2 vel = desiredDir * speed;

        rb.linearVelocity = vel;
        UpdateAnimator(vel);
    }

    private void PickNewWanderTarget()
    {
        float radius = ComputeRoamRadius();

        // Random point around home, slightly biased toward center.
        Vector2 offset = Random.insideUnitCircle * radius;
        offset = Vector2.Lerp(offset, Vector2.zero, 0.25f);

        wanderTarget = (Vector2)homeAnchor.position + offset;
        retargetTimer = Random.Range(wanderRetargetRange.x, wanderRetargetRange.y);
    }

    private float ComputeRoamRadius()
    {
        // flitiness is expected in [-10, +10]
        float flit01 = Mathf.InverseLerp(-10f, 10f, Stats.flitiness); // 0..1

        // Centered delta: -1..+1
        float flitSigned = Mathf.Lerp(-1f, 1f, flit01);

        // Positive flitiness expands radius, negative reduces it.
        float radius = baseRoamRadius + (maxRoamBonusRadius * flitSigned);

        // Clamp so it never collapses to 0 or negative.
        return Mathf.Max(0.5f, radius);
    }


    private float ComputeWalkSpeed()
    {
        return Mathf.Max(0.1f, Stats.speed);
    }

    // =========================================================
    // Animation
    // =========================================================

    private void ApplyBreedVisuals()
    {
        var breed = statsComponent.Breed;

        if (breed != null)
        {
            sr.color = breed.color;
        }
        else
        {
            sr.color = Color.indianRed; // fallback
        }
    }

    private void UpdateAnimator(Vector2 velocity)
    {
        bool moving = velocity.sqrMagnitude > 0.001f;

        if (moving)
            lastNonZeroMoveDir = velocity.normalized;

        if (!string.IsNullOrWhiteSpace(animIsMoving))
        {
            bool isPecking = animator.GetBool(animIsPecking);
            animator.SetBool(animIsMoving, moving && !isPecking);
        }

        if (!string.IsNullOrWhiteSpace(animMoveX))
            animator.SetFloat(animMoveX, lastNonZeroMoveDir.x);

        if (!string.IsNullOrWhiteSpace(animMoveY))
            animator.SetFloat(animMoveY, lastNonZeroMoveDir.y);
    }

    // =========================================================
    // FUTURE CHICKEN FUNCTIONS (scaffolding placeholders)
    // =========================================================
    // TODO: Foraging/Eating (feeders, thrown food, bugs/grass bonuses)
    // TODO: Peck action + peck animation state
    // TODO: Flying + danger response + obstacle handling
    // TODO: Fighting + dominance + relationship consequences
    // TODO: Social behaviors (follow, avoid, flock cohesion, leadership)
    // TODO: Egg laying (nest seeking, lay timers, egg objects)
    // TODO: Day/Night phase reactions (dusk return, sleep/perch, night risk resolution)
    // TODO: Player interactions (pickup/escape based on flitiness, placing, fencing influence)
    // TODO: Saving/loading + persistent stat changes (XP/level, injuries, mood)
}

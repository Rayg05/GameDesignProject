using UnityEngine;

// Player movement, tuned to feel snappy:
//   - fast, heavy jump arc (short time to apex, stronger gravity on the way down)
//   - releasing jump early cuts the jump short (precise short hops)
//   - coyote time (jump just after walking off a ledge) and jump buffering (jump pressed just before landing)
//   - capped fall speed
//   - dash: fixed speed in the facing/held direction, no gravity, ignores steering until it ends
//   - jump/fall animations follow what the player is actually doing
public class Basic_Movement2 : MonoBehaviour
{
    private Animator animator;
    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private Health playerHealth;

    [Header("Run")]
    [SerializeField] private float moveSpeed = 10f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 7f;      // height of a full jump (space held the whole way up)
    [SerializeField] private float timeToApex = 0.35f;   // seconds a full jump takes to reach the top (lower = snappier)
    [SerializeField, Min(1f)] private float fallGravityMultiplier = 2f; // stronger gravity on the way down
    [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.4f; // upward speed kept when space is let go early
    [SerializeField] private float maxFallSpeed = 60f;   // terminal velocity
    [SerializeField] private float coyoteTime = 0.1f;    // can still jump this long after walking off a ledge
    [SerializeField] private float jumpBufferTime = 0.12f; // a jump pressed this long before landing still happens
    [SerializeField] public EquipmentData doubleJump;

    [Header("Ground Check")]
    [SerializeField] private float knockbackHeight = 20f;       // how high the bump goes
    [SerializeField] private float knockbackSideSpeed = 4f;    // sideways push 
    [SerializeField] private float knockbackLockTime = 0.15f;  // how long horizontal input is overridden
    [SerializeField] private float knockbackCooldown = 1f;     // minimum seconds between knockbacks
    private float knockbackTimer;
    private float knockbackVelocityX;
    private float nextKnockbackTime = 0f;                      // Time.time when knockback is allowed again

    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckRadius = 0.1f;

    [Header("One-Way Platforms")]
    [SerializeField] private float platformDropTime = 0.3f; // how long collision with a platform is off after pressing S on it

    [Header("Dash")]
    [SerializeField] EquipmentData dash;
    [SerializeField] private float dashSpeed = 140f;     // fixed speed during the dash
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashCooldown = 4f;

    public static EquipmentData DashData { get; private set; }

    // state
    private float moveInput;
    private bool isGrounded;
    private bool rising;                 // going up from a jump with space held (uses the lighter rise gravity)
    private int airJumpsLeft;
    private float lastGroundedTime = -10f;
    private float lastJumpPressedTime = -10f;
    private float lastJumpTime = -10f;
    private bool dashing;
    private float dashEndTime;
    private float dashReadyTime;
    private float dashDirection = 1f;
    private float externalPushX = 0f; // extra horizontal speed from outside forces (e.g. Jupiter's wind)
    private Collider2D standingPlatform;  // the one-way platform under the player's feet, if any
    private Collider2D droppingThrough;   // the platform the player is currently dropping through
    private float dropEndTime;
    private readonly Collider2D[] groundHits = new Collider2D[8];

    // Right after a jump the feet still overlap the ground for a frame or two; ignore that so it doesn't
    // count as landing (which would refill jumps / allow a second ground jump).
    const float postJumpGroundIgnore = 0.1f;

    float RiseGravity => 2f * jumpHeight / (timeToApex * timeToApex); // brings a full jump to a stop at jumpHeight
    float JumpVelocity => 2f * jumpHeight / timeToApex;
    float Facing => transform.localScale.x >= 0f ? 1f : -1f;

    void Awake()
    {
        if (dash != null) DashData = dash;
        GameStateManager.Instance.OnGameStateChanged += OnGameStateChanged;
    }

    void OnDestroy()
    {
        GameStateManager.Instance.OnGameStateChanged -= OnGameStateChanged;
    }

    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        playerHealth = GetComponent<Health>();
    }

    void Update()
    {
        // --- Horizontal input (A/D or arrows) ---
        moveInput = 0f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveInput = 1f;
        else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveInput = -1f;

        if (!dashing && moveInput != 0f)
            transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x) * moveInput, transform.localScale.y, transform.localScale.z);

        // Look up (animation only, starts while standing still)
        if (moveInput == 0f && (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))) animator.SetBool("Look_Up", true);
        if (Input.GetKeyUp(KeyCode.W) || Input.GetKeyUp(KeyCode.UpArrow)) animator.SetBool("Look_Up", false);

        HandleDash();
        HandlePlatformDrop();
        HandleJump();
        UpdateAnimations();
    }

    private void OnGameStateChanged(GameState newGameState)
    {
        enabled = newGameState == GameState.Gameplay;
    }

    void FixedUpdate()
    {
        // Ground check: thin box at the bottom of the player's collider, so it works at any player size.
        Bounds b = bodyCollider.bounds;
        Vector2 feet = new Vector2(b.center.x, b.min.y);
        Vector2 checkSize = new Vector2(b.size.x * 0.9f, groundCheckRadius * 2f);
        bool touchingGround = CheckGround(feet, checkSize);
        isGrounded = touchingGround && Time.time - lastJumpTime > postJumpGroundIgnore;
        if (isGrounded)
        {
            lastGroundedTime = Time.time;
            airJumpsLeft = Loadout.IsEquipped(doubleJump) ? 1 : 0;
        }

        if (dashing)
        {
            // Straight line, no gravity, no steering.
            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
            return;
        }

        // Lighter gravity while rising with space held, heavier on the way down / after letting go.
        if (rising && rb.linearVelocity.y <= 0f) rising = false;
        float gravity = rising ? RiseGravity : RiseGravity * fallGravityMultiplier;
        rb.gravityScale = gravity / -Physics2D.gravity.y;

        float vx;
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            vx = knockbackVelocityX;
        }
        else
        {
            // Instant, responsive horizontal control plus any outside push (like wind)
            vx = moveInput * moveSpeed + externalPushX;
        }

        // capped fall speed
        float vy = Mathf.Max(rb.linearVelocity.y, -maxFallSpeed);
        rb.linearVelocity = new Vector2(vx, vy);
    }

    // True if the feet are on solid ground. One-way platforms only count when the player is standing on
    // top of them, not while jumping up through them or dropping down through them.
    bool CheckGround(Vector2 feet, Vector2 checkSize)
    {
        standingPlatform = null;
        bool grounded = false;
        int count = Physics2D.OverlapBox(feet, checkSize, 0f, new ContactFilter2D { useLayerMask = true, layerMask = groundLayer, useTriggers = false }, groundHits);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = groundHits[i];
            if (hit.GetComponent<OneWayPlatform>() != null)
            {
                if (hit == droppingThrough) continue;                      // falling through it on purpose
                if (rb.linearVelocity.y > 0.1f) continue;                  // jumping up through it
                if (feet.y < hit.bounds.max.y - 0.3f) continue;            // inside it, not on top
                standingPlatform = hit;
            }
            grounded = true;
        }
        return grounded;
    }

    // Hold S (or Down) while standing on a one-way platform to drop through it.
    // Holding it keeps dropping through each platform below as you land on it.
    void HandlePlatformDrop()
    {
        bool holdingDown = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        if (holdingDown && standingPlatform != null && droppingThrough == null && !dashing)
        {
            droppingThrough = standingPlatform;
            standingPlatform = null;
            Physics2D.IgnoreCollision(bodyCollider, droppingThrough, true);
            dropEndTime = Time.time + platformDropTime;
            isGrounded = false;
            lastGroundedTime = -10f;   // no coyote jump that would pop the player back up
            rising = false;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -5f); // start falling right away
        }

        // Turn the platform solid again once the player has fallen clear of it.
        if (droppingThrough != null && Time.time >= dropEndTime && !bodyCollider.bounds.Intersects(droppingThrough.bounds))
        {
            Physics2D.IgnoreCollision(bodyCollider, droppingThrough, false);
            droppingThrough = null;
        }
    }

    // Constant horizontal push applied on top of the player's own movement. Pass 0 to stop it.
    public void SetExternalPush(float speedX)
    {
        externalPushX = speedX;
    }

    void HandleJump()
    {
        if (Input.GetKeyDown(KeyCode.Space)) lastJumpPressedTime = Time.time;

        bool jumpBuffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
        if (jumpBuffered && !dashing)
        {
            bool canGroundJump = Time.time - lastGroundedTime <= coyoteTime && Time.time - lastJumpTime > postJumpGroundIgnore;
            if (canGroundJump)
            {
                Jump();
            }
            else if (airJumpsLeft > 0 && Input.GetKeyDown(KeyCode.Space)) // air jumps need a fresh press, not a buffered one
            {
                airJumpsLeft--;
                Jump();
            }
        }

        // Letting go of space while still going up cuts the jump short.
        if (rising && Input.GetKeyUp(KeyCode.Space))
        {
            rising = false;
            if (rb.linearVelocity.y > 0f)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
        }
    }

    void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, JumpVelocity);
        rising = Input.GetKey(KeyCode.Space); // a buffered jump whose key is already released acts like a short hop
        if (!rising) rb.linearVelocity = new Vector2(rb.linearVelocity.x, JumpVelocity * jumpCutMultiplier);
        lastJumpTime = Time.time;
        lastJumpPressedTime = -10f;  // consume the buffered press
        lastGroundedTime = -10f;     // consume coyote time
        isGrounded = false;
    }

    // Damage + knockback away from the source (boss attack, debris, etc.)
    public void HurtPlayer(float amt, Vector2 sourcePosition)
    {
        HurtPlayer(amt);
        Debug.Log("Knockback is being attempted");
        ApplyKnockback(sourcePosition);
    }

    // Call with the world position of whatever hit the player / got hit by the player.
    public void ApplyKnockback(Vector2 sourcePosition)
    {
        if (isGrounded)
        {
            return; // air only
        }
        if (Time.time < nextKnockbackTime)
        {
            return; 
        }
        nextKnockbackTime = Time.time + knockbackCooldown;

        float dir = transform.position.x >= sourcePosition.x ? 1f : -1f; // push away from the source
        knockbackVelocityX = dir * knockbackSideSpeed;
        knockbackTimer = knockbackLockTime;

        // use the falling gravity so the bump height is predictable
        rising = false;
        float gravity = 2f * jumpHeight / (timeToApex * timeToApex) * fallGravityMultiplier;
        float vy = Mathf.Sqrt(2f * gravity * knockbackHeight);
        rb.linearVelocity = new Vector2(knockbackVelocityX, vy);
    }

    private void HandleDash()
    {
        bool equipped = Loadout.IsEquipped(dash);

        if (!dashing && equipped && Input.GetKeyDown(KeyCode.LeftShift) && Time.time >= dashReadyTime)
        {
            dashing = true;
            dashEndTime = Time.time + dashDuration;
            dashDirection = moveInput != 0f ? moveInput : Facing;
            rising = false;
            ItemTimers.StartActive(dash, dashDuration);
        }

        if (dashing && Time.time >= dashEndTime)
        {
            dashing = false;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f); // no leftover vertical speed
            dashReadyTime = Time.time + dashCooldown;
            if (equipped) ItemTimers.StartCooldown(dash, dashCooldown);
        }
    }

    void UpdateAnimations()
    {
        animator.SetFloat("Speed", dashing ? 0f : Mathf.Abs(moveInput));
        animator.SetBool("Dash", dashing);

        // Driven by what the player is actually doing, so short hops and long falls look right.
        bool airborne = !isGrounded && !dashing;
        float vy = rb.linearVelocity.y;
        animator.SetBool("Jump", airborne && vy > 0.01f);
        animator.SetBool("Falling", airborne && vy <= 0.01f);
    }

    public void HurtPlayer(float amt)
    {
        Debug.Log("Player has taken damage!");
        playerHealth.Damage(amt);
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KatanaGame
{
    public enum PlayerState { Normal, Dash, DashSlash, Attack, HeavyCharge, HeavyAttack, Rewinding, Dead }

    /// <summary>
    /// Hızlı, keskin aksiyon-platform hareketi:
    /// koşma, değişken yükseklikte zıplama, coyote time, input buffer, double jump,
    /// duvarda kayma + duvardan zıplama (duvar tırmanma zinciri), atılma/yuvarlanma (dokunulmazlık),
    /// imlece doğru saldırı + itki, ağır (şarjlı) saldırı, atılırken kesik, tek yönlü platformdan aşağı inme.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PlayerInputReader))]
    public class PlayerController : MonoBehaviour, IDamageable
    {
        [Header("Koşma")]
        public float runSpeed = 9f;
        public float groundAccel = 90f;
        public float groundDecel = 120f;
        public float airAccel = 65f;
        public float airDecel = 35f;

        [Header("Zıplama")]
        public float jumpHeight = 3.2f;
        public float doubleJumpHeight = 2.5f;
        public float gravity = 65f;
        public float fallGravityMultiplier = 1.35f;
        [Tooltip("Zıplama tuşu erken bırakılırsa yukarı hız bununla çarpılır (kısa zıplama).")]
        public float jumpCutMultiplier = 0.45f;
        public float maxFallSpeed = 22f;
        public float coyoteTime = 0.1f;
        public float jumpBuffer = 0.12f;

        [Header("Duvar")]
        public float wallSlideSpeed = 3.5f;
        public Vector2 wallJumpVelocity = new Vector2(10f, 17f);
        [Tooltip("Duvardan zıpladıktan sonra yatay kontrolün azaldığı süre.")]
        public float wallJumpControlLock = 0.14f;

        [Header("Atılma (Dash / Roll)")]
        public float dashSpeed = 20f;
        public float dashDuration = 0.16f;
        public float dashCooldown = 0.35f;

        [Header("Atılan Kesik (atılırken saldırı)")]
        public float dashSlashSpeed = 30f;
        public float dashSlashDuration = 0.14f;
        public int dashSlashDamage = 2;
        public float dashSlashHitHeight = 1.4f;
        [Tooltip("Dash bittikten sonra bu süre içinde saldırırsan yine atılan kesik olur.")]
        public float dashSlashGrace = 0.06f;

        [Header("Saldırı")]
        [Tooltip("Açık: imlece doğru vurur. Kapalı: baktığı yöne vurur.")]
        public bool aimAttackAtMouse = true;
        public int attackDamage = 1;
        public float attackRange = 1.1f;
        public Vector2 attackHitbox = new Vector2(1.8f, 1.3f);
        public float attackDuration = 0.2f;
        public float attackActiveTime = 0.1f;
        public float attackCooldown = 0.32f;
        public float attackLunge = 9f;
        [Tooltip("Havada yukarı itkili saldırı, yere inene kadar kaç kez kullanılabilir.")]
        public int airAttackBoosts = 1;

        [Header("Ağır Saldırı")]
        public int heavyDamage = 3;
        public float heavyChargeTime = 0.45f;
        public float heavyChargeMoveMultiplier = 0.25f;
        public float heavyRange = 1.6f;
        public Vector2 heavyHitbox = new Vector2(3.2f, 2.2f);
        public float heavyDuration = 0.28f;
        public float heavyActiveTime = 0.12f;
        public float heavyLunge = 13f;
        public float heavyCooldown = 0.6f;

        [Header("Can")]
        public int maxHealth = 3;
        public float hurtInvulnerability = 0.6f;
        public float restartDelay = 2f;

        [Header("Fizik katmanları (boşsa otomatik: Ground / OneWay / Enemy)")]
        public LayerMask solidMask;
        public LayerMask oneWayMask;
        public LayerMask hitMask;
        public float dropThroughTime = 0.25f;

        [Header("Görsel")]
        public SpriteRenderer spriteRenderer;
        [Tooltip("State isimleri: Idle, Run, Jump, DoubleJump, Fall, WallSlide, Roll, Dash, DashSlash, Attack, HeavyCharge, HeavyAttack, Hurt, Death")]
        public Animator animator;
        public bool showDebugHitboxes = true;

        [Header("Efekt prefabları (SpriteFX, boş bırakılabilir)")]
        public SpriteFX slashFx;
        public SpriteFX heavySlashFx;
        public SpriteFX heavyChargeFx;
        public SpriteFX dashSlashFx;
        public SpriteFX hitSparkFx;
        public SpriteFX jumpDustFx;
        public SpriteFX doubleJumpFx;
        public SpriteFX landDustFx;
        public SpriteFX dashDustFx;
        public SpriteFX wallJumpDustFx;

        public event System.Action<int, int> HealthChanged;

        public PlayerState State => state;
        public int Facing => facing;
        public bool Grounded => grounded;
        public bool IsAlive => state != PlayerState.Dead;
        public int Health => health;
        public Vector2 Center => col != null ? (Vector2)col.bounds.center : (Vector2)transform.position;

        Rigidbody2D rb;
        BoxCollider2D col;
        PlayerInputReader input;

        PlayerState state;
        float stateTimer;
        int facing = 1;

        bool grounded, wasGrounded, wallSliding;
        Collider2D groundPlatform;
        int wallDir;
        float lastGroundedTime = -99f;
        int airJumpsUsed;
        bool airDashUsed;
        int airBoostsUsed;
        bool jumpCutAvailable;
        float wallJumpLockTimer;

        float dashCooldownTimer;
        int dashDir;
        float lastDashEndTime = -99f;
        bool dashSlashUsed;
        Vector2 dashSlashStart;

        float attackCooldownTimer, heavyCooldownTimer, activeTimer;
        Vector2 attackDir;
        readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();
        readonly List<Collider2D> overlapResults = new List<Collider2D>();
        SpriteFX activeChargeFx;

        int health;
        float invulnTimer, hurtAnimTimer;
        Coroutine restartRoutine;

        Collider2D ignoredPlatform;
        float dropTimer;

        string currentAnim;
        int animSerial, playedSerial;
        bool didDoubleJump;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<BoxCollider2D>();
            input = GetComponent<PlayerInputReader>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();

            if (solidMask == 0) solidMask = GameLayers.Solid;
            if (oneWayMask == 0) oneWayMask = GameLayers.Platforms;
            if (hitMask == 0) hitMask = GameLayers.Enemies;

            rb.gravityScale = 0f; // yerçekimini kendimiz uyguluyoruz
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            col.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };

            int playerLayer = gameObject.layer;
            int enemyLayer = LayerMask.NameToLayer(GameLayers.Enemy);
            if (enemyLayer >= 0) Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);

            if (spriteRenderer != null && spriteRenderer.sprite == null)
                spriteRenderer.sprite = Placeholder.Rect(10, 24, new Color32(230, 230, 240, 255), true);

            health = maxHealth;
        }

        void Start() => HealthChanged?.Invoke(health, maxHealth);

        // ------------------------------------------------------------------ FIZIK

        void FixedUpdate()
        {
            if (state == PlayerState.Dead || state == PlayerState.Rewinding) return;

            float dt = Time.fixedDeltaTime;
            TickTimers(dt);
            CheckSurroundings();

            Vector2 v = rb.linearVelocity;

            switch (state)
            {
                case PlayerState.Normal: NormalState(ref v, dt); break;
                case PlayerState.Dash: DashState(ref v, dt); break;
                case PlayerState.DashSlash: DashSlashState(ref v, dt); break;
                case PlayerState.Attack: AttackState(ref v, dt, false); break;
                case PlayerState.HeavyCharge: HeavyChargeState(ref v, dt); break;
                case PlayerState.HeavyAttack: AttackState(ref v, dt, true); break;
            }

            rb.linearVelocity = v;
        }

        void TickTimers(float dt)
        {
            stateTimer -= dt;
            activeTimer -= dt;
            dashCooldownTimer -= dt;
            attackCooldownTimer -= dt;
            heavyCooldownTimer -= dt;
            wallJumpLockTimer -= dt;
            invulnTimer -= dt;
            hurtAnimTimer -= dt;

            if (dropTimer > 0f)
            {
                dropTimer -= dt;
                if (dropTimer <= 0f && ignoredPlatform != null)
                {
                    Physics2D.IgnoreCollision(col, ignoredPlatform, false);
                    ignoredPlatform = null;
                }
            }
        }

        void CheckSurroundings()
        {
            Bounds b = col.bounds;
            wasGrounded = grounded;

            // Yer kontrolü: ayakların biraz üstünden aşağı kutu atışı.
            // queriesStartInColliders kapalı, böylece içinden geçtiğimiz tek yönlü platform "yer" sayılmaz.
            bool prev = Physics2D.queriesStartInColliders;
            Physics2D.queriesStartInColliders = false;
            Vector2 castOrigin = new Vector2(b.center.x, b.min.y + 0.1f);
            Vector2 castSize = new Vector2(b.size.x * 0.9f, 0.02f);
            RaycastHit2D solidHit = Physics2D.BoxCast(castOrigin, castSize, 0f, Vector2.down, 0.16f, solidMask);
            RaycastHit2D platHit = dropTimer > 0f ? default : Physics2D.BoxCast(castOrigin, castSize, 0f, Vector2.down, 0.16f, oneWayMask);
            Physics2D.queriesStartInColliders = prev;

            bool falling = rb.linearVelocity.y <= 0.05f;
            groundPlatform = (!solidHit && platHit) ? platHit.collider : null;
            grounded = falling && (solidHit || platHit);

            if (grounded)
            {
                lastGroundedTime = Time.time;
                airJumpsUsed = 0;
                airDashUsed = false;
                airBoostsUsed = 0;
                didDoubleJump = false;
                if (!wasGrounded) SpriteFX.Spawn(landDustFx, new Vector2(b.center.x, b.min.y));
            }

            // Duvar kontrolü (sadece katı zemin, tek yönlü platformlar duvar sayılmaz)
            Vector2 sideSize = new Vector2(0.06f, b.size.y * 0.6f);
            bool wallR = Physics2D.OverlapBox(new Vector2(b.max.x + 0.04f, b.center.y), sideSize, 0f, solidMask);
            bool wallL = Physics2D.OverlapBox(new Vector2(b.min.x - 0.04f, b.center.y), sideSize, 0f, solidMask);
            wallDir = wallR ? 1 : wallL ? -1 : 0;
        }

        // ------------------------------------------------------------------ STATE'LER

        void NormalState(ref Vector2 v, float dt)
        {
            float inputX = input.MoveX;
            if (inputX != 0f) facing = inputX > 0f ? 1 : -1;

            // --- yatay hareket
            float target = inputX * runSpeed;
            bool accelerating = Mathf.Abs(target) > 0.01f;
            float accel = grounded ? (accelerating ? groundAccel : groundDecel) : (accelerating ? airAccel : airDecel);
            if (Mathf.Abs(v.x) > runSpeed && Mathf.Sign(v.x) == Mathf.Sign(target)) accel = airDecel; // itki/dash momentumunu yumuşak bırak
            if (wallJumpLockTimer > 0f) accel *= 0.2f;
            v.x = Mathf.MoveTowards(v.x, target, accel * dt);

            // --- zıplama
            if (input.Buffered(input.JumpPressedAt, jumpBuffer))
            {
                bool coyote = Time.time - lastGroundedTime <= coyoteTime;
                if (input.DownHeld && grounded && groundPlatform != null)
                {
                    DropThrough(groundPlatform, ref v);
                    input.ConsumeJump();
                }
                else if (grounded || coyote)
                {
                    Jump(ref v, jumpHeight);
                    SpriteFX.Spawn(jumpDustFx, new Vector2(col.bounds.center.x, col.bounds.min.y));
                }
                else if (wallDir != 0)
                {
                    WallJump(ref v);
                }
                else if (airJumpsUsed < 1)
                {
                    airJumpsUsed++;
                    didDoubleJump = true;
                    Jump(ref v, doubleJumpHeight);
                    SpriteFX.Spawn(doubleJumpFx, new Vector2(col.bounds.center.x, col.bounds.min.y));
                }
            }

            // --- kısa zıplama (tuş erken bırakıldı)
            if (jumpCutAvailable && !input.JumpHeld && v.y > 0f)
            {
                v.y *= jumpCutMultiplier;
                jumpCutAvailable = false;
            }

            ApplyGravity(ref v, dt, inputX);

            // --- geçişler
            if (TryStartDashSlashFromGrace(ref v)) return;
            if (TryStartDash(ref v)) return;
            if (TryStartHeavy()) return;
            TryStartAttack(ref v);
        }

        void ApplyGravity(ref Vector2 v, float dt, float inputX, float gravityMul = 1f)
        {
            float g = gravity * gravityMul * (v.y < 0f ? fallGravityMultiplier : 1f);
            v.y -= g * dt;

            float maxFall = maxFallSpeed;
            wallSliding = !grounded && wallDir != 0 && v.y < 0f && Mathf.Approximately(Mathf.Sign(inputX), wallDir) && inputX != 0f;
            if (wallSliding)
            {
                maxFall = wallSlideSpeed;
                facing = -wallDir; // duvara sırtını dönmüş görünsün (çizime göre değiştirebilirsin)
                airJumpsUsed = 0;
            }
            if (v.y < -maxFall) v.y = Mathf.MoveTowards(v.y, -maxFall, gravity * 3f * dt);
        }

        void Jump(ref Vector2 v, float height)
        {
            v.y = Mathf.Sqrt(2f * gravity * height);
            jumpCutAvailable = true;
            lastGroundedTime = -99f; // coyote tekrar kullanılamasın
            grounded = false;
            input.ConsumeJump();
        }

        void WallJump(ref Vector2 v)
        {
            v.x = -wallDir * wallJumpVelocity.x;
            v.y = wallJumpVelocity.y;
            facing = -wallDir;
            wallJumpLockTimer = wallJumpControlLock;
            jumpCutAvailable = true;
            airJumpsUsed = 0;
            airDashUsed = false;
            airBoostsUsed = 0;
            input.ConsumeJump();
            Bounds b = col.bounds;
            SpriteFX.Spawn(wallJumpDustFx, new Vector2(wallDir > 0 ? b.max.x : b.min.x, b.center.y), 0f, wallDir > 0);
        }

        void DropThrough(Collider2D platform, ref Vector2 v)
        {
            Physics2D.IgnoreCollision(col, platform, true);
            ignoredPlatform = platform;
            dropTimer = dropThroughTime;
            v.y = -4f;
            grounded = false;
        }

        // ---- Dash
        bool TryStartDash(ref Vector2 v)
        {
            if (!input.Buffered(input.DashPressedAt, 0.1f) || dashCooldownTimer > 0f) return false;
            if (!grounded && airDashUsed) return false;
            input.ConsumeDash();

            float inputX = input.MoveX;
            dashDir = inputX != 0f ? (inputX > 0f ? 1 : -1) : facing;
            facing = dashDir;
            if (!grounded) airDashUsed = true;
            dashSlashUsed = false;
            DestroyChargeFx();

            SetState(PlayerState.Dash, dashDuration);
            v = new Vector2(dashDir * dashSpeed, 0f);
            Bounds b = col.bounds;
            SpriteFX.Spawn(dashDustFx, new Vector2(b.center.x, b.min.y), 0f, dashDir < 0);
            return true;
        }

        void DashState(ref Vector2 v, float dt)
        {
            v.x = dashDir * dashSpeed;
            v.y = grounded ? -2f : 0f;

            if (input.Buffered(input.AttackPressedAt, 0.1f))
            {
                input.ConsumeAttack();
                StartDashSlash(ref v);
                return;
            }

            if (stateTimer <= 0f)
            {
                lastDashEndTime = Time.time;
                dashCooldownTimer = dashCooldown;
                v.x = dashDir * runSpeed;
                SetState(PlayerState.Normal, 0f);
            }
        }

        // ---- Atılan kesik
        bool TryStartDashSlashFromGrace(ref Vector2 v)
        {
            if (dashSlashUsed || Time.time - lastDashEndTime > dashSlashGrace) return false;
            if (!input.Buffered(input.AttackPressedAt, 0.1f)) return false;
            input.ConsumeAttack();
            StartDashSlash(ref v);
            return true;
        }

        void StartDashSlash(ref Vector2 v)
        {
            dashSlashUsed = true;
            dashSlashStart = rb.position;
            hitThisSwing.Clear();
            SetState(PlayerState.DashSlash, dashSlashDuration);
            v = new Vector2(dashDir * dashSlashSpeed, 0f);
            SpriteFX.Spawn(dashSlashFx, Center, 0f, dashDir < 0);
            CameraFollow.Shake(0.12f, 0.12f);
        }

        void DashSlashState(ref Vector2 v, float dt)
        {
            v = new Vector2(dashDir * dashSlashSpeed, 0f);

            // Başlangıçtan şu ana kadar geçtiğimiz tüm yolu tara: aradaki her düşman kesilir.
            Vector2 from = dashSlashStart, to = rb.position + v * dt;
            float h = col.bounds.size.y * 0.5f;
            Vector2 center = (from + to) * 0.5f + Vector2.up * h;
            Vector2 size = new Vector2(Mathf.Abs(to.x - from.x) + col.bounds.size.x, dashSlashHitHeight);
            DoHits(center, size, 0f, new Vector2(dashDir, 0f), dashSlashDamage, true);

            if (stateTimer <= 0f)
            {
                if (showDebugHitboxes && dashSlashFx == null) Placeholder.FlashBox(center, size, 0f, new Color(1f, 0.3f, 0.3f, 0.35f), 0.1f);
                v.x = dashDir * runSpeed;
                attackCooldownTimer = attackCooldown;
                dashCooldownTimer = dashCooldown;
                invulnTimer = Mathf.Max(invulnTimer, 0.1f);
                SetState(PlayerState.Normal, 0f);
            }
        }

        // ---- Saldırı
        Vector2 AimDirection()
        {
            if (!aimAttackAtMouse) return new Vector2(facing, 0f);
            Vector2 d = input.MouseWorld - Center;
            return d.sqrMagnitude < 0.01f ? new Vector2(facing, 0f) : d.normalized;
        }

        void TryStartAttack(ref Vector2 v)
        {
            if (!input.Buffered(input.AttackPressedAt, 0.12f) || attackCooldownTimer > 0f) return;
            input.ConsumeAttack();

            attackDir = AimDirection();
            if (Mathf.Abs(attackDir.x) > 0.05f) facing = attackDir.x > 0f ? 1 : -1;
            hitThisSwing.Clear();
            attackCooldownTimer = attackCooldown;
            activeTimer = attackActiveTime;
            SetState(PlayerState.Attack, attackDuration);
            ApplyLunge(ref v, attackDir * attackLunge);

            SpriteFX.SpawnAimed(slashFx, Center + attackDir * attackRange, attackDir, transform);
            if (showDebugHitboxes && slashFx == null)
                Placeholder.FlashBox(Center + attackDir * attackRange, attackHitbox, Angle(attackDir), new Color(1f, 1f, 1f, 0.35f));
        }

        void ApplyLunge(ref Vector2 v, Vector2 lunge)
        {
            if (grounded)
            {
                v.x = lunge.x;
                if (lunge.y > 0f) v.y = lunge.y * 0.6f;
            }
            else if (lunge.y > 0f)
            {
                // Havada yukarı itki sınırlı: yoksa saldırarak sonsuza kadar uçarsın.
                if (airBoostsUsed < airAttackBoosts) { airBoostsUsed++; v = lunge; }
                else v.x = lunge.x;
            }
            else
            {
                v.x = lunge.x;
                v.y = Mathf.Min(v.y, lunge.y);
            }
            jumpCutAvailable = false;
        }

        bool TryStartHeavy()
        {
            if (!input.Buffered(input.HeavyPressedAt, 0.12f) || heavyCooldownTimer > 0f) return false;
            input.ConsumeHeavy();
            SetState(PlayerState.HeavyCharge, heavyChargeTime);
            DestroyChargeFx();
            activeChargeFx = SpriteFX.Spawn(heavyChargeFx, Center, 0f, false, transform);
            return true;
        }

        void HeavyChargeState(ref Vector2 v, float dt)
        {
            Vector2 aim = AimDirection();
            if (Mathf.Abs(aim.x) > 0.05f) facing = aim.x > 0f ? 1 : -1;

            float target = input.MoveX * runSpeed * heavyChargeMoveMultiplier;
            v.x = Mathf.MoveTowards(v.x, target, groundDecel * dt);
            ApplyGravity(ref v, dt, 0f, grounded ? 1f : 0.35f); // havada şarj ederken süzülür
            if (!grounded) v.y = Mathf.Max(v.y, -6f);

            if (showDebugHitboxes && heavyChargeFx == null && spriteRenderer != null)
                spriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.5f, 0.2f), Mathf.PingPong(Time.time * 12f, 1f));

            // Şarj sırasında atılma ile iptal edilebilir
            if (TryStartDash(ref v)) { ResetTint(); return; }

            if (stateTimer <= 0f)
            {
                ResetTint();
                DestroyChargeFx();
                attackDir = aim;
                hitThisSwing.Clear();
                activeTimer = heavyActiveTime;
                heavyCooldownTimer = heavyCooldown;
                attackCooldownTimer = attackCooldown;
                SetState(PlayerState.HeavyAttack, heavyDuration);
                airBoostsUsed = Mathf.Max(0, airBoostsUsed - 1);
                ApplyLunge(ref v, attackDir * heavyLunge);
                CameraFollow.Shake(0.2f, 0.18f);

                SpriteFX.SpawnAimed(heavySlashFx, Center + attackDir * heavyRange, attackDir, transform);
                if (showDebugHitboxes && heavySlashFx == null)
                    Placeholder.FlashBox(Center + attackDir * heavyRange, heavyHitbox, Angle(attackDir), new Color(1f, 0.6f, 0.2f, 0.4f), 0.12f);
            }
        }

        void AttackState(ref Vector2 v, float dt, bool heavy)
        {
            v.x = Mathf.MoveTowards(v.x, 0f, airDecel * dt);
            ApplyGravity(ref v, dt, 0f);

            if (activeTimer > 0f)
            {
                float range = heavy ? heavyRange : attackRange;
                Vector2 size = heavy ? heavyHitbox : attackHitbox;
                DoHits(Center + attackDir * range, size, Angle(attackDir), attackDir, heavy ? heavyDamage : attackDamage, heavy);
            }

            if (stateTimer <= 0f) SetState(PlayerState.Normal, 0f);
        }

        void DoHits(Vector2 center, Vector2 size, float angle, Vector2 dir, int damage, bool heavy)
        {
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = hitMask, useTriggers = true };
            overlapResults.Clear();
            Physics2D.OverlapBox(center, size, angle, filter, overlapResults);

            bool anyHit = false;
            foreach (var c in overlapResults)
            {
                var d = c.GetComponentInParent<IDamageable>();
                if (d == null || ReferenceEquals(d, this) || !d.IsAlive || hitThisSwing.Contains(d)) continue;
                hitThisSwing.Add(d);
                Vector2 point = c.ClosestPoint(Center);
                d.TakeDamage(new DamageInfo(damage, dir, point, gameObject, heavy));
                SpriteFX.SpawnAimed(hitSparkFx, point, dir);
                anyHit = true;
            }

            if (anyHit)
            {
                HitStop.Do(heavy ? 0.09f : 0.045f);
                CameraFollow.Shake(heavy ? 0.25f : 0.1f, heavy ? 0.2f : 0.1f);
            }
        }

        static float Angle(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

        void SetState(PlayerState s, float duration)
        {
            state = s;
            stateTimer = duration;
            if (s == PlayerState.Attack || s == PlayerState.HeavyAttack || s == PlayerState.DashSlash) animSerial++;
        }

        void DestroyChargeFx()
        {
            if (activeChargeFx != null) Destroy(activeChargeFx.gameObject);
            activeChargeFx = null;
        }

        void ResetTint()
        {
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
        }

        // ------------------------------------------------------------------ HASAR / ÖLÜM

        public bool IsInvulnerable =>
            state == PlayerState.Dash || state == PlayerState.DashSlash || state == PlayerState.Rewinding ||
            state == PlayerState.Dead || invulnTimer > 0f;

        public void TakeDamage(DamageInfo info)
        {
            if (IsInvulnerable) return;

            health = Mathf.Max(0, health - info.amount);
            HealthChanged?.Invoke(health, maxHealth);
            BloodSystem.Spray(Center, info.direction, info.heavy ? 40 : 20);
            CameraFollow.Shake(0.2f, 0.2f);
            HitStop.Do(0.06f);

            if (health <= 0) { Die(info); return; }

            invulnTimer = hurtInvulnerability;
            hurtAnimTimer = 0.25f;
            DestroyChargeFx();
            ResetTint();
            SetState(PlayerState.Normal, 0f);
            rb.linearVelocity = new Vector2(info.direction.x * 8f, 7f);
        }

        void Die(DamageInfo info)
        {
            DestroyChargeFx();
            ResetTint();
            state = PlayerState.Dead;
            rb.linearVelocity = new Vector2(info.direction.x * 6f, 5f);
            BloodSystem.Spray(Center, info.direction, 70, 14f, 70f);
            if (restartRoutine != null) StopCoroutine(restartRoutine);
            restartRoutine = StartCoroutine(RestartAfterDelay());
        }

        IEnumerator RestartAfterDelay()
        {
            // Ölünce düşmeye devam etsin
            float t = 0f;
            while (t < restartDelay)
            {
                t += Time.deltaTime;
                var v = rb.linearVelocity;
                v.x = Mathf.MoveTowards(v.x, 0f, 20f * Time.deltaTime);
                v.y = Mathf.Max(v.y - gravity * Time.deltaTime, -maxFallSpeed);
                rb.linearVelocity = v;
                yield return null;
            }
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ------------------------------------------------------------------ GERİ SARMA (TimeRewind çağırır)

        public void BeginRewind()
        {
            if (restartRoutine != null) { StopCoroutine(restartRoutine); restartRoutine = null; }
            if (state == PlayerState.Dead)
            {
                health = maxHealth;
                HealthChanged?.Invoke(health, maxHealth);
            }
            DestroyChargeFx();
            ResetTint();
            if (ignoredPlatform != null) { Physics2D.IgnoreCollision(col, ignoredPlatform, false); ignoredPlatform = null; dropTimer = 0f; }
            state = PlayerState.Rewinding;
        }

        public void SetFacing(int dir) { if (dir != 0) facing = dir > 0 ? 1 : -1; }

        public void EndRewind(Vector2 velocity)
        {
            state = PlayerState.Normal;
            stateTimer = 0f;
            invulnTimer = 0.3f;
            rb.linearVelocity = velocity;
        }

        // ------------------------------------------------------------------ GÖRSEL

        void Update()
        {
            if (spriteRenderer == null) return;

            spriteRenderer.flipX = facing < 0;

            // Hasar sonrası dokunulmazlıkta yanıp sönme
            bool blink = invulnTimer > 0f && state == PlayerState.Normal && Mathf.Repeat(Time.time * 20f, 1f) > 0.5f;
            var c = spriteRenderer.color;
            c.a = blink ? 0.3f : 1f;
            spriteRenderer.color = c;

            PlayAnim(PickAnim());
        }

        string PickAnim()
        {
            switch (state)
            {
                case PlayerState.Dead: return "Death";
                case PlayerState.Dash: return grounded ? "Roll" : "Dash";
                case PlayerState.DashSlash: return "DashSlash";
                case PlayerState.Attack: return "Attack";
                case PlayerState.HeavyCharge: return "HeavyCharge";
                case PlayerState.HeavyAttack: return "HeavyAttack";
                case PlayerState.Rewinding: return currentAnim;
            }
            if (hurtAnimTimer > 0f) return "Hurt";
            if (grounded) return Mathf.Abs(rb.linearVelocity.x) > 0.5f ? "Run" : "Idle";
            if (wallSliding) return "WallSlide";
            if (rb.linearVelocity.y > 0f) return didDoubleJump ? "DoubleJump" : "Jump";
            return "Fall";
        }

        void PlayAnim(string name)
        {
            if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(name)) return;
            bool restart = animSerial != playedSerial;
            if (name == currentAnim && !restart) return;

            int hash = Animator.StringToHash(name);
            if (!animator.HasState(0, hash))
            {
                // Bu animasyonu henüz çizmediysen yakın bir yedeğe düş
                if (name == "DoubleJump") { PlayAnim("Jump"); return; }
                if (name == "Roll") { PlayAnim("Dash"); return; }
                currentAnim = name;
                playedSerial = animSerial;
                return;
            }
            animator.Play(hash, 0, 0f);
            currentAnim = name;
            playedSerial = animSerial;
        }

        void OnDrawGizmosSelected()
        {
            var c = GetComponent<BoxCollider2D>();
            if (c == null) return;
            Bounds b = c.bounds;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube((Vector2)b.center + Vector2.right * attackRange, attackHitbox);
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireCube((Vector2)b.center + Vector2.right * heavyRange, heavyHitbox);
        }
    }
}

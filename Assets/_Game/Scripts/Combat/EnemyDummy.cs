using System.Collections;
using UnityEngine;

namespace KatanaGame
{
    /// <summary>
    /// Test düşmanı (antrenman mankeni). Vurulunca kan saçar, geri savrulur, ölür ve
    /// isteğe bağlı olarak birkaç saniye sonra yeniden doğar. Dokunursan oyuncuya hasar verir
    /// (atılma/yuvarlanmanın dokunulmazlığını denemek için).
    /// Gerçek düşman yapay zekasını bunun üstüne kurabilirsin.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class EnemyDummy : MonoBehaviour, IDamageable
    {
        public int maxHealth = 3;
        public float knockback = 7f;
        public float heavyKnockback = 14f;
        public int touchDamage = 1;
        public bool respawn = true;
        public float respawnDelay = 3f;

        [Header("Görsel (boş bırakılabilir)")]
        public SpriteRenderer spriteRenderer;
        [Tooltip("State isimleri: Idle, Hurt, Death")]
        public Animator animator;
        public SpriteFX hitFx;
        public SpriteFX deathFx;

        public bool IsAlive => health > 0;

        Rigidbody2D rb;
        Collider2D col;
        int health;
        Vector3 spawnPos;
        Coroutine flashRoutine;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer != null && spriteRenderer.sprite == null)
                spriteRenderer.sprite = Placeholder.Rect(12, 24, new Color32(200, 60, 70, 255), true);
            rb.freezeRotation = true;
            if (rb.gravityScale == 1f) rb.gravityScale = 4f;
            spawnPos = transform.position;
            health = maxHealth;
        }

        void FixedUpdate()
        {
            if (!IsAlive || touchDamage <= 0) return;
            var b = col.bounds;
            var hit = Physics2D.OverlapBox(b.center, b.size, 0f, LayerMask.GetMask(GameLayers.Player));
            if (hit != null)
            {
                var p = hit.GetComponentInParent<PlayerController>();
                if (p != null && p.IsAlive)
                {
                    Vector2 dir = new Vector2(Mathf.Sign(p.transform.position.x - transform.position.x), 0.3f);
                    p.TakeDamage(new DamageInfo(touchDamage, dir, p.Center, gameObject));
                }
            }
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return;
            health -= info.amount;

            float kb = info.heavy ? heavyKnockback : knockback;
            rb.linearVelocity = new Vector2(info.direction.x * kb, Mathf.Max(3f, info.direction.y * kb));

            BloodSystem.Spray(info.point, info.direction, info.heavy ? 35 : 15);
            SpriteFX.SpawnAimed(hitFx, info.point, info.direction);

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Flash());

            if (health <= 0) Die(info);
            else Play("Hurt");
        }

        void Die(DamageInfo info)
        {
            BloodSystem.Spray(info.point, info.direction, 60, 15f, 55f);
            BloodSystem.Spray(col.bounds.center, Vector2.up, 20, 8f, 80f);
            SpriteFX.Spawn(deathFx, col.bounds.center);
            Play("Death");
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                // Animasyon yoksa: yere yatır
                transform.rotation = Quaternion.Euler(0, 0, info.direction.x > 0 ? -90f : 90f);
                if (spriteRenderer != null) spriteRenderer.color = new Color(0.5f, 0.2f, 0.25f);
            }
            if (respawn) StartCoroutine(Respawn());
        }

        IEnumerator Respawn()
        {
            yield return new WaitForSeconds(respawnDelay);
            transform.SetPositionAndRotation(spawnPos, Quaternion.identity);
            rb.linearVelocity = Vector2.zero;
            health = maxHealth;
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            Play("Idle");
        }

        IEnumerator Flash()
        {
            if (spriteRenderer == null) yield break;
            spriteRenderer.color = new Color(1f, 0.4f, 0.4f);
            yield return new WaitForSeconds(0.08f);
            if (IsAlive) spriteRenderer.color = Color.white;
        }

        void Play(string state)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            int h = Animator.StringToHash(state);
            if (animator.HasState(0, h)) animator.Play(h, 0, 0f);
        }
    }
}

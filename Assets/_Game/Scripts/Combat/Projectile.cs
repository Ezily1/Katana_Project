using UnityEngine;

namespace KatanaGame
{
    /// <summary>Düz giden mermi. Her karede ışın atar, böylece hızlı olsa da duvarın içinden geçmez.</summary>
    public class Projectile : MonoBehaviour
    {
        public float lifetime = 2f;
        public bool rotateToDirection = true;

        Vector2 dir;
        float speed;
        int damage;
        LayerMask mask;
        GameObject owner;
        SpriteFX impactFx;
        float life;
        bool launched;

        public static Projectile CreatePlaceholder()
        {
            var go = new GameObject("Bullet");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Placeholder.Rect(5, 1, new Color32(255, 240, 150, 255));
            sr.sortingOrder = 25;
            return go.AddComponent<Projectile>();
        }

        public void Launch(Vector2 position, Vector2 direction, float speed, int damage, LayerMask mask, GameObject owner, SpriteFX impactFx)
        {
            transform.position = position;
            dir = direction.normalized;
            this.speed = speed;
            this.damage = damage;
            this.mask = mask;
            this.owner = owner;
            this.impactFx = impactFx;
            if (rotateToDirection) transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            launched = true;
        }

        void Update()
        {
            if (!launched) return;
            float dt = Time.deltaTime;
            life += dt;
            if (life > lifetime) { Destroy(gameObject); return; }

            Vector2 pos = transform.position;
            float dist = speed * dt;
            var hits = Physics2D.RaycastAll(pos, dir, dist, mask);
            foreach (var hit in hits)
            {
                if (owner != null && hit.collider.transform.IsChildOf(owner.transform)) continue;

                var d = hit.collider.GetComponentInParent<IDamageable>();
                if (d != null)
                {
                    if (!d.IsAlive) continue;
                    d.TakeDamage(new DamageInfo(damage, dir, hit.point, owner));
                    HitStop.Do(0.03f);
                }
                float angle = Mathf.Atan2(hit.normal.y, hit.normal.x) * Mathf.Rad2Deg;
                SpriteFX.Spawn(impactFx, hit.point, angle);
                Destroy(gameObject);
                return;
            }
            transform.position = pos + dir * dist;
        }
    }
}

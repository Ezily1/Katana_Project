using UnityEngine;

namespace KatanaGame
{
    /// <summary>
    /// İmlece doğru ateş eden tabanca. Şarjörde 5 mermi var; 5'i de bitince
    /// 10 saniyelik bekleme süresine (dolum) girer, sonra şarjör tekrar dolar.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerGun : MonoBehaviour
    {
        public int magazineSize = 5;
        public float reloadTime = 10f;
        [Tooltip("İki atış arası en kısa süre")]
        public float fireInterval = 0.15f;
        public float bulletSpeed = 40f;
        public int damage = 1;
        [Tooltip("Mermi gövde merkezinden bu kadar uzakta çıkar")]
        public float muzzleDistance = 0.8f;
        public float recoil = 4f;

        [Header("Görsel (boş bırakılabilir)")]
        public Projectile bulletPrefab;
        public SpriteFX muzzleFlashFx;
        public SpriteFX bulletImpactFx;
        public SpriteFX shellFx;

        public LayerMask hitMask;

        public int Ammo { get; private set; }
        public bool Reloading => reloadTimer > 0f;
        /// <summary>0..1, dolum ilerlemesi (HUD için)</summary>
        public float ReloadProgress => Reloading ? 1f - reloadTimer / reloadTime : 1f;
        public event System.Action AmmoChanged;

        PlayerController player;
        PlayerInputReader input;
        Rigidbody2D rb;
        float reloadTimer, fireTimer;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            input = GetComponent<PlayerInputReader>();
            rb = GetComponent<Rigidbody2D>();
            if (hitMask == 0) hitMask = GameLayers.Solid | GameLayers.Enemies;
            Ammo = magazineSize;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            fireTimer -= dt;
            if (reloadTimer > 0f)
            {
                reloadTimer -= dt;
                if (reloadTimer <= 0f)
                {
                    Ammo = magazineSize;
                    AmmoChanged?.Invoke();
                }
            }

            if (!input.Buffered(input.ShootPressedAt, 0.1f)) return;
            if (Ammo <= 0 || fireTimer > 0f) return;
            var s = player.State;
            if (s == PlayerState.Dead || s == PlayerState.Rewinding) return;

            input.ConsumeShoot();
            Fire();
        }

        void Fire()
        {
            Vector2 origin = player.Center;
            Vector2 dir = input.MouseWorld - origin;
            dir = dir.sqrMagnitude < 0.01f ? new Vector2(player.Facing, 0f) : dir.normalized;
            Vector2 muzzle = origin + dir * muzzleDistance;

            Projectile bullet = bulletPrefab != null ? Instantiate(bulletPrefab) : Projectile.CreatePlaceholder();
            bullet.Launch(muzzle, dir, bulletSpeed, damage, hitMask, gameObject, bulletImpactFx);

            SpriteFX.SpawnAimed(muzzleFlashFx, muzzle, dir);
            SpriteFX.Spawn(shellFx, origin, 0f, dir.x > 0f);
            CameraFollow.Shake(0.07f, 0.08f);
            player.SetFacing(dir.x > 0f ? 1 : -1);

            var v = rb.linearVelocity;
            v.x -= dir.x * recoil;
            rb.linearVelocity = v;

            fireTimer = fireInterval;
            Ammo--;
            if (Ammo <= 0) reloadTimer = reloadTime;
            AmmoChanged?.Invoke();
        }
    }
}

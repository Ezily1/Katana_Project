using UnityEngine;

namespace KatanaGame
{
    /// <summary>
    /// Son N saniyedeki konumları kaydeder. Tuşa basınca ekran grileşir (TV efekti) ve
    /// oyuncu kaydedilen yolu geriye doğru hızlıca oynatarak N saniye önceki konumuna döner.
    /// Ölüyken de basılabilir: geri sarma oyuncuyu canlandırır.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class TimeRewind : MonoBehaviour
    {
        public float rewindSeconds = 4f;
        [Tooltip("Geri sarma animasyonu kaç saniye sürsün (4 saniyelik yol bu sürede geri oynatılır).")]
        public float playbackDuration = 0.6f;
        public float cooldown = 6f;
        public SpriteFX rewindStartFx;
        public SpriteFX rewindEndFx;

        struct Frame { public Vector2 pos; public Vector2 vel; public int facing; }

        PlayerController player;
        PlayerInputReader input;
        Rigidbody2D rb;
        Frame[] buffer;
        int head, count;
        bool rewinding;
        float stepAccumulator, framesPerStep;
        float cooldownTimer;
        RigidbodyType2D originalBodyType;

        public bool IsRewinding => rewinding;
        public bool Ready => !rewinding && cooldownTimer <= 0f;
        /// <summary>0 = yeni kullanıldı, 1 = hazır (HUD için)</summary>
        public float Charge => cooldown <= 0f ? 1f : 1f - Mathf.Clamp01(cooldownTimer / cooldown);

        void Awake()
        {
            player = GetComponent<PlayerController>();
            input = GetComponent<PlayerInputReader>();
            rb = GetComponent<Rigidbody2D>();
            buffer = new Frame[Mathf.CeilToInt(rewindSeconds / Time.fixedDeltaTime) + 1];
        }

        void Update()
        {
            if (input.Buffered(input.RewindPressedAt, 0.1f) && Ready && count > 1)
            {
                input.ConsumeRewind();
                Begin();
            }
        }

        void FixedUpdate()
        {
            if (rewinding) { Playback(); return; }

            cooldownTimer -= Time.fixedDeltaTime;
            if (player.State == PlayerState.Dead) return; // ölü anları kaydetme

            buffer[head] = new Frame { pos = rb.position, vel = rb.linearVelocity, facing = player.Facing };
            head = (head + 1) % buffer.Length;
            if (count < buffer.Length) count++;
        }

        void Begin()
        {
            rewinding = true;
            player.BeginRewind();
            originalBodyType = rb.bodyType;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
            framesPerStep = count / Mathf.Max(1f, playbackDuration / Time.fixedDeltaTime);
            stepAccumulator = 0f;
            RewindScreenEffect.Play(true);
            SpriteFX.Spawn(rewindStartFx, player.Center);
        }

        void Playback()
        {
            stepAccumulator += framesPerStep;
            int steps = Mathf.FloorToInt(stepAccumulator);
            stepAccumulator -= steps;

            // En yeni kareden geriye doğru kareleri at
            for (int i = 0; i < steps && count > 1; i++)
            {
                head = (head - 1 + buffer.Length) % buffer.Length;
                count--;
            }

            Frame f = buffer[(head - 1 + buffer.Length) % buffer.Length];
            rb.MovePosition(f.pos);
            player.SetFacing(f.facing);

            if (count <= 1) End(f);
        }

        void End(Frame last)
        {
            rewinding = false;
            rb.bodyType = originalBodyType;
            rb.position = last.pos;
            player.EndRewind(last.vel);
            count = 0;
            head = 0;
            cooldownTimer = cooldown;
            RewindScreenEffect.Play(false);
            SpriteFX.Spawn(rewindEndFx, player.Center);
            CameraFollow.Shake(0.1f, 0.15f);
        }
    }
}

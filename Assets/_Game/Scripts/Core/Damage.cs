using UnityEngine;

namespace KatanaGame
{
    /// <summary>Hasar alabilen her şey (düşman, oyuncu, kırılabilir obje) bunu uygular.</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(DamageInfo info);
    }

    public struct DamageInfo
    {
        public int amount;
        public Vector2 direction;   // vuruşun yönü (kan bu yöne saçılır)
        public Vector2 point;       // isabet noktası
        public GameObject source;
        public bool heavy;          // ağır saldırı / atılan kesik -> daha fazla kan, sarsıntı

        public DamageInfo(int amount, Vector2 direction, Vector2 point, GameObject source, bool heavy = false)
        {
            this.amount = amount;
            this.direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right;
            this.point = point;
            this.source = source;
            this.heavy = heavy;
        }
    }

    /// <summary>Katman isimleri tek yerde. Menüdeki "Katana > Katmanları Kur" bunları oluşturur.</summary>
    public static class GameLayers
    {
        public const string Ground = "Ground";
        public const string OneWay = "OneWay";
        public const string Player = "Player";
        public const string Enemy = "Enemy";

        public static LayerMask Solid => LayerMask.GetMask(Ground);
        public static LayerMask Platforms => LayerMask.GetMask(OneWay);
        public static LayerMask AllSurfaces => LayerMask.GetMask(Ground, OneWay);
        public static LayerMask Enemies => LayerMask.GetMask(Enemy);
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace KatanaGame
{
    /// <summary>
    /// Oyuncu girdisi. Tuşlar GameSettings'ten okunur (ana menü > Settings > Controls'tan değiştirilir).
    /// "Basıldı" olayları zaman damgası olarak tutulur; böylece tuşa biraz erken bassan bile
    /// (input buffer) hareket gerçekleşir.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        public float MoveX { get; private set; }
        public bool DownHeld { get; private set; }
        public bool JumpHeld { get; private set; }
        public Vector2 MouseWorld { get; private set; }

        public float JumpPressedAt { get; private set; } = -99f;
        public float DashPressedAt { get; private set; } = -99f;
        public float AttackPressedAt { get; private set; } = -99f;
        public float HeavyPressedAt { get; private set; } = -99f;
        public float ShootPressedAt { get; private set; } = -99f;
        public float RewindPressedAt { get; private set; } = -99f;

        Camera cam;

        void Update()
        {
            if (cam == null) cam = Camera.main;
            float now = Time.time;

            MoveX = (GameSettings.IsPressed(GameAction.MoveRight) ? 1f : 0f) - (GameSettings.IsPressed(GameAction.MoveLeft) ? 1f : 0f);
            DownHeld = GameSettings.IsPressed(GameAction.Down);
            JumpHeld = GameSettings.IsPressed(GameAction.Jump);

            if (GameSettings.WasPressed(GameAction.Jump)) JumpPressedAt = now;
            if (GameSettings.WasPressed(GameAction.Dash)) DashPressedAt = now;
            if (GameSettings.WasPressed(GameAction.Attack)) AttackPressedAt = now;
            if (GameSettings.WasPressed(GameAction.HeavyAttack)) HeavyPressedAt = now;
            if (GameSettings.WasPressed(GameAction.Shoot)) ShootPressedAt = now;
            if (GameSettings.WasPressed(GameAction.Rewind)) RewindPressedAt = now;

            var mouse = Mouse.current;
            if (mouse != null && cam != null) MouseWorld = cam.ScreenToWorldPoint(mouse.position.ReadValue());
        }

        public bool Buffered(float pressedAt, float window) => Time.time - pressedAt <= window;

        public void ConsumeJump() => JumpPressedAt = -99f;
        public void ConsumeDash() => DashPressedAt = -99f;
        public void ConsumeAttack() => AttackPressedAt = -99f;
        public void ConsumeHeavy() => HeavyPressedAt = -99f;
        public void ConsumeShoot() => ShootPressedAt = -99f;
        public void ConsumeRewind() => RewindPressedAt = -99f;
    }
}

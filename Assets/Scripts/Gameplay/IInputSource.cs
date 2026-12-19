using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>What the player wants to do this frame. Keyboard, gamepad, touch or a test bot can each implement this.</summary>
    public interface IInputSource
    {
        Vector2 Move { get; }          // -1..1 on each axis
        bool UpHeld { get; }
        bool FlapPressed { get; }      // jump/flap edge
        bool JumpHeld { get; }
        bool FireHeld { get; }
        bool DashPressed { get; }
        bool BombPressed { get; }
        bool BankPressed { get; }      // trench-run turn-around
        void Update(float dt);         // bots advance their own state here
    }

    public class KeyboardInput : IInputSource
    {
        public Vector2 Move { get { return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")); } }
        public bool UpHeld { get { return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || Input.GetAxisRaw("Vertical") > 0.3f; } }
        public bool FlapPressed { get { return Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow); } }
        public bool JumpHeld { get { return Input.GetButton("Jump"); } }
        public bool FireHeld { get { return Input.GetButton("Fire1") || Input.GetKey(KeyCode.J) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.X); } }
        public bool DashPressed { get { return Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.K); } }
        public bool BombPressed { get { return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.L) || Input.GetMouseButtonDown(1); } }
        public bool BankPressed { get { return Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftControl); } }
        public void Update(float dt) { }
    }

    /// <summary>Plays the game by itself: used by the -smoke self-test to exercise every era without a human.</summary>
    public class BotInput : IInputSource
    {
        float t, dirT, moveX, moveY; bool flap, dash, bomb, bank;
        public Vector2 Move { get { return new Vector2(moveX, moveY); } }
        public bool UpHeld { get { return moveY > 0.2f; } }
        public bool FlapPressed { get { return flap; } }
        public bool JumpHeld { get { return moveY > 0.2f; } }
        public bool FireHeld { get { return true; } }
        public bool DashPressed { get { return dash; } }
        public bool BombPressed { get { return bomb; } }
        public bool BankPressed { get { return bank; } }
        public void Update(float dt)
        {
            t += dt; dirT -= dt; flap = dash = bomb = bank = false;
            var p = Run.Player;
            if (dirT <= 0) { dirT = Random.Range(0.4f, 1.2f); moveX = Random.Range(-1f, 1f) * 0.6f; }
            float target = 0.5f * Arena.HalfH * Mathf.Sin(t * 0.7f);   // sweep the screen, avoid the floor
            if (p != null) { moveY = Mathf.Clamp((target - p.Pos.y) * 1.5f, -1f, 1f); flap = p.Pos.y < target - 1f && Random.value < 0.25f; }
            // chase a boss that is in reach (works for every fight style); otherwise sweep
            var boss = Run.Boss;
            if (p != null && boss != null && boss.Alive && boss.Get<Health>().Targetable && !Arena.Orbit)
            { moveY = Mathf.Clamp((boss.Pos.y - p.Pos.y) * 2f, -1f, 1f); flap = p.Pos.y < boss.Pos.y - 1f && Random.value < 0.25f; if (Arena.Forward) moveX = Mathf.Clamp((boss.Pos.x - p.Pos.x) * 2f, -1f, 1f); }
            dash = Random.value < 0.01f; bomb = Random.value < 0.004f; bank = Random.value < 0.2f;
        }
    }
}
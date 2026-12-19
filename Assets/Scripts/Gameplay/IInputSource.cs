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
        public void Update(float dt) { }
    }

    /// <summary>Plays the game by itself: used by the -smoke self-test to exercise every era without a human.</summary>
    public class BotInput : IInputSource
    {
        float t, dirT, moveX, moveY; bool flap, dash, bomb;
        public Vector2 Move { get { return new Vector2(moveX, moveY); } }
        public bool UpHeld { get { return moveY > 0.2f; } }
        public bool FlapPressed { get { return flap; } }
        public bool JumpHeld { get { return moveY > 0.2f; } }
        public bool FireHeld { get { return true; } }
        public bool DashPressed { get { return dash; } }
        public bool BombPressed { get { return bomb; } }
        public void Update(float dt)
        {
            t += dt; dirT -= dt; flap = dash = bomb = false;
            var p = Run.Player;
            if (dirT <= 0) { dirT = Random.Range(0.4f, 1.2f); moveX = Random.Range(-1f, 1f) * 0.6f; }
            float target = 0.5f * Arena.HalfH * Mathf.Sin(t * 0.7f);   // sweep the screen, avoid the floor
            if (p != null) { moveY = Mathf.Clamp((target - p.Pos.y) * 1.5f, -1f, 1f); flap = p.Pos.y < target - 1f && Random.value < 0.25f; }
            dash = Random.value < 0.01f; bomb = Random.value < 0.004f;
        }
    }
}
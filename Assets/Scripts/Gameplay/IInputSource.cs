using UnityEngine;
using UnityEngine.InputSystem;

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

    /// <summary>
    /// The real player: keyboard, mouse and gamepad, read through Unity's Input System. Same bindings the old Input Manager
    /// gave: WASD/arrows or stick/d-pad to move, Space or gamepad north to jump, J/Z/X/Left Ctrl, left mouse or gamepad
    /// south to fire, Shift/K dash, E/L or right mouse bomb, C/Left Ctrl bank.
    /// </summary>
    public class KeyboardInput : IInputSource
    {
        public Vector2 Move
        {
            get
            {
                var v = new Vector2(Controls.Axis(Key.A, Key.LeftArrow, Key.D, Key.RightArrow), Controls.Axis(Key.S, Key.DownArrow, Key.W, Key.UpArrow));
                var g = Gamepad.current;
                if (g != null)
                {
                    var stick = g.leftStick.ReadValue() + g.dpad.ReadValue();
                    if (Mathf.Abs(stick.x) > Mathf.Abs(v.x)) v.x = stick.x;
                    if (Mathf.Abs(stick.y) > Mathf.Abs(v.y)) v.y = stick.y;
                }
                return new Vector2(Mathf.Clamp(v.x, -1f, 1f), Mathf.Clamp(v.y, -1f, 1f));
            }
        }
        public bool UpHeld { get { return Controls.Held(Key.W) || Controls.Held(Key.UpArrow) || Move.y > 0.3f; } }
        public bool FlapPressed { get { return Controls.Pressed(Key.Space) || Controls.Pressed(Key.W) || Controls.Pressed(Key.UpArrow) || Controls.PadPressed(PadButton.North); } }
        public bool JumpHeld { get { return Controls.Held(Key.Space) || Controls.PadHeld(PadButton.North); } }
        public bool FireHeld
        {
            get
            {
                var m = Mouse.current;
                return Controls.Held(Key.J) || Controls.Held(Key.Z) || Controls.Held(Key.X) || Controls.Held(Key.LeftCtrl)
                    || (m != null && m.leftButton.isPressed) || Controls.PadHeld(PadButton.South);
            }
        }
        public bool DashPressed { get { return Controls.Pressed(Key.LeftShift) || Controls.Pressed(Key.K); } }
        public bool BombPressed { get { var m = Mouse.current; return Controls.Pressed(Key.E) || Controls.Pressed(Key.L) || (m != null && m.rightButton.wasPressedThisFrame); } }
        public bool BankPressed { get { return Controls.Pressed(Key.C) || Controls.Pressed(Key.LeftCtrl); } }
        public void Update(float dt) { }
    }

    public enum PadButton { South, North }

    /// <summary>Null-safe reads from the Input System (a device may be missing, e.g. no gamepad, or none at all in batch mode).</summary>
    public static class Controls
    {
        public static bool Pressed(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }
        public static bool Held(Key k) { var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
        /// <summary>-1, 0 or 1 from two pairs of keys (like the old raw axes).</summary>
        public static float Axis(Key neg, Key neg2, Key pos, Key pos2) { return ((Held(pos) || Held(pos2)) ? 1f : 0f) - ((Held(neg) || Held(neg2)) ? 1f : 0f); }
        public static bool PadPressed(PadButton b) { var g = Gamepad.current; return g != null && Button(g, b).wasPressedThisFrame; }
        public static bool PadHeld(PadButton b) { var g = Gamepad.current; return g != null && Button(g, b).isPressed; }
        static UnityEngine.InputSystem.Controls.ButtonControl Button(Gamepad g, PadButton b) { return b == PadButton.South ? g.buttonSouth : g.buttonNorth; }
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
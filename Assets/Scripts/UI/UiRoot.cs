using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.UI
{
    /// <summary>Draws every visible screen each OnGUI, scaled to a 720-high virtual canvas. Add a screen with Add().</summary>
    public class UiRoot : MonoBehaviour
    {
        readonly List<IScreen> screens = new List<IScreen>();

        void Awake()
        {
            Add(new MenuScreen()); Add(new HubScreen()); Add(new HudScreen()); Add(new PanelScreen());
        }

        public void Add(IScreen s) { screens.Add(s); }

        void OnGUI()
        {
            var flow = GameFlow.I; if (flow == null) return;
            UiKit.Init();
            float s = Screen.height / 720f, W = Screen.width / s, H = 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            foreach (var screen in screens) if (screen.Visible(flow)) screen.Draw(flow, W, H);
        }
    }
}
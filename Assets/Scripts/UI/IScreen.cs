using SkyAges.Gameplay;

namespace SkyAges.UI
{
    /// <summary>One drawable screen or overlay. W is the virtual canvas width (height is always 720).</summary>
    public interface IScreen
    {
        bool Visible(GameFlow flow);
        void Draw(GameFlow flow, float W, float H);
    }
}
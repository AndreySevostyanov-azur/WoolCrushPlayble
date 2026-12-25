using UnityEditor;
using UnityEditor.Overlays;

namespace KittyJam.LevelEditing
{
    [Overlay(typeof(SceneView), "kittyjam-level", "KittyJam Level", true, defaultDockZone = DockZone.TopToolbar, defaultDockPosition = DockPosition.Bottom)]
    public sealed class LevelToolbar : ToolbarOverlay, ITransientOverlay
    {
        private bool _isLevelOpen;

        public LevelToolbar() : base(LevelToggle.Id)
        {
        }

        public bool visible => _isLevelOpen && !EditorApplication.isPlayingOrWillChangePlaymode;

        public override void OnCreated()
        {
            EditorApplication.hierarchyChanged += FindLevel;
            FindLevel();
        }

        public override void OnWillBeDestroyed()
        {
            EditorApplication.hierarchyChanged -= FindLevel;
        }

        private void FindLevel()
        {
            _isLevelOpen = LevelBuilder.FindGame() != null;
        }
    }
}

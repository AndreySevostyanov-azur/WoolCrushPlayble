using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

namespace KittyJam.LevelEditing
{
    [EditorToolbarElement(Id, typeof(SceneView))]
    public sealed class LevelToggle : EditorToolbarToggle
    {
        public const string Id = "KittyJam/Level";

        private const string IconPath = "Assets/KittyJam/Editor/Palette/Level.png";
        private const long SyncInterval = 200;

        public LevelToggle()
        {
            text = "Уровень";
            tooltip = "Рисовать уровень KittyJam. Ещё один клик закончит рисование.";
            icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            this.RegisterValueChangedCallback(change => LevelWindow.SetPainting(change.newValue));
            schedule.Execute(() => SetValueWithoutNotify(LevelWindow.IsPainting)).Every(SyncInterval);
        }
    }
}

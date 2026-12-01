using UnityEngine;

namespace IconForge.Data
{
    [CreateAssetMenu(fileName = "IconForgePreset", menuName = "IconForge/Preset")]
    public class IconForgePreset : ScriptableObject
    {
        [SerializeField] private IconStyleSettings _style = new IconStyleSettings();

        public IconStyleSettings Style => _style;

        public void Store(IconStyleSettings style)
        {
            _style = style.Clone();
        }
    }
}

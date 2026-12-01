using System;
using UnityEditor;

namespace IconForge.Editor
{
    public static class SerializedPropertyExtensions
    {
        public static void ForEachChild(this SerializedProperty parent, Action<SerializedProperty> action, string skipName = null)
        {
            var iterator = parent.Copy();
            var end = parent.GetEndProperty();
            var enterChildren = true;

            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end))
            {
                enterChildren = false;

                if (iterator.name == skipName)
                {
                    continue;
                }

                action(iterator);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEditor;

namespace IconForge.Editor
{
    public static class SpriteImportConfigurator
    {
        public static void Configure(IEnumerable<string> assetPaths)
        {
            AssetDatabase.StartAssetEditing();

            try
            {
                foreach (var assetPath in assetPaths)
                {
                    var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;

                    if (importer == null)
                    {
                        continue;
                    }

                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }
    }
}

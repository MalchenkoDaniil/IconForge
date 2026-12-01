using System.Collections.Generic;
using System.IO;
using IconForge.Data;
using IconForge.Imaging;
using IconForge.Pipeline;
using IconForge.Sources;
using UnityEditor;
using UnityEngine;

namespace IconForge.Editor
{
    public class IconExporter : IIconExporter
    {
        private const string ProgressTitle = "IconForge";
        private const string AssetsPrefix = "Assets/";

        private readonly IIconPipeline _pipeline;
        private readonly OutputPathResolver _pathResolver;

        public IconExporter(IIconPipeline pipeline, OutputPathResolver pathResolver)
        {
            _pipeline = pipeline;
            _pathResolver = pathResolver;
        }

        public ExportResult Export(IIconSource source, IconStyleSettings style, ExportSettings settings, IconSourceType sourceType)
        {
            var directory = _pathResolver.ResolveDirectory(settings.GetFolder(sourceType));
            var template = settings.GetTemplate(sourceType);
            var savedPaths = new List<string>();
            var skipped = 0;
            var cancelled = false;

            Directory.CreateDirectory(directory);

            try
            {
                for (var i = 0; i < source.Count; i++)
                {
                    var name = source.GetDisplayName(i);

                    if (EditorUtility.DisplayCancelableProgressBar(ProgressTitle, name, (float)i / source.Count))
                    {
                        cancelled = true;
                        break;
                    }

                    var path = _pathResolver.BuildFilePath(directory, template, name, i, settings.CollisionPolicy);

                    if (path == null || !TrySave(source, style, i, path))
                    {
                        skipped++;
                        continue;
                    }

                    savedPaths.Add(path);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh();

            if (settings.ImportAsSprite)
            {
                ConfigureSprites(savedPaths);
            }

            return new ExportResult(savedPaths.Count, skipped, cancelled, directory);
        }

        private bool TrySave(IIconSource source, IconStyleSettings style, int index, string path)
        {
            var frame = source.Acquire(index, 0, style);
            var result = _pipeline.Process(frame, style);

            if (result == null)
            {
                return false;
            }

            var texture = result.ToTexture();

            try
            {
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                UnityObjectUtility.Destroy(texture);
            }

            return true;
        }

        private void ConfigureSprites(List<string> savedPaths)
        {
            var assetPaths = new List<string>();

            foreach (var path in savedPaths)
            {
                var assetPath = _pathResolver.ToProjectPath(path);

                if (assetPath.StartsWith(AssetsPrefix))
                {
                    assetPaths.Add(assetPath);
                }
            }

            SpriteImportConfigurator.Configure(assetPaths);
        }
    }
}

using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace IconForge.Editor
{
    public class OutputPathResolver
    {
        private const string AssetsRoot = "Assets";
        private const string PngExtension = ".png";
        private const string DefaultTemplate = "{name}";
        private const string NameToken = "{name}";
        private const string IndexToken = "{index}";

        public string ResolveDirectory(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath) || folderPath == AssetsRoot)
            {
                return Application.dataPath;
            }

            if (folderPath.StartsWith(AssetsRoot + "/") || folderPath.StartsWith(AssetsRoot + "\\"))
            {
                return Path.Combine(Application.dataPath, folderPath.Substring(AssetsRoot.Length + 1));
            }

            return folderPath;
        }

        public string ToProjectPath(string absolutePath)
        {
            var normalized = absolutePath.Replace('\\', '/');
            var dataPath = Application.dataPath;

            if (normalized == dataPath)
            {
                return AssetsRoot;
            }

            if (normalized.StartsWith(dataPath + "/"))
            {
                return AssetsRoot + normalized.Substring(dataPath.Length);
            }

            return absolutePath;
        }

        public string BuildFilePath(string directory, string template, string name, int index, NameCollisionPolicy policy)
        {
            var fileName = BuildFileName(template, name, index);
            var path = Path.Combine(directory, fileName + PngExtension);

            if (!File.Exists(path) || policy == NameCollisionPolicy.Overwrite)
            {
                return path;
            }

            if (policy == NameCollisionPolicy.Skip)
            {
                return null;
            }

            var counter = 1;

            do
            {
                path = Path.Combine(directory, $"{fileName}_{counter}{PngExtension}");
                counter++;
            }
            while (File.Exists(path));

            return path;
        }

        private static string BuildFileName(string template, string name, int index)
        {
            var pattern = string.IsNullOrWhiteSpace(template) ? DefaultTemplate : template;
            var fileName = pattern
                .Replace(NameToken, name)
                .Replace(IndexToken, (index + 1).ToString("00"));

            return Sanitize(fileName);
        }

        private static string Sanitize(string fileName)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var builder = new StringBuilder(fileName.Length);

            foreach (var symbol in fileName)
            {
                builder.Append(Array.IndexOf(invalid, symbol) >= 0 ? '_' : symbol);
            }

            return builder.Length > 0 ? builder.ToString() : "icon";
        }
    }
}

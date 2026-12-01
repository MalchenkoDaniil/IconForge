using System;
using IconForge.Data;
using UnityEngine;

namespace IconForge.Editor
{
    [Serializable]
    public class ExportSettings
    {
        [SerializeField] private string _sceneFolder = "Assets/Screenshots";
        [SerializeField] private string _imageFolder = "Assets/Screenshots/Enhanced";
        [SerializeField] private string _sceneTemplate = "{name}";
        [SerializeField] private string _imageTemplate = "{name}_enhanced";
        [SerializeField] private NameCollisionPolicy _collisionPolicy = NameCollisionPolicy.Overwrite;
        [SerializeField] private bool _importAsSprite;

        public NameCollisionPolicy CollisionPolicy => _collisionPolicy;
        public bool ImportAsSprite => _importAsSprite;

        public string GetFolder(IconSourceType sourceType)
        {
            return sourceType == IconSourceType.SceneObjects ? _sceneFolder : _imageFolder;
        }

        public string GetTemplate(IconSourceType sourceType)
        {
            return sourceType == IconSourceType.SceneObjects ? _sceneTemplate : _imageTemplate;
        }
    }
}

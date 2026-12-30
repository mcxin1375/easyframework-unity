/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace EasyFramework
{
    internal class SpriteLoader : Singleton<SpriteLoader>, ISpriteLoader
    {
        public IReadOnlyDictionary<string, SpriteAtlasInfo> AtlasDict => _atlasDict;
        
        private readonly Dictionary<string, SpriteAtlasInfo> _atlasDict = new();

        public SpriteLoader()
        {
            SpriteAtlasManager.atlasRequested += AtlasRequested;
        }

        private void AtlasRequested(string name, Action<SpriteAtlas> action)
        {
            action(LoadSpriteAtlas(name));
        }

        protected override void OnDestroy()
        {
            SpriteAtlasManager.atlasRequested -= AtlasRequested;
            UnloadAllSpriteAtlas();
        }

        public Sprite LoadSprite(string spriteName)
        {
            int separator = spriteName.IndexOf('_');
            return separator > 0 ? LoadSprite(spriteName.Substring(0, separator), spriteName) : null;
        }

        public Sprite LoadSprite(string atlasName, string spriteName)
        {
            if (!_atlasDict.TryGetValue(atlasName, out var info))
            {
                info = new SpriteAtlasInfo(atlasName);
                _atlasDict.Add(atlasName, info);
            }
            return info.LoadSprite(spriteName);
        }

        public SpriteAtlas LoadSpriteAtlas(string atlasName)
        {
            if (!_atlasDict.TryGetValue(atlasName, out var info))
            {
                info = new SpriteAtlasInfo(atlasName);
                _atlasDict.Add(atlasName, info);
            }
            return info.LoadAtlas();
        }

        public void UnloadSpriteAtlas(string atlasName)
        {
            if (_atlasDict.TryGetValue(atlasName, out var info)) info.Unload();
        }

        public void UnloadAllSpriteAtlas()
        {
            foreach (var info in _atlasDict.Values) info.Unload();
        }
    }
}

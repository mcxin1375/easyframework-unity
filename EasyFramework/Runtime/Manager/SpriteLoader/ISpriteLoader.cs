/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:
//----------------------------------------------------------------*/

using UnityEngine;
using UnityEngine.U2D;

namespace EasyFramework
{
    /// <summary>按图集持有资源。GetSprite 产生的副本由调用者在使用结束后销毁。</summary>
    public interface ISpriteLoader
    {
        /// <summary>使用第一个下划线之前的部分作为图集名。无前缀或未找到时返回 null。</summary>
        Sprite LoadSprite(string spriteName);
        /// <summary>从指定图集获取 Sprite 副本，未找到返回 null。</summary>
        Sprite LoadSprite(string atlasName, string spriteName);
        /// <summary>加载并缓存图集，未找到返回 null。</summary>
        SpriteAtlas LoadSpriteAtlas(string atlasName);
        /// <summary>结束对该图集的持有。卸载前先停止使用并销毁 Sprite 副本。</summary>
        void UnloadSpriteAtlas(string atlasName);
        /// <summary>结束对所有图集的持有。</summary>
        void UnloadAllSpriteAtlas();
    }
}

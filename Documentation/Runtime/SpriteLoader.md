# F.SpriteLoader

`F.SpriteLoader` 的类型是 `ISpriteLoader`，负责从 SpriteAtlas 获取 Sprite 或 Atlas，并提供卸载操作。

| API | 说明 |
| --- | --- |
| `LoadSprite(string spriteName)` | 按 Sprite 名加载 |
| `LoadSprite(string atlasName, string spriteName)` | 从指定 Atlas 加载 Sprite |
| `LoadSpriteAtlas(string atlasName)` | 加载 SpriteAtlas |
| `UnloadSpriteAtlas(string atlasName)` | 卸载指定 Atlas |
| `UnloadAllSpriteAtlas()` | 卸载全部 Atlas |

单参数 `LoadSprite("Items_Sword_01")` 使用第一个下划线前的 `Items` 作为图集名，缺少前缀时返回 null。图集名含下划线时请显式传入图集名与 Sprite 名。

加载器持有图集。每次 `LoadSprite` 返回的 Sprite 是 Unity 创建的副本，使用结束后由调用方先解除 UI 引用并调用 `Object.Destroy(sprite)`，随后按图集释放。不要直接销毁加载器缓存的 SpriteAtlas。

源码：[ISpriteLoader.cs](../../EasyFramework/Runtime/Manager/SpriteLoader/ISpriteLoader.cs)。

# RuntimeWindow

在 Unity 菜单 EasyFramework/Windows/RuntimeWindow 打开运行时诊断窗口。窗口用三个页签统一显示原 Project Settings 下的 Debug、AssetBundle 和 AssetBundleLoader 信息。

## Debug

显示 ETask 线程信息、对象池计数，以及已创建的 ControllerManager、SceneLoader 和 SpriteLoader 状态。绘制页面不会创建这些模块，也不会创建 FBehaviour 场景宿主。进入 Play Mode 并由业务初始化模块后，页面显示实时数据。

## AssetBundle

显示 AssetBundleLoader 当前登记的 Bundle。Loaded 开启时隐藏尚未加载的 Bundle；Deps 控制是否展开依赖项。只有 AssetBundleLoader 已创建后才有数据可显示。

## AssetBundleLoader

显示当前资源请求的 Bundle 名、剩余生命时间和持有引用。搜索框按 Bundle 名过滤。只有 AssetBundleLoader 已创建后才有数据可显示。

RuntimeWindow 只读取现有运行时状态；它不会初始化框架或改变资源加载状态。

源码：[RuntimeWindow.cs](../../EasyFramework/Editor/Window/RuntimeWindow/RuntimeWindow.cs)。

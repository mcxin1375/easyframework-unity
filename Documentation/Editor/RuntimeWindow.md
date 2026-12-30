# RuntimeWindow

在 Unity 菜单 EasyFramework/Windows/RuntimeWindow 打开运行时诊断窗口。窗口用三个页签统一显示原 Project Settings 下的 Debug、AssetBundle 和 AssetBundleLoader 信息。

## Debug

显示 ETask 线程信息、对象池计数，以及已创建的 SceneManager、SceneLoader 和 SpriteLoader 状态。绘制页面不会创建这些模块，也不会创建 FBehaviour 场景宿主。进入 Play Mode 并由业务初始化模块后，页面显示实时数据。

## AssetBundle

显示 AssetBundleLoader 当前登记的 Bundle。Loaded 开启时隐藏尚未加载的 Bundle；Deps 控制是否展开依赖项。只有 AssetBundleLoader 已创建后才有数据可显示。

## AssetBundleLoader

列出资源请求总数、是否允许切换版本、每个 Bundle 的引用数、空闲缓存剩余秒数，以及持有者的类型和存活状态。资源池还显示资源名。引用数包含依赖引用，与持有者数量含义不同。倒计时归零后，仍有存活持有者或正在加载的请求会继续保留。搜索框按 Bundle 名过滤。只有 AssetBundleLoader 已创建后才有数据可显示。

RuntimeWindow 只读取现有运行时状态；它不会初始化框架或改变资源加载状态。

源码：[RuntimeWindow.cs](../../EasyFramework/Editor/Window/RuntimeWindow/RuntimeWindow.cs)。

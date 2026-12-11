using System;
using System.Linq;
using UnityEngine;

namespace EasyFramework.Samples.Modules
{
    // 基础生命周期：首次创建、每次进入/刷新、激活、帧更新和退出。
    public sealed class TemplateScene : Scene<TemplateScene>
    {
        public int Updates { get; private set; }
        public int LateUpdates { get; private set; }
        protected override void OnCreate() => Debug.Log("创建 Scene 实例");
        protected override ETask OnEnterAsync() { Debug.Log("进入业务流程"); return ETask.CompletedTask; }
        protected override ETask OnAfterEnterAsync() { Debug.Log("进入完成阶段"); return ETask.CompletedTask; }
        protected override void OnSetActive(bool active) => Debug.Log($"Scene 激活：{active}");
        protected override void OnUpdate() => Updates++;
        protected override void OnLateUpdate() => LateUpdates++;
        protected override ETask OnExitAsync() { Debug.Log("退出业务流程"); return ETask.CompletedTask; }
    }

    public static class BusinessSceneExample
    {
        // Unity 主线程顺序 await EnterAsync()/ExitAsync()；退出结束本轮业务，管理器仍缓存实例供复用。
        public static async ETask<TemplateScene> EnterAsync()
        {
            await F.InitializeAsync();
            return await F.SceneManager.EnterAsync<TemplateScene>();
        }

        public static ETask ExitAsync() => F.SceneManager.ExitAsync<TemplateScene>();

        // Scene 的进入、退出流程分别发送 OnEnterEvent 和 OnExitEvent。
        public static async ETask RefreshWithCompletionEventsAsync()
        {
            await F.InitializeAsync();
            var scene = TemplateScene.Instance;
            Action entered = () => FDebug.Log("Scene OnEnterEvent");
            Action exited = () => FDebug.Log("Scene OnExitEvent");
            scene.OnEnterEvent += entered;
            scene.OnExitEvent += exited;
            try
            {
                await F.SceneManager.EnterAsync<TemplateScene>();
                await F.SceneManager.EnterAsync<TemplateScene>();
                await F.SceneManager.ExitAsync<TemplateScene>();
            }
            finally
            {
                scene.OnEnterEvent -= entered;
                scene.OnExitEvent -= exited;
                if (scene.IsEnter) await F.SceneManager.ExitAsync<TemplateScene>();
            }
        }
    }

    public readonly struct SceneArgs
    {
        public readonly int Id;
        public SceneArgs(int id) => Id = id;
    }

    // ITParams 的 T1 / SetParams 成员由包内 Roslyn 生成器补齐。
    public partial class OneParamScene : Scene<OneParamScene>, ITParams<SceneArgs>
    {
        public void SetParamsDefault() => T1RW = new SceneArgs(0);
        protected override ETask OnEnterAsync() { FDebug.Log($"Enter id={T1.Id}"); return ETask.CompletedTask; }
    }

    public partial class TwoParamScene : Scene<TwoParamScene>, ITParams<SceneArgs, string>
    {
        protected override ETask OnEnterAsync() { FDebug.Log($"Enter id={T1.Id}, mode={T2}"); return ETask.CompletedTask; }
    }

    public partial class ThreeParamScene : Scene<ThreeParamScene>, ITParams<SceneArgs, string, bool>
    {
        protected override ETask OnEnterAsync() { FDebug.Log($"Enter id={T1.Id}, mode={T2}, enabled={T3}"); return ETask.CompletedTask; }
    }

    public static class SceneParamsExample
    {
        public static async ETask EnterOneAsync(int id)
        {
            await F.InitializeAsync();
            await F.SceneManager.EnterAsync<OneParamScene, SceneArgs>(new SceneArgs(id));
            await F.SceneManager.ExitAsync<OneParamScene>();
        }

        public static async ETask EnterTwoAsync(int id, string mode)
        {
            await F.InitializeAsync();
            await F.SceneManager.EnterAsync<TwoParamScene, SceneArgs, string>(new SceneArgs(id), mode);
            await F.SceneManager.ExitAsync<TwoParamScene>();
        }

        public static async ETask EnterThreeAsync(int id, string mode, bool enabled)
        {
            await F.InitializeAsync();
            await F.SceneManager.EnterAsync<ThreeParamScene, SceneArgs, string, bool>(new SceneArgs(id), mode, enabled);
            await F.SceneManager.ExitAsync<ThreeParamScene>();
        }
    }

    public readonly struct SceneSignal { }

    // Scene<T> 会发现并管理实现 ISceneComponent 的字段。
    public sealed class ComponentSceneExample : Scene<ComponentSceneExample>
    {
        private readonly TraceSceneComponent _trace = new();

        protected override void OnAddListeners() => F.Event.Add<SceneSignal>(OnSignal);
        protected override void OnRemoveListeners() => F.Event.Remove<SceneSignal>(OnSignal);
        protected override ETask OnEnterAsync() { F.Event.Invoke(new SceneSignal()); return ETask.CompletedTask; }
        protected override ETask OnExitAsync() { FDebug.Log("Scene exit"); return ETask.CompletedTask; }

        private void OnSignal(SceneSignal signal) => FDebug.Log("Scene listener received signal");
    }

    public sealed class TraceSceneComponent : SceneComponent
    {
        public int Updates { get; private set; }
        public int LateUpdates { get; private set; }
        protected override void OnCreate() => FDebug.Log("Component created");
        protected override ETask OnEnterAsync() { FDebug.Log("Component entered"); return ETask.CompletedTask; }
        protected override ETask OnAfterEnterAsync() { FDebug.Log("Component after-enter"); return ETask.CompletedTask; }
        protected override void OnSetActive(bool active) => FDebug.Log($"Component active={active}");
        protected override void OnUpdate() => Updates++;
        protected override void OnLateUpdate() => LateUpdates++;
        protected override ETask OnExitAsync() { FDebug.Log("Component exited"); return ETask.CompletedTask; }
        protected override void OnDestroy() => FDebug.Log("Component destroyed");
    }

    public static class SceneComponentExample
    {
        public static async ETask RunAsync()
        {
            await F.InitializeAsync();
            await F.SceneManager.EnterAsync<ComponentSceneExample>();
            await F.SceneManager.ExitAsync<ComponentSceneExample>();
        }
    }

    public static class SceneManagerExample
    {
        // 管理器进入和退出同样执行 Scene<T> 自身的生命周期事件。
        public static async ETask InspectAndExitAsync()
        {
            await F.InitializeAsync();
            await F.SceneManager.EnterAsync<TemplateScene>();
            IScene found = F.SceneManager.GetScene<TemplateScene>();
            IScene top = F.SceneManager.ActiveScene;
            bool entered = F.SceneManager.HasEnter<TemplateScene>();
            bool active = F.SceneManager.HasActive<TemplateScene>();
            int stackCount = F.SceneManager.EnterList.Count;
            FDebug.Log($"Found={found}, Top={top}, Entered={entered}, Active={active}, Count={stackCount}");
            await F.SceneManager.ExitAsync<TemplateScene>();
        }

        // 全局操作：只在业务明确要退出整个进入批次时调用，不能用来清理单个消费者。
        public static async ETask ExitAllAsync()
        {
            await F.InitializeAsync();
            await F.SceneManager.ExitAllAsync();
        }
    }

    // 自定义 IScene 直接查询管理器状态，自行处理组件、监听和业务清理。
    public sealed class CustomSceneExample : IScene
    {
        public bool IsEnter => F.SceneManager.EnterList.Contains(this);
        public bool IsActive => ReferenceEquals(F.SceneManager.ActiveScene, this);
        public void OnCreate() => FDebug.Log("Custom scene created");
        public ETask OnEnterAsync()
        {
            FDebug.Log("Custom scene entered");
            return ETask.CompletedTask;
        }
        public ETask OnExitAsync()
        {
            FDebug.Log("Custom scene exited");
            return ETask.CompletedTask;
        }
        public void OnSetActive(bool active) => FDebug.Log($"Custom active={active}");
        public void OnUpdate() { }
        public void OnLateUpdate() { }
        public void OnDestroy() => FDebug.Log("Custom scene destroyed");
    }

    public static class CustomSceneUseExample
    {
        public static async ETask RunAsync()
        {
            await F.InitializeAsync();
            await F.SceneManager.EnterAsync<CustomSceneExample>();
            await F.SceneManager.ExitAsync<CustomSceneExample>();
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace EasyFramework
{
    internal class AssetBundleRequest : IObjectPoolEvent
    {
        
        public bool Alive
        {
            get
            {
                if (Time.time < AliveTime || MainInfo.IsLoading) return true;
                foreach (var handler in ReferList) if (handler.Alive) return true;
                if (MainInfo.Dependencies != null)
                    foreach (var dependency in MainInfo.Dependencies) if (dependency.IsLoading) return true;
                return false;
            }
        }
        public float AliveTime { get; private set; }
        public float AliveCountDownTime => Time.time > AliveTime ? 0 : AliveTime - Time.time;

        public string AbName;
        public AssetBundleInfo MainInfo;
        internal readonly HashSet<IResRequest> ReferList = new();

        public void OnRent()
        {
            AliveTime = Time.time + EasyFrameworkSettings.Instance.resRequestAliveTime;
        }
        public void OnReturn()
        {
            ReferList.Clear();
            MainInfo = null;
            AliveTime = 0;
            AbName = string.Empty;
        }

        public void InitInfo(string abName, AssetBundleInfo mainInfo)
        {
            AbName = abName;
            MainInfo = mainInfo;
            MainInfo.RefCount++;
            if (MainInfo.Dependencies?.Length > 0)
            {
                foreach (var depInfo in MainInfo.Dependencies) depInfo.RefCount++;
            }
        }

        private void AddRefer(IResRequest handler)
        {
            if (handler == null) return;
            ReferList.Add(handler);
        }

        private void RemoveRefer(IResRequest handler)
        {
            if (handler == null) return;
            ReferList?.Remove(handler);
        }

        public AssetBundle Load(IResRequest handler = null)
        {
            AliveTime = Time.time + EasyFrameworkSettings.Instance.resRequestAliveTime;
            AddRefer(handler);

            if (MainInfo.Dependencies?.Length > 0)
            {
                foreach (var depInfo in MainInfo.Dependencies) depInfo.Load();
            }

            var ab = MainInfo.Load();
            return ab;
        }

        public ETask<AssetBundle> LoadAsync(IResRequest handler = null)
        {
            AliveTime = Time.time + EasyFrameworkSettings.Instance.resRequestAliveTime;
            AddRefer(handler);
            foreach (var dep in MainInfo.Dependencies) dep.LoadAsync();
            MainInfo.LoadAsync();
            return new ETask<AssetBundle>(Task.Create(MainInfo, out var token), token);
        }

        public bool Unload(IResRequest handler, bool unloadAllLoadedObjects)
        {
            RemoveRefer(handler);
            if (ReferList != null)
            {
                foreach (var request in ReferList)
                    if (request.Alive) return false;
            }

            UnloadForce(unloadAllLoadedObjects);
            return true;
        }

        public void UnloadForce(bool unloadAllLoadedObjects)
        {
            if (MainInfo == null) return;

            MainInfo.RefCount--;
            if (MainInfo.RefCount <= 0) MainInfo.Unload(unloadAllLoadedObjects);

            if (MainInfo.Dependencies?.Length > 0)
            {
                foreach (var depInfo in MainInfo.Dependencies)
                {
                    depInfo.RefCount--;
                    if (depInfo.RefCount <= 0) depInfo.Unload(unloadAllLoadedObjects);
                }
            }

            MainInfo = null;
            ReferList?.Clear();
        }

        sealed class Task : ETask.TaskAwaiter<AssetBundle>
        {
            private AssetBundleInfo _mainInfo;

            protected override bool OnTaskTick()
            {
                if (!IsPending) return base.OnTaskTick();
                if (_mainInfo.IsLoading) return true;
                foreach (var dep in _mainInfo.Dependencies) if (dep.IsLoading) return true;
                TrySetResult(_mainInfo.Bundle);
                return false;
            }

            protected override void OnTaskResult(ETaskStatus status)
            {
                _mainInfo = null;
                ObjectPool<Task>.Shared.Return(this);
            }

            public static Task Create(AssetBundleInfo mainInfo, out Guid token)
            {
                var task = ObjectPool<Task>.Shared.Rent();
                task._mainInfo = mainInfo;
                task.Start(out token);
                return task;
            }
        }
    }
}

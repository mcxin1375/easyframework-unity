/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using UnityEngine;

namespace EasyFramework
{
    public interface IFrameworkTick
    {
        void OnUpdate();
        void OnLateUpdate();
        void OnDestroy();
    }
    /// <summary>按需创建的跨场景帧宿主，按注册顺序通知。各订阅者自行处理回调异常。</summary>
    public class FBehaviour : SingletonBehaviour<FBehaviour>
    {
        public const string NAME_ID = "[EasyFramework]";
        private readonly Ticker _ticker = new();
        
        void Awake()
        {
            transform.name = NAME_ID;
            FDebug.Log($"{transform.name} OnAwake");
            Object.DontDestroyOnLoad(gameObject);
        }
        void Update()
        {
            _ticker.Update();
        }
        void LateUpdate()
        {
            _ticker.LateUpdate();
        }
        protected override void OnDestroy()
        {
            FDebug.Log($"{transform.name} OnDestroy");
            _ticker.Destroy();
        }
        
        /// <summary>重复注册同一实例无效，下一次 Update 开始派发。</summary>
        public void Add(IFrameworkTick v) => _ticker.Add(v);
        /// <summary>下一次 Update 生效，移除时不触发 OnDestroy。</summary>
        public void Remove(IFrameworkTick v) => _ticker.Remove(v);

        class Ticker
        {
            private readonly List<IFrameworkTick> _updateList = new();
            private readonly List<IFrameworkTick> _addList = new();
            private bool _needRefresh;

            public void Update()
            {
                if (_needRefresh)
                {
                    _needRefresh = false;
                    _updateList.Clear();
                    foreach (var controller in _addList) _updateList.Add(controller);
                }
                foreach (var v in _updateList) v.OnUpdate();
            }
            public void LateUpdate()
            {
                foreach (var v in _updateList) v.OnLateUpdate();
            }
            public void Destroy()
            {
                foreach (var v in _updateList) v.OnDestroy();
            }
            
            public void Add(IFrameworkTick v)
            {
                if (_addList.Contains(v)) return;
                _addList.Add(v);
                _needRefresh = true;
            }

            public void Remove(IFrameworkTick v)
            {
                if (_addList.Remove(v)) _needRefresh = true;
            }
        }
    }
}
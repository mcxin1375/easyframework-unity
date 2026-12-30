/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/2/23
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using System;

namespace EasyFramework
{
    public class FSM
    {
        public interface IState
        {
            string Name { get; }
            void Create(object[] parameters);
            void Destroy();
            void Enter();
            void Exit();
        }
        
        public IState CurrentState { get; protected set; }

        private readonly Dictionary<string, IState> _stateDict = new ();

        public FSM(Type[] types, params object[] args)
        {
            var arr = ReflectionUtility.CreateInstancesByTypes<IState>(types);
            foreach (var fsmState in arr)
            {
                fsmState.Create(args);
                _stateDict.Add(fsmState.Name, fsmState);
            }
        }

        /// <summary>仅创建标记了指定特性的同步状态。每台状态机独立持有实例。</summary>
        public static FSM CreateByAttribute<T>(params object[] args) where T : Attribute
        {
            var types = ReflectionUtility.FindTypesByBaseTypeAndAttribute(typeof(IState), typeof(T), true);
            return new FSM(types, args);
        }

        public void Enter<T, TK1>(TK1 t1) where T : class, IState, ITParams<TK1>, new()
        {
            var t = GetState<T>();
            if (t == null) 
            {
                FDebug.LogError($"FSM.Enter({typeof(T).Name}) state is empty!");
                return;
            }
            t.SetParams(t1);
            Enter(t);
        }
        public void Enter<T, TK1, TK2>(TK1 t1, TK2 t2) where T : class, IState, ITParams<TK1, TK2>, new()
        {
            var t = GetState<T>();
            if (t == null) 
            {
                FDebug.LogError($"FSM.Enter({typeof(T).Name}) state is empty!");
                return;
            }
            t.SetParams(t1, t2);
            Enter(t);
        }
        public void Enter<T, TK1, TK2, TK3>(TK1 t1, TK2 t2, TK3 t3) where T : class, IState, ITParams<TK1, TK2, TK3>, new()
        {
            var t = GetState<T>();
            if (t == null) 
            {
                FDebug.LogError($"FSM.Enter({typeof(T).Name}) state is empty!");
                return;
            }
            t.SetParams(t1, t2, t3);
            Enter(t);
        }
        public void Enter<T>() where T : class, IState, new() => Enter(typeof(T).Name);
        public void Enter(string name)
        {
            var t = GetState(name);
            if (t == null)
            {
                FDebug.LogError($"FSM.Enter({name}) state is empty!");
                return;
            }
            if (t is ITParams tParams) tParams.SetParamsDefault();
            Enter(t);
        }
        
        public IState GetState(string name) => _stateDict.ContainsKey(name) ? _stateDict[name] : null;
        public T GetState<T>() where T : class, IState
        {
            var name = typeof(T).Name;
            return _stateDict.TryGetValue(name, out var value) ? value as T : null;
        }
        
        public bool IsEnter(string name) => CurrentState?.Name == name;
        public bool IsEnter<T>() => CurrentState?.Name == typeof(T).Name;
        
        /// <summary>先退出当前状态以解除监听，再依次销毁所有状态。</summary>
        public void Destroy()
        {
            var current = CurrentState;
            CurrentState = null;
            try { current?.Exit(); }
            catch (Exception error) { FDebug.LogException(error); }
            foreach (var state in _stateDict.Values)
            {
                try { state.Destroy(); }
                catch (Exception error) { FDebug.LogException(error); }
            }
            _stateDict.Clear();
        }

        protected virtual void Enter(IState enterState)
        {
            if (CurrentState == enterState)
            {
                enterState.Enter();
                return;
            }
            CurrentState?.Exit();
            CurrentState = enterState;
            CurrentState.Enter();
        }
    }
}

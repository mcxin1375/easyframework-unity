using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace EasyFramework
{
    /// <summary>每个直接子元素绑定一个标签。数据为空时 SelectIndex 为 -1，且不派发选中事件。</summary>
    public class UIToolkitTabEx<T, K> where T : class, IUIToolkitTabItem<K>, new()
    {
        public int SelectIndex { get; private set; } = -1;
        public K[] Datas { get; private set; }
        public VisualElement VisualElement { get; }

        private readonly List<T> _items = new();
        private readonly Action<T> _itemAction;

        public UIToolkitTabEx(VisualElement visualElement, Action<T> itemAction = null)
        {
            VisualElement = visualElement;
            _itemAction = itemAction;
            for (int i = 0; i < visualElement.childCount; i++)
            {
                var item = new T();
                item.BindObject(visualElement[i], selected => SelectAt(selected.TabIndex));
                item.SetActive(false);
                _items.Add(item);
            }
        }

        /// <summary>数据数不能超过控件数量。保留有效选择，原下标失效时改选首项。</summary>
        public void RefreshData(K[] datas)
        {
            int count = datas?.Length ?? 0;
            if (count > _items.Count)
                throw new ArgumentException($"标签数据数 {count} 超过已有控件数 {_items.Count}。", nameof(datas));

            int next = SelectIndex >= 0 && SelectIndex < count ? SelectIndex : 0;
            if (SelectIndex >= 0) _items[SelectIndex].SetSelect(false);
            SelectIndex = -1;
            Datas = datas;
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].SetActive(i < count);
                if (i < count) _items[i].RefreshData(datas[i], i);
            }
            if (count > 0) SelectAt(next);
        }

        /// <summary>忽略没有对应数据的标签。传入 -1 可清除选中且不派发回调。</summary>
        public void SelectAt(int index)
        {
            if (index < -1 || index >= (Datas?.Length ?? 0)) return;
            if (SelectIndex >= 0) _items[SelectIndex].SetSelect(false);
            SelectIndex = index;
            if (index < 0) return;
            var item = _items[index];
            item.SetSelect(true);
            _itemAction?.Invoke(item);
        }

        public IUIToolkitTabItem<K> GetItem(int index) =>
            index >= 0 && index < _items.Count ? _items[index] : null;
    }
}

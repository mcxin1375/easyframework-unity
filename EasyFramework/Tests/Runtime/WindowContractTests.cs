using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace EasyFramework.Tests
{
    public partial class AwaitedTestWindow : Window, IWindowAwaiter<bool>, ITParams<int>
    {
        public int ValueAtOpen { get; private set; }

        protected override GameObject CreateWindowObject(Transform parent) =>
            new GameObject(nameof(AwaitedTestWindow), typeof(RectTransform));

        protected override void OnOpen() => ValueAtOpen = T1;
    }

    public class WindowContractTests
    {
        [Test]
        public void GeneratedWindow_ReopenResetsParametersAndEndsOldWait()
        {
            var manager = F.WindowManager;
            try
            {
                var window = manager.Open<AwaitedTestWindow, int>(99);
                Assert.That(window.ValueAtOpen, Is.EqualTo(99));
                var wait = window.WaitResultAsync();
                manager.Close(window);
                Assert.Catch<OperationCanceledException>(() => wait.GetAwaiter().GetResult());
                Assert.That(manager.Open<AwaitedTestWindow>(), Is.SameAs(window));
                Assert.That(window.ValueAtOpen, Is.Zero);
                var result = window.WaitResultAsync();
                Assert.That(window.TrySetResult(true), Is.True);
                Assert.That(result.GetAwaiter().GetResult(), Is.True);
                var last = window.WaitResultAsync();
                manager.Destroy(window);
                Assert.Catch<OperationCanceledException>(() => last.GetAwaiter().GetResult());
            }
            finally { manager.Destroy<AwaitedTestWindow>(); }
        }

        public sealed class Tab : UIToolkitTabItem<int>
        {
            protected override void OnRefresh() { }
        }

        [Test]
        public void ShrinkingTabs_OnlySelectVisibleData()
        {
            var host = new VisualElement();
            host.Add(new VisualElement());
            host.Add(new VisualElement());
            int calls = 0;
            var tabs = new UIToolkitTabEx<Tab, int>(host, item =>
            {
                Assert.That(item.IsActive, Is.True);
                calls++;
            });
            tabs.RefreshData(new[] { 1, 2 });
            tabs.SelectAt(1);
            tabs.RefreshData(new[] { 3 });
            Assert.That(tabs.SelectIndex, Is.Zero);
            Assert.That(calls, Is.EqualTo(3));
            Assert.Throws<ArgumentException>(() => tabs.RefreshData(new[] { 4, 5, 6 }));
            Assert.That(tabs.Datas, Is.EqualTo(new[] { 3 }));
            tabs.RefreshData(Array.Empty<int>());
            tabs.SelectAt(1);
            Assert.That(tabs.SelectIndex, Is.EqualTo(-1));
            Assert.That(calls, Is.EqualTo(3));
        }

        public class GridItem : UIGridItemBehaviour<int> { }

        [Test]
        public void ScrollingLongList_DoesNotRecalculateEveryItemSize()
        {
            var viewport = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                viewport.SetActive(false);
                var scroll = viewport.AddComponent<UIScrollRectBehaviour>();
                var content = new GameObject("Content", typeof(RectTransform));
                content.transform.SetParent(viewport.transform, false);
                var grid = content.AddComponent<UIGridBehaviour>();
                grid.baseItem = new GameObject("Item", typeof(RectTransform)).GetComponent<RectTransform>();
                grid.baseItem.SetParent(content.transform, false);
                grid.dynamicMode = true;
                int sizeCalls = 0;
                scroll.GetItemSizeDelegate = index => { sizeCalls++; return new Vector2(100, 100); };
                viewport.SetActive(true);
                var list = new UIScrollRectList<GridItem, int>();
                list.Initialize(scroll);
                list.Refresh(new int[1000]);
                Assert.That(sizeCalls, Is.EqualTo(1000));
                grid.rectTransform.anchoredPosition = new Vector2(-1000, 0);
                Assert.That(grid.TryUpdateItemIndex(list.ItemNumber), Is.True);
                list.Refresh(false);
                Assert.That(sizeCalls, Is.EqualTo(1000));
                Assert.That(grid.startIndex, Is.GreaterThan(0));
                list.Clear();
            }
            finally { Object.Destroy(viewport); }
        }
    }
}

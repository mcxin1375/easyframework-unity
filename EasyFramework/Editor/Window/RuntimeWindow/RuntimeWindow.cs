/*----------------------------------------------------------------
// author:Codex
// date:2026/12/5
// describe: Runtime diagnostics window.
//----------------------------------------------------------------*/

using System;
using UnityEditor;
using UnityEngine;

namespace EasyFramework.Editor
{
    public class RuntimeWindow : EditorWindow
    {
        private static readonly string[] Tabs = { "Debug", "AssetBundle", "AssetBundleLoader" };

        [SerializeField] private int _selectedTab;
        [SerializeField] private bool _loaded = true;
        [SerializeField] private bool _deps = true;
        [SerializeField] private string _searchText = string.Empty;
        [SerializeField] private Vector2 _scrollPosition;

        public static void Open() => GetWindow<RuntimeWindow>("Runtime Window");

        private void OnEnable() => minSize = new Vector2(480f, 320f);

        private void OnInspectorUpdate()
        {
            if (Application.isPlaying) Repaint();
        }

        private void OnGUI()
        {
            var selectedTab = GUILayout.Toolbar(_selectedTab, Tabs, EditorStyles.toolbarButton);
            if (selectedTab != _selectedTab)
            {
                _selectedTab = selectedTab;
                _scrollPosition = Vector2.zero;
            }

            if (_selectedTab == 1) DrawAssetBundleOptions();
            else if (_selectedTab == 2) DrawAssetBundleLoaderSearch();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
            switch (_selectedTab)
            {
                case 0:
                    DrawDebug();
                    break;
                case 1:
                    DrawAssetBundles();
                    break;
                case 2:
                    DrawAssetBundleLoader();
                    break;
            }
            EditorGUILayout.EndScrollView();
        }

        private static void DrawDebug()
        {
            EditorGUILayout.LabelField("ThreadId", $"{ETask.ThreadId}");
            EditorGUILayout.LabelField("ThreadType", $"{ETask.ThreadType.Name}");

            EditorGUILayout.HelpBox("ObjectPool", MessageType.Info);
            foreach (var objectPool in FDebug.PoolDebugListRO)
            {
                EditorGUILayout.LabelField(
                    $"{objectPool.ObjectType.FullName} - ({objectPool.PooledCount} / {objectPool.CreatedCount})");
            }

            FBehaviourInspector.DrawInfo();
        }

        private void DrawAssetBundleOptions()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                _loaded = EditorGUILayout.Toggle("Loaded", _loaded);
                _deps = EditorGUILayout.Toggle("Deps", _deps);
            }
        }

        private void DrawAssetBundles()
        {
            if (!AssetBundleLoader.HasInstance()) return;

            foreach (var bundle in AssetBundleLoader.Instance.AbDict.Values)
            {
                if (_loaded && bundle.Bundle == null) continue;

                EditorGUILayout.LabelField($"{GUIStyles.MainPrefix}{bundle.FileName}", GUIStyles.MainStyle);
                if (_deps)
                {
                    var dependencies = bundle.DepNames;
                    if (dependencies?.Length > 0)
                    {
                        foreach (var dependency in dependencies)
                        {
                            EditorGUILayout.LabelField(
                                $"{GUIStyles.DependencyPrefix}{dependency}", GUIStyles.DependencyStyle);
                        }
                    }
                }

                EditorGUILayout.Space(5f);
            }
        }

        private void DrawAssetBundleLoaderSearch()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("搜索", EditorStyles.miniLabel, GUILayout.Width(32f));
                var searchFieldStyle = GUI.skin.FindStyle("ToolbarSearchTextField") ?? EditorStyles.toolbarTextField;
                _searchText = EditorGUILayout.TextField(_searchText, searchFieldStyle);
                if (!string.IsNullOrEmpty(_searchText) &&
                    GUILayout.Button(GUIContent.none,
                        GUI.skin.FindStyle("ToolbarSearchCancelButton") ?? EditorStyles.toolbarButton,
                        GUILayout.Width(18f)))
                {
                    _searchText = string.Empty;
                    GUI.FocusControl(null);
                }
            }
        }

        private void DrawAssetBundleLoader()
        {
            if (!AssetBundleLoader.HasInstance()) return;

            foreach (var info in AssetBundleLoader.Instance.RequestDict.Values)
            {
                if (!string.IsNullOrWhiteSpace(_searchText) &&
                    info.AbName.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) < 0) continue;

                EditorGUILayout.LabelField(
                    $"{GUIStyles.MainPrefix}{info.AbName}, LifeTime: {info.AliveCountDownTime}", GUIStyles.MainStyle);
                if (info.ReferList != null)
                {
                    foreach (var handler in info.ReferList)
                    {
                        EditorGUILayout.LabelField(
                            $"{GUIStyles.DependencyPrefix}Refer: {handler.GetType().Name} - {handler.Alive}",
                            GUIStyles.DependencyStyle);
                    }
                }

                EditorGUILayout.Space(5f);
            }
        }
    }
}

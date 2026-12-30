/*----------------------------------------------------------------
// author:Codex
// date:2026/12/5
// describe: Runtime diagnostics window.
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EasyFramework.Editor
{
    public class RuntimeWindow : EditorWindow
    {
        private static readonly string[] Tabs = { "Debug", "AssetBundle", "AssetBundleLoader", "ETask Tracker", "DLC 更新" };

        [SerializeField] private int _selectedTab;
        [SerializeField] private bool _loaded = true;
        [SerializeField] private bool _deps = true;
        [SerializeField] private string _searchText = string.Empty;
        [SerializeField] private Vector2 _scrollPosition;

        public static void Open() => GetWindow<RuntimeWindow>("Runtime Window");

        private const string TrackingKey = "EasyFramework.RuntimeWindow.TrackTasks";
        private const string StackKey = "EasyFramework.RuntimeWindow.TrackStacks";

        private void OnEnable()
        {
            minSize = new Vector2(580f, 320f);
            // 在进入 Play 的域重载后恢复本次编辑器会话的选择。
            if (!SessionState.GetBool(TrackingKey, false)) return;
            ETaskTracker.CaptureStackTrace = SessionState.GetBool(StackKey, false);
            ETaskTracker.Enabled = true;
        }

        private void OnDestroy()
        {
            SessionState.EraseBool(TrackingKey);
            SessionState.EraseBool(StackKey);
            ETaskTracker.Enabled = false;
            ETaskTracker.CaptureStackTrace = false;
        }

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
            else if (_selectedTab == 2) _searchText = DrawSearch(_searchText);
            else if (_selectedTab == 3) DrawTaskOptions();
            else if (_selectedTab == 4 && UnityEngine.Event.current.type == EventType.Layout)
                _dlcProgress = DLCManager.HasInstance() ? DLCManager.Instance.CurrentProgress : default;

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
                case 3:
                    DrawTasks();
                    break;
                case 4:
                    DrawDlcProgress();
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

                EditorGUILayout.LabelField($"{GUIStyles.MainPrefix}{bundle.FileName}  |  引用 {bundle.RefCount}", GUIStyles.MainStyle);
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

        private static string DrawSearch(string text)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("搜索", EditorStyles.miniLabel, GUILayout.Width(32f));
                var searchFieldStyle = GUI.skin.FindStyle("ToolbarSearchTextField") ?? EditorStyles.toolbarTextField;
                text = EditorGUILayout.TextField(text, searchFieldStyle);
                if (!string.IsNullOrEmpty(text) &&
                    GUILayout.Button(GUIContent.none,
                        GUI.skin.FindStyle("ToolbarSearchCancelButton") ?? EditorStyles.toolbarButton,
                        GUILayout.Width(18f)))
                {
                    text = string.Empty;
                    GUI.FocusControl(null);
                }
                return text;
            }
        }

        private readonly List<ETaskTracker.Entry> _tasks = new();
        private string _taskSearch = string.Empty;
        private bool _onlyUnconsumed;
        private long _expandedTask;
        private int _taskPage;
        private const int TasksPerPage = 50;

        private void DrawTaskOptions()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                bool enabled = GUILayout.Toggle(ETaskTracker.Enabled, "跟踪任务", EditorStyles.toolbarButton);
                if (enabled != ETaskTracker.Enabled)
                {
                    ETaskTracker.Enabled = enabled;
                    SessionState.SetBool(TrackingKey, enabled);
                }
                using (new EditorGUI.DisabledScope(!ETaskTracker.Enabled))
                {
                    bool capture = GUILayout.Toggle(ETaskTracker.CaptureStackTrace,
                        new GUIContent("采集堆栈", "仅记录新任务的创建堆栈，会增加开销"), EditorStyles.toolbarButton);
                    if (capture != ETaskTracker.CaptureStackTrace)
                    {
                        ETaskTracker.CaptureStackTrace = capture;
                        SessionState.SetBool(StackKey, capture);
                    }
                    _onlyUnconsumed = GUILayout.Toggle(_onlyUnconsumed, "仅完成未消费", EditorStyles.toolbarButton);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("清空记录", EditorStyles.toolbarButton))
                    {
                        ETaskTracker.Clear();
                        _tasks.Clear();
                        _expandedTask = 0;
                        _taskPage = 0;
                    }
                }
            }

            if (!ETaskTracker.Enabled)
            {
                _tasks.Clear();
                return;
            }
            _taskSearch = DrawSearch(_taskSearch);
            // 同一次 Layout 和 Repaint 复用快照，避免任务完成或回池时改变控件数量。
            if (UnityEngine.Event.current.type == EventType.Layout)
                ETaskTracker.GetSnapshot(_tasks);
        }

        private void DrawTasks()
        {
            if (!ETaskTracker.Enabled)
            {
                EditorGUILayout.HelpBox("开启跟踪后显示新建的 ETask。关闭跟踪会清空记录，不会取消或消费任务。", MessageType.Info);
                return;
            }

            int pending = 0, matches = 0;
            foreach (var task in _tasks)
            {
                if (task.Status == ETaskStatus.Pending) pending++;
                if (MatchesTask(task)) matches++;
            }
            int pages = Math.Max(1, (matches + TasksPerPage - 1) / TasksPerPage);
            _taskPage = Math.Min(_taskPage, pages - 1);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"等待中 {pending}    完成未消费 {_tasks.Count - pending}    匹配 {matches}    上限 {ETaskTracker.Capacity}");
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(_taskPage == 0))
                    if (GUILayout.Button("上一页", EditorStyles.miniButton)) _taskPage--;
                GUILayout.Label($"{_taskPage + 1} / {pages}");
                using (new EditorGUI.DisabledScope(_taskPage + 1 >= pages))
                    if (GUILayout.Button("下一页", EditorStyles.miniButton)) _taskPage++;
            }
            if (matches == 0)
                EditorGUILayout.HelpBox("暂无匹配任务。搜索按任务类型过滤，已消费的任务会自动移除。", MessageType.Info);

            int index = 0;
            foreach (var task in _tasks)
            {
                if (!MatchesTask(task)) continue;
                if (index++ < _taskPage * TasksPerPage) continue;
                if (index > (_taskPage + 1) * TasksPerPage) break;
                string description = task.Status == ETaskStatus.Pending
                    ? $"等待中  {task.ElapsedSeconds:F2} s"
                    : $"{task.Status}  耗时 {task.ElapsedSeconds:F2} s  未消费 {task.UnconsumedSeconds:F2} s";
                var title = new GUIContent($"#{task.Id}   {description}    {task.TypeName}", task.TypeName);
                if (string.IsNullOrEmpty(task.StackTrace))
                    EditorGUILayout.LabelField(title);
                else if (EditorGUILayout.Foldout(_expandedTask == task.Id, title, true))
                {
                    _expandedTask = task.Id;
                    EditorGUILayout.HelpBox(task.StackTrace, MessageType.None);
                    if (GUILayout.Button("复制创建堆栈", EditorStyles.miniButton))
                        EditorGUIUtility.systemCopyBuffer = task.StackTrace;
                }
                else if (_expandedTask == task.Id) _expandedTask = 0;
            }
        }

        private bool MatchesTask(ETaskTracker.Entry task) =>
            (!_onlyUnconsumed || task.Status != ETaskStatus.Pending) &&
            (string.IsNullOrWhiteSpace(_taskSearch) || task.TypeName.IndexOf(_taskSearch, StringComparison.OrdinalIgnoreCase) >= 0);

        private DLCUpdateProgress _dlcProgress;

        private void DrawDlcProgress()
        {
            var progress = _dlcProgress;
            if (progress.Stage == DLCUpdateStage.Idle)
            {
                EditorGUILayout.HelpBox("尚无 DLC 更新记录。Editor 直读资源时会跳过远端初始化。", MessageType.Info);
                return;
            }

            string stage = progress.Stage switch
            {
                DLCUpdateStage.CheckingVersion => "查询版本",
                DLCUpdateStage.ReadingManifest => "读取清单",
                DLCUpdateStage.Downloading => "下载资源",
                DLCUpdateStage.Verifying => "校验资源",
                DLCUpdateStage.Switching => "切换索引",
                DLCUpdateStage.Succeeded => "成功",
                DLCUpdateStage.Failed => "失败",
                _ => progress.Stage.ToString()
            };
            EditorGUILayout.LabelField($"{(progress.IsInitialization ? "DLC 初始化" : "DLC 更新")}  ·  {stage}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("目标版本", string.IsNullOrEmpty(progress.VersionName) ? "—" : progress.VersionName);
            var rect = EditorGUILayout.GetControlRect(false, 22f);
            EditorGUI.ProgressBar(rect, progress.Progress, $"文件进度  {progress.Progress:P1}");
            EditorGUILayout.LabelField("已校验文件", $"{progress.CompletedFiles} / {progress.TotalFiles}    缓存命中 {progress.CachedFiles}");
            EditorGUILayout.LabelField("已校验大小", $"{EditorUtility.FormatBytes(progress.VerifiedBytes)} / {EditorUtility.FormatBytes(progress.TotalBytes)}");
            EditorGUILayout.LabelField("预计下载", EditorUtility.FormatBytes(progress.DownloadBytes));
            EditorGUILayout.LabelField("传输中待校验", EditorUtility.FormatBytes(progress.InFlightBytes));
            if (progress.Stage == DLCUpdateStage.Failed)
            {
                string resource = string.IsNullOrEmpty(progress.FailedResource) ? "" : $"  ·  {progress.FailedResource}";
                EditorGUILayout.HelpBox($"失败原因  {progress.Error}{resource}", MessageType.Error);
            }
            else if (progress.IsInitialization)
                EditorGUILayout.HelpBox("初始化只准备清单与索引，其他资源按需加载。", MessageType.Info);
        }

        private void DrawAssetBundleLoader()
        {
            if (!AssetBundleLoader.HasInstance()) return;

            var loader = AssetBundleLoader.Instance;
            EditorGUILayout.LabelField($"资源请求 {loader.RequestDict.Count}  |  " +
                (loader.CanChangeVersion ? "可切换版本" : "等待下载完成或释放资源后切换版本"));
            foreach (var info in loader.RequestDict.Values)
            {
                if (!string.IsNullOrWhiteSpace(_searchText) &&
                    info.AbName.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) < 0) continue;

                var bundle = info.MainInfo;
                EditorGUILayout.LabelField(
                    $"{GUIStyles.MainPrefix}{info.AbName}  |  引用 {bundle.RefCount}  |  缓存剩余 {info.AliveCountDownTime:F1} s",
                    GUIStyles.MainStyle);
                foreach (var handler in info.ReferList)
                {
                    var owner = handler.GetType().Name;
                    if (handler is ResPoolBehaviour pool && pool != null) owner += $" ({pool.ResName})";
                    EditorGUILayout.LabelField(
                        $"{GUIStyles.DependencyPrefix}{owner}  |  {(handler.Alive ? "持有中" : "已失效")}",
                        GUIStyles.DependencyStyle);
                }

                EditorGUILayout.Space(5f);
            }
        }
    }
}

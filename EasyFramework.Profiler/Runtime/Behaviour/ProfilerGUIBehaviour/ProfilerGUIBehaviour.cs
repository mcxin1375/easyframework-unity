/*----------------------------------------------------------------
// author: Cookie(mcx)
// date: 2023/12/25
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace EasyFramework.Profiler
{
    public class ProfilerGUIBehaviour : MonoBehaviour
    {
        public readonly FPSEx FPSEx = new();
        // ProfilerRecorderEx touches Unity runtime APIs in its constructor. MonoBehaviour
        // field initializers run from the native-backed constructor, where those APIs are
        // not allowed (notably Debug.isDebugBuild in a non-editor player).
        public ProfilerRecorderEx ProfilerRecorderEx;
        public readonly ProfilerDeviceEx ProfilerDeviceEx = new();
        
        private GUIStyle _detailsStyle;
        private GUIStyle _headerStyle;
        private Vector2 _scrollPosition;

        private const float UpdateInterval = 0.5f;
        
        private string _headerStr;
        private string _frameMetricsStr;
        private string _memoryStr;
        private string _renderStr;
        private string _deviceStr;
        private readonly StringBuilder _headerBuilder = new();
        private float _time;
        private int _renderFrame = -1;
        private int _recordedRenderFrame = -1;
        private double _renderSampleTime;
        private double _cpuFrameTimeMs = -1;
        private double _gpuFrameTimeMs = -1;
        private FrameTiming[] _frameTimings;

        private readonly ProfilerMetricHistory _mainThreadHistory = new();
        private ProfilerMetricHistory _gcAllocationHistory;
        private ProfilerMetricHistory _setPassHistory;
        private ProfilerMetricHistory _drawCallHistory;
        private ProfilerMetricHistory _batchHistory;
        private ProfilerMetricHistory _triangleHistory;
        private ProfilerMetricHistory _vertexHistory;

        private bool _drawDetails;
        private IInputManager _input;
        private ProfilerPointer _pointer;
        private static Rect HeaderRect => new(0, 0, Screen.width, 30);
        private Texture2D _bgTexture;
        
        private ProfilerSettings Settings => ProfilerSettings.Instance;
        
        void Awake()
        {
            ProfilerRecorderEx = new ProfilerRecorderEx();
            _frameTimings = new FrameTiming[1];

            if (_bgTexture == null)
            {
                _bgTexture = new Texture2D(1, 1);
                _bgTexture.SetPixel(0, 0, Settings.recorderBgColor);
                _bgTexture.Apply();
            }

            _headerStyle = new GUIStyle()
            {
                fontSize = Settings.recorderFontSize,
                alignment = TextAnchor.MiddleLeft,
                normal = { background = _bgTexture, textColor = Settings.recorderFontColor },
            };
            _detailsStyle = new GUIStyle
            {
                fontSize = Settings.recorderFontSize,
                alignment = TextAnchor.UpperLeft,
                normal = { background = _bgTexture, textColor = Settings.recorderFontColor },
            };
            
            ProfilerDeviceEx.AwakeTime = Time.realtimeSinceStartup;
            ProfilerDeviceEx.StartBatteryLevel = SystemInfo.batteryLevel < 0 ? 100 : (int)(SystemInfo.batteryLevel * 100);
        }

        private void OnEnable()
        {
            UpdateInputBlocker();
            _input = F.InputManager;
            _input.OnInputEvent += OnInputAction;
            if (_drawDetails) CreateDetailHistories();
            ProfilerRecorderEx?.SetDetailedEnabled(_drawDetails);
            RenderPipelineManager.endContextRendering += OnContextRendered;
            Camera.onPostRender += OnCameraRendered;
        }

        private void OnDisable()
        {
            if (_input != null) _input.OnInputEvent -= OnInputAction;
            _input = null;
            _pointer = default;
            RenderPipelineManager.endContextRendering -= OnContextRendered;
            Camera.onPostRender -= OnCameraRendered;
            SetInputBlocked(false);
            ProfilerRecorderEx?.SetDetailedEnabled(false);
            ProfilerDeviceEx.Dispose();
            ClearDetailHistories();
        }

        private void OnDestroy()
        {
            SetInputBlocked(false);
            ProfilerRecorderEx?.Dispose();
            ProfilerDeviceEx.Dispose();
            if (_bgTexture != null)
            {
                if (Application.isPlaying) Destroy(_bgTexture);
                else DestroyImmediate(_bgTexture);
            }
        }

        void Update()
        {
            FPSEx.OnUpdate();
            ProfilerRecorderEx.OnUpdate();
            UpdateFrameHistories();
            UpdateFrameTiming();

            float now = Time.unscaledTime;
            if (now >= _time)
            {
                _time = now + UpdateInterval;
                double statsNow = Time.unscaledTimeAsDouble;

                StringBuilder sb = _headerBuilder;
                sb.Clear();
                sb.Append($"FPS: <color=yellow>{(FPSEx.FrameTimeMs > 0 ? FPSEx.FPS.ToString() : "N/A")}</color>");
                sb.Append($" ({(FPSEx.FrameTimeMs > 0 ? $"{FPSEx.FrameTimeMs:N1}ms" : "N/A")})");
                sb.Append($" M(U/R): {ProfilerRecorderEx.FormatByte(nameof(ProfilerRecorderEx.TotalUsedMemory))}/{ProfilerRecorderEx.FormatByte(nameof(ProfilerRecorderEx.TotalReservedMemory))}");
                sb.Append($" SC: {ProfilerRecorderEx.FormatNumber(nameof(ProfilerRecorderEx.SetPassCallsCount))}");
                sb.Append($" DC: {ProfilerRecorderEx.FormatNumber(nameof(ProfilerRecorderEx.DrawCallsCount))}");
                sb.Append($" B: {ProfilerRecorderEx.FormatNumber(nameof(ProfilerRecorderEx.BatchesCount))}");
                sb.Append($" T: {ProfilerRecorderEx.FormatNumber(nameof(ProfilerRecorderEx.TrianglesCount))}");
                sb.Append($" V: {ProfilerRecorderEx.FormatNumber(nameof(ProfilerRecorderEx.VerticesCount))}");
                _headerStr = sb.ToString();
                _memoryStr = ProfilerRecorderEx.MemoryToString();
                _renderStr = ProfilerRecorderEx.RenderToString();
                if (_drawDetails)
                {
                    _frameMetricsStr = $"最近 1 秒 (最近/均值/峰值) — CPU/GPU: {FormatFrameTime(_cpuFrameTimeMs)} / {FormatFrameTime(_gpuFrameTimeMs)}; Main: {FormatTimeStats(_mainThreadHistory.Read(statsNow - 1))}\n" +
                        $"GC Alloc: {FormatByteStats(_gcAllocationHistory.Read(statsNow - 1))}; SetPass: {FormatNumberStats(_setPassHistory.Read(statsNow - 1))}; DC: {FormatNumberStats(_drawCallHistory.Read(statsNow - 1))}; B: {FormatNumberStats(_batchHistory.Read(statsNow - 1))}\n" +
                        $"Triangles: {FormatNumberStats(_triangleHistory.Read(statsNow - 1))}; Vertices: {FormatNumberStats(_vertexHistory.Read(statsNow - 1))}";
                    ProfilerDeviceEx.SampleProcessMemory();
                    _deviceStr = ProfilerDeviceEx.DeviceToString();
                }
            }
        }

        private void UpdateFrameHistories()
        {
            double now = Time.unscaledTimeAsDouble;
            if (ProfilerRecorderEx.IsAvailable(nameof(ProfilerRecorderEx.MainThread)))
                _mainThreadHistory.Add(now, ProfilerRecorderEx.MainThread);
            if (_gcAllocationHistory != null && ProfilerRecorderEx.IsAvailable(nameof(ProfilerRecorderEx.GCAllocatedInFrame)))
                _gcAllocationHistory.Add(now, ProfilerRecorderEx.GCAllocatedInFrame);

            if (_renderFrame < 0 || _renderFrame >= Time.frameCount || _renderFrame == _recordedRenderFrame) return;
            _recordedRenderFrame = _renderFrame;
            double sampleTime = _renderSampleTime;
            if (_setPassHistory != null && ProfilerRecorderEx.IsAvailable(nameof(ProfilerRecorderEx.SetPassCallsCount)))
                _setPassHistory.Add(sampleTime, ProfilerRecorderEx.SetPassCallsCount);
            if (_drawCallHistory != null && ProfilerRecorderEx.IsAvailable(nameof(ProfilerRecorderEx.DrawCallsCount)))
                _drawCallHistory.Add(sampleTime, ProfilerRecorderEx.DrawCallsCount);
            if (_batchHistory != null && ProfilerRecorderEx.IsAvailable(nameof(ProfilerRecorderEx.BatchesCount)))
                _batchHistory.Add(sampleTime, ProfilerRecorderEx.BatchesCount);
            if (_triangleHistory != null && ProfilerRecorderEx.IsAvailable(nameof(ProfilerRecorderEx.TrianglesCount)))
                _triangleHistory.Add(sampleTime, ProfilerRecorderEx.TrianglesCount);
            if (_vertexHistory != null && ProfilerRecorderEx.IsAvailable(nameof(ProfilerRecorderEx.VerticesCount)))
                _vertexHistory.Add(sampleTime, ProfilerRecorderEx.VerticesCount);
        }

        private void UpdateFrameTiming()
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _frameTimings) == 0) return;

            var timing = _frameTimings[0];
            _cpuFrameTimeMs = timing.cpuFrameTime;
            _gpuFrameTimeMs = timing.gpuFrameTime;
        }

        private static string FormatFrameTime(double milliseconds) => milliseconds > 0 ? $"{milliseconds:N1}ms" : "N/A";

        private static string FormatTimeStats(ProfilerMetricWindow window)
        {
            return window.Count == 0 ? "N/A" : $"{window.Last / 1000000d:N1}/{window.Average / 1000000d:N1}/{window.Peak / 1000000d:N1}ms";
        }

        private static string FormatNumberStats(ProfilerMetricWindow window)
        {
            return window.Count == 0 ? "N/A" : $"{window.Last.FormatNumber()}/{window.Average.FormatNumber()}/{window.Peak.FormatNumber()}";
        }

        private static string FormatByteStats(ProfilerMetricWindow window)
        {
            return window.Count == 0 ? "N/A" : $"{window.Last.FormatByte()}/{window.Average.FormatByte()}/{window.Peak.FormatByte()}";
        }

        private void OnContextRendered(ScriptableRenderContext context, List<Camera> cameras)
        {
            foreach (var camera in cameras)
            {
                if (camera.cameraType != CameraType.Game) continue;
                SampleRenderCounters();
                break;
            }
        }

        private void OnCameraRendered(Camera camera)
        {
            if (GraphicsSettings.currentRenderPipeline == null && camera.cameraType == CameraType.Game)
                SampleRenderCounters();
        }

        private void SampleRenderCounters()
        {
            ProfilerRecorderEx.OnRender();
            _renderFrame = Time.frameCount;
            _renderSampleTime = Time.unscaledTimeAsDouble;
        }

        private GUIContent _labelContent1 = new();
        private GUIContent _labelContent2 = new();
        private GUIContent _labelContent3 = new();
        private GUIContent _labelContent4 = new();

        private void SetDetailsVisible(bool value)
        {
            _drawDetails = value;
            _frameMetricsStr = string.Empty;
            if (value) CreateDetailHistories();
            ProfilerRecorderEx.SetDetailedEnabled(value);
            if (!value)
            {
                ProfilerDeviceEx.Dispose();
                ClearDetailHistories();
            }
            UpdateInputBlocker();
        }

        private void ClearDetailHistories()
        {
            _mainThreadHistory.Clear();
            _gcAllocationHistory?.Clear();
            _setPassHistory?.Clear();
            _drawCallHistory?.Clear();
            _batchHistory?.Clear();
            _triangleHistory?.Clear();
            _vertexHistory?.Clear();
        }

        private void CreateDetailHistories()
        {
            _gcAllocationHistory ??= new ProfilerMetricHistory();
            _setPassHistory ??= new ProfilerMetricHistory();
            _drawCallHistory ??= new ProfilerMetricHistory();
            _batchHistory ??= new ProfilerMetricHistory();
            _triangleHistory ??= new ProfilerMetricHistory();
            _vertexHistory ??= new ProfilerMetricHistory();
        }

        private void UpdateInputBlocker() => SetInputBlocked(_drawDetails && isActiveAndEnabled);

        private void SetInputBlocked(bool blocked)
        {
            if (ProfilerManager.HasInstance()) ProfilerManager.Instance.SetInputBlocked(this, blocked);
        }
        
        private void OnInputAction(EInputType type, int id, Vector2 position)
        {
            if (!_pointer.Track(type, id, position)) return;
            if (type == EInputType.Up && _pointer.Clicked(HeaderRect))
                SetDetailsVisible(!_drawDetails);
        }

        void OnGUI()
        {
            GUI.Label(HeaderRect, _headerStr, _headerStyle);

            if (_drawDetails)
            {
                _labelContent4.text = _frameMetricsStr;
                _labelContent1.text = _memoryStr;
                _labelContent2.text = _renderStr;
                _labelContent3.text = _deviceStr;
            
                float contentHeight1 = _detailsStyle.CalcHeight(_labelContent1, Screen.width / 2f);
                float contentHeight2 = _detailsStyle.CalcHeight(_labelContent2, Screen.width / 2f);
                var contentHeight = Mathf.Max(contentHeight1, contentHeight2);
                float metricsHeight = _detailsStyle.CalcHeight(_labelContent4, Screen.width);
                float detailsTop = 31 + metricsHeight;
                GUI.Label(new Rect(0, 31, Screen.width, metricsHeight), _labelContent4, _detailsStyle);
                GUI.Label(new Rect(0, detailsTop, Screen.width / 2f, contentHeight), _labelContent1, _detailsStyle);
                GUI.Label(new Rect(Screen.width / 2f, detailsTop, Screen.width / 2f, contentHeight), _labelContent2, _detailsStyle);
                GUI.Label(new Rect(0, detailsTop + contentHeight, Screen.width, Screen.height - detailsTop - contentHeight), _labelContent3, _detailsStyle);
            }
        }
    }

    internal readonly struct ProfilerMetricWindow
    {
        public readonly long Last;
        public readonly long Average;
        public readonly long Peak;
        public readonly int Count;

        public ProfilerMetricWindow(long last, long average, long peak, int count)
        {
            Last = last;
            Average = average;
            Peak = peak;
            Count = count;
        }
    }

    internal sealed class ProfilerMetricHistory
    {
        private const int Capacity = 256;
        private readonly double[] _times = new double[Capacity];
        private readonly long[] _values = new long[Capacity];
        private int _next;
        private int _count;

        public void Add(double time, long value)
        {
            _times[_next] = time;
            _values[_next] = value;
            _next = (_next + 1) % Capacity;
            if (_count < Capacity) _count++;
        }

        public ProfilerMetricWindow Read(double since)
        {
            long total = 0;
            long peak = 0;
            long last = 0;
            int count = 0;
            for (int offset = 0; offset < _count; offset++)
            {
                int index = (_next - offset - 1 + Capacity) % Capacity;
                if (_times[index] < since) break;
                long value = _values[index];
                if (count == 0) last = value;
                total += value;
                if (value > peak) peak = value;
                count++;
            }
            return new ProfilerMetricWindow(last, count == 0 ? 0 : total / count, peak, count);
        }

        public void Clear()
        {
            _next = 0;
            _count = 0;
        }
    }
}

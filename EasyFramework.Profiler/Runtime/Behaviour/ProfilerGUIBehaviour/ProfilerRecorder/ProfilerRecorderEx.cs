/*----------------------------------------------------------------
// author??Cookie(mcx)
// date??2023/12/25
// describe??
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace EasyFramework.Profiler
{
    public static class FloatEx
    {
        public static string FormatNumber(this int num) => FormatHelper.FormatNumber(num);
        public static string FormatNumber(this long num) => FormatHelper.FormatNumber(num);
        public static string FormatByte(this int num) => FormatHelper.FormatByte(num);
        public static string FormatByte(this long num) => FormatHelper.FormatByte(num);
    }

    public class ProfilerRecorderEx
    {
        // ProfilerCategory.Internal
        
        [RecorderInfo(RecorderInfoAttribute.Category.Internal, "Main Thread", false, false)]
        public long MainThread { get; private set; }
        
        // ProfilerCategory.Memory
        
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Total Used Memory", false, false)]
        public long TotalUsedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Total Reserved Memory", false, false)]
        public long TotalReservedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "GC Used Memory", false, false)]
        public long GCUsedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "GC Reserved Memory")]
        public long GCReservedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Audio Used Memory")]
        public long AudioUsedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Audio Reserved Memory")]
        public long AudioReservedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Video Used Memory")]
        public long VideoUsedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Video Reserved Memory")]
        public long VideoReservedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Profiler Used Memory")]
        public long ProfilerUsedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Profiler Reserved Memory")]
        public long ProfilerReservedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "System Used Memory")]
        public long SystemUsedMemory { get; private set; }

        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Gfx Used Memory")]
        public long GfxUsedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Gfx Reserved Memory")]
        public long GfxReservedMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Texture Count")]
        public long TextureCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Texture Memory")]
        public long TextureMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Mesh Count")]
        public long MeshCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Mesh Memory")]
        public long MeshMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Material Count")]
        public long MaterialCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Material Memory")]
        public long MaterialMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "AnimationClip Count")]
        public long AnimationClipCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "AnimationClip Memory")]
        public long AnimationClipMemory { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Asset Count")]
        public long AssetCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "GameObject Count")]
        public long GameObjectCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Scene Object Count")]
        public long SceneObjectCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "Object Count")]
        public long ObjectCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "GC Allocation In Frame Count")]
        public long GCAllocationInFrameCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Memory, "GC Allocated In Frame")]
        public long GCAllocatedInFrame { get; private set; }
        
        // ProfilerCategory.Render
        
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Batches Count", false, false)]
        public long BatchesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "SetPass Calls Count", false, false)]
        public long SetPassCallsCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Draw Calls Count", false, false)]
        public long DrawCallsCount { get; private set; }
        // public const string TotalBatchesCount = "Total Batches Count";
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Triangles Count", false, false)]
        public long TrianglesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Vertices Count", false, false)]
        public long VerticesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Render Textures Count")]
        public long RenderTexturesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Render Textures Bytes")]
        public long RenderTexturesBytes { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Render Textures Changes Count")]
        public long RenderTexturesChangesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Used Buffers Count")]
        public long UsedBuffersCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Used Buffers Bytes")]
        public long UsedBuffersBytes { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Vertex Buffer Upload In Frame Count")]
        public long VertexBufferUploadInFrameCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Vertex Buffer Upload In Frame Bytes")]
        public long VertexBufferUploadInFrameBytes { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Index Buffer Upload In Frame Count")]
        public long IndexBufferUploadInFrameCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Index Buffer Upload In Frame Bytes")]
        public long IndexBufferUploadInFrameBytes { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Shadow Casters Count")]
        public long ShadowCastersCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Used Textures Count")]
        public long UsedTexturesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Used Textures Bytes")]
        public long UsedTexturesBytes { get; private set; }
        
        // (Dynamic Batching)
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Dynamic Batched Draw Calls Count")]
        public long DynamicBatchedDrawCallsCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Dynamic Batches Count")]
        public long DynamicBatchesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Dynamic Batched Triangles Count")]
        public long DynamicBatchedTrianglesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Dynamic Batched Vertices Count")]
        public long DynamicBatchedVerticesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Dynamic Batching Time")]
        public long DynamicBatchingTime { get; private set; }
        
        // (Static Batching)
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Static Batched Draw Calls Count")]
        public long StaticBatchedDrawCallsCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Static Batches Count")]
        public long StaticBatchesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Static Batched Triangles Count")]
        public long StaticBatchedTrianglesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Static Batched Vertices Count")]
        public long StaticBatchedVerticesCount { get; private set; }
            
        // (Instancing)
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Instanced Batched Draw Calls Count")]
        public long InstancedBatchedDrawCallsCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Instanced Batches Count")]
        public long InstancedBatchesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Instanced Batched Triangles Count")]
        public long InstancedBatchedTrianglesCount { get; private set; }
        [RecorderInfo(RecorderInfoAttribute.Category.Render, "Instanced Batched Vertices Count")]
        public long InstancedBatchedVerticesCount { get; private set; }
        
        
        private readonly Dictionary<string, ProfilerRecorder> _profilerRecorderDict = new();
        private readonly Dictionary<string, RecorderBinding> _bindings = new();
        private readonly StringBuilder _textBuilder = new();
        private HashSet<(ProfilerCategory, string)> _releaseCounters;
        private bool _detailedEnabled;

        public long PeakTotalUsedMemory { get; private set; }
        public long PeakGCUsedMemory { get; private set; }

        public ProfilerRecorderEx()
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
            {
                _releaseCounters = new HashSet<(ProfilerCategory, string)>();
                var handles = new List<ProfilerRecorderHandle>();
                ProfilerRecorderHandle.GetAvailable(handles);
                foreach (var handle in handles)
                {
                    var description = ProfilerRecorderHandle.GetDescription(handle);
                    if ((description.Flags & MarkerFlags.AvailabilityNonDevelopment) != 0)
                        _releaseCounters.Add((description.Category, description.Name));
                }
            }

            foreach (PropertyInfo propertyInfo in GetType().GetProperties())
            {
                var recorderInfo = propertyInfo.GetCustomAttribute<RecorderInfoAttribute>();
                if (recorderInfo == null) continue;
                var binding = new RecorderBinding(
                    (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), this, propertyInfo.GetGetMethod()),
                    (Action<long>)Delegate.CreateDelegate(typeof(Action<long>), this, propertyInfo.GetSetMethod(true)),
                    recorderInfo.ProfilerCategory == ProfilerCategory.Render,
                    recorderInfo.Detailed,
                    recorderInfo);
                _bindings.Add(propertyInfo.Name, binding);
                if (!binding.IsDetailed) StartRecorder(propertyInfo.Name, binding);
            }
        }

        private void StartRecorder(string propertyName, RecorderBinding binding)
        {
            var info = binding.Info;
            if (info.EditorOnly && !Application.isEditor) return;
            if (_releaseCounters != null && !_releaseCounters.Contains((info.ProfilerCategory, info.StatName))) return;
            if (!_profilerRecorderDict.ContainsKey(propertyName))
                _profilerRecorderDict.Add(propertyName, ProfilerRecorder.StartNew(info.ProfilerCategory, info.StatName));
        }

        public void SetDetailedEnabled(bool enabled)
        {
            if (_detailedEnabled == enabled) return;
            _detailedEnabled = enabled;

            foreach (var entry in _bindings)
            {
                if (!entry.Value.IsDetailed) continue;
                if (enabled) StartRecorder(entry.Key, entry.Value);
                else if (_profilerRecorderDict.TryGetValue(entry.Key, out var recorder))
                {
                    recorder.Dispose();
                    _profilerRecorderDict.Remove(entry.Key);
                    entry.Value.SetValue(0);
                }
            }
        }

        public void Dispose()
        {
            foreach (ProfilerRecorder recorder in _profilerRecorderDict.Values)
            {
                recorder.Dispose();
            }
            _profilerRecorderDict.Clear();
            foreach (var binding in _bindings.Values) binding.SetValue(0);
            _detailedEnabled = false;
        }

        public void OnUpdate() => ReadCounters(false);

        // Per-frame render counters are reset before Update on some Editor frames.
        // Read their current values only after rendering has actually completed.
        public void OnRender() => ReadCounters(true);

        private void ReadCounters(bool rendered)
        {
            foreach (var entry in _bindings)
            {
                var binding = entry.Value;
                if (binding.IsDetailed && !_detailedEnabled && !_profilerRecorderDict.ContainsKey(entry.Key)) continue;
                if (binding.IsRender != rendered) continue;
                long value = _profilerRecorderDict.TryGetValue(entry.Key, out var recorder) && recorder.Valid
                    ? (rendered ? recorder.CurrentValue : recorder.LastValue)
                    : 0;
                binding.SetValue(value);
            }

            if (!rendered)
            {
                if (IsAvailable(nameof(TotalUsedMemory))) PeakTotalUsedMemory = Math.Max(PeakTotalUsedMemory, TotalUsedMemory);
                if (IsAvailable(nameof(GCUsedMemory))) PeakGCUsedMemory = Math.Max(PeakGCUsedMemory, GCUsedMemory);
            }
        }

        public bool IsAvailable(string propertyName)
        {
            return _profilerRecorderDict.TryGetValue(propertyName, out var recorder) && recorder.Valid;
        }

        public string FormatNumber(string propertyName)
        {
            return IsAvailable(propertyName) ? GetValue(propertyName).FormatNumber() : "N/A";
        }

        public string FormatByte(string propertyName)
        {
            return IsAvailable(propertyName) ? GetValue(propertyName).FormatByte() : "N/A";
        }

        private long GetValue(string propertyName)
        {
            return _bindings[propertyName].GetValue();
        }

        private readonly struct RecorderBinding
        {
            public readonly Func<long> GetValue;
            public readonly Action<long> SetValue;
            public readonly bool IsRender;
            public readonly bool IsDetailed;
            public readonly RecorderInfoAttribute Info;

            public RecorderBinding(Func<long> getValue, Action<long> setValue, bool isRender, bool isDetailed, RecorderInfoAttribute info)
            {
                GetValue = getValue;
                SetValue = setValue;
                IsRender = isRender;
                IsDetailed = isDetailed;
                Info = info;
            }
        }

        public string MemoryToString()
        {
            StringBuilder sb = _textBuilder;
            sb.Clear();
            
            sb.Append($"MainThread: {(IsAvailable(nameof(MainThread)) ? $"{MainThread/1000000:N1}ms" : "N/A")}\n");
            sb.Append($"TotalMemory(Used/Reserve): {FormatByte(nameof(TotalUsedMemory))} / {FormatByte(nameof(TotalReservedMemory))}\n");
            sb.Append($"TotalMemory Peak: {(IsAvailable(nameof(TotalUsedMemory)) ? PeakTotalUsedMemory.FormatByte() : "N/A")}\n");
            // string color = TotalUsedMemory > setting.TotalUsedMemory ? "red" : "white";
            // string color1 = TotalReservedMemory > setting.TotalReservedMemory ? "red" : "white";
            sb.Append($"GC: {FormatByte(nameof(GCUsedMemory))} / {FormatByte(nameof(GCReservedMemory))}\n");
            sb.Append($"GC Peak: {(IsAvailable(nameof(GCUsedMemory)) ? PeakGCUsedMemory.FormatByte() : "N/A")}\n");
            sb.Append($"Audio: {FormatByte(nameof(AudioUsedMemory))} / {FormatByte(nameof(AudioReservedMemory))}\n");
            sb.Append($"Video: {FormatByte(nameof(VideoUsedMemory))} / {FormatByte(nameof(VideoReservedMemory))}\n");
            sb.Append($"Profiler: {FormatByte(nameof(ProfilerUsedMemory))} / {FormatByte(nameof(ProfilerReservedMemory))}\n");
            sb.Append($"Gfx: {FormatByte(nameof(GfxUsedMemory))} / {FormatByte(nameof(GfxReservedMemory))}\n");
            sb.Append($"SystemUsedMemory: {FormatByte(nameof(SystemUsedMemory))}\n\n");

            sb.Append($"Textures: {FormatNumber(nameof(TextureCount))} / {FormatByte(nameof(TextureMemory))}\n");
            sb.Append($"Meshes: {FormatNumber(nameof(MeshCount))} / {FormatByte(nameof(MeshMemory))}\n");
            sb.Append($"Materials: {FormatNumber(nameof(MaterialCount))} / {FormatByte(nameof(MaterialMemory))}\n");
            sb.Append($"AnimationClips: {FormatNumber(nameof(AnimationClipCount))} / {FormatByte(nameof(AnimationClipMemory))}\n");
            sb.Append($"AssetCount: {FormatNumber(nameof(AssetCount))}\n");
            sb.Append($"GameObjectCount: {FormatNumber(nameof(GameObjectCount))}\n");
            sb.Append($"SceneObjectCount: {FormatNumber(nameof(SceneObjectCount))}\n");
            sb.Append($"ObjectCount: {FormatNumber(nameof(ObjectCount))}\n\n");
            sb.Append($"GC Allocated In Frame: {FormatNumber(nameof(GCAllocationInFrameCount))} / {FormatByte(nameof(GCAllocatedInFrame))}\n");
            return sb.ToString();
        }

        public string RenderToString()
        {
            StringBuilder sb = _textBuilder;
            sb.Clear();
            sb.Append($"SetPass Calls: {FormatNumber(nameof(SetPassCallsCount))}\n");
            sb.Append($"Draw Calls: {FormatNumber(nameof(DrawCallsCount))}\n");
            sb.Append($"Batches: {FormatNumber(nameof(BatchesCount))}\n");
            sb.Append($"Tris: {FormatNumber(nameof(TrianglesCount))}\n");
            sb.Append($"Verts: {FormatNumber(nameof(VerticesCount))}\n\n");
            
            sb.Append($"Render Textures: {FormatNumber(nameof(RenderTexturesCount))} / {FormatByte(nameof(RenderTexturesBytes))}\n");
            sb.Append($"RenderTexturesChanges: {FormatNumber(nameof(RenderTexturesChangesCount))}\n");
            sb.Append($"UsedBuffers: {FormatNumber(nameof(UsedBuffersCount))} / {FormatByte(nameof(UsedBuffersBytes))}\n");
            sb.Append($"VertexBufferUploadInFrame: {FormatNumber(nameof(VertexBufferUploadInFrameCount))} / {FormatByte(nameof(VertexBufferUploadInFrameBytes))}\n");
            sb.Append($"IndexBufferUploadInFrame: {FormatNumber(nameof(IndexBufferUploadInFrameCount))} / {FormatByte(nameof(IndexBufferUploadInFrameBytes))}\n");
            sb.Append($"UsedTextures: {FormatNumber(nameof(UsedTexturesCount))} / {FormatByte(nameof(UsedTexturesBytes))}\n");
            sb.Append($"ShadowCasters: {FormatNumber(nameof(ShadowCastersCount))}\n\n");
            
            sb.Append($"(Dynamic)\nDC: {FormatNumber(nameof(DynamicBatchedDrawCallsCount))} Batches: {FormatNumber(nameof(DynamicBatchesCount))} Tris: {FormatNumber(nameof(DynamicBatchedTrianglesCount))} Verts: {FormatNumber(nameof(DynamicBatchedVerticesCount))} Time: {(IsAvailable(nameof(DynamicBatchingTime)) ? DynamicBatchingTime.ToString() : "N/A")}\n");
            sb.Append($"(Static)\nDC: {FormatNumber(nameof(StaticBatchedDrawCallsCount))} Batches: {FormatNumber(nameof(StaticBatchesCount))} Tris: {FormatNumber(nameof(StaticBatchedTrianglesCount))} Verts: {FormatNumber(nameof(StaticBatchedVerticesCount))}\n");
            sb.Append($"(Instancing)\nDC: {FormatNumber(nameof(InstancedBatchedDrawCallsCount))} Batches: {FormatNumber(nameof(InstancedBatchesCount))} Tris: {FormatNumber(nameof(InstancedBatchedTrianglesCount))} Verts: {FormatNumber(nameof(InstancedBatchedVerticesCount))}\n");
            return sb.ToString();
        }
    }
}

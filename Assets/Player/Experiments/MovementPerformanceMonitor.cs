using Unity.Profiling;
using UnityEngine;

namespace Player.Experiments
{
    /// <summary>
    /// Optional lightweight runtime sampling of profiler counters. Unsupported counters
    /// remain unavailable and are reported as such; this is not a replacement for Profiler captures.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MovementPerformanceMonitor : MonoBehaviour
    {
        private ProfilerRecorder _mainThread;
        private ProfilerRecorder _renderThread;
        private ProfilerRecorder _gpuFrame;
        private ProfilerRecorder _gcAllocated;
        private ProfilerRecorder _systemMemory;

        public bool HasMainThread => _mainThread.Valid;
        public bool HasRenderThread => _renderThread.Valid;
        public bool HasGpuFrame => _gpuFrame.Valid;
        public bool HasGcAllocated => _gcAllocated.Valid;
        public bool HasSystemMemory => _systemMemory.Valid;

        public float MainThreadMilliseconds => _mainThread.Valid ? _mainThread.LastValue / 1000000f : 0f;
        public float RenderThreadMilliseconds => _renderThread.Valid ? _renderThread.LastValue / 1000000f : 0f;
        public float GpuFrameMilliseconds => _gpuFrame.Valid ? _gpuFrame.LastValue / 1000000f : 0f;
        public long GcAllocatedBytes => _gcAllocated.Valid ? _gcAllocated.LastValue : 0L;
        public long SystemMemoryBytes => _systemMemory.Valid ? _systemMemory.LastValue : 0L;

        private void OnEnable()
        {
            _mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
            _renderThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread", 15);
            _gpuFrame = ProfilerRecorder.StartNew(ProfilerCategory.Render, "GPU Frame Time", 15);
            _gcAllocated = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 15);
            _systemMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory", 15);
        }

        private void OnDisable()
        {
            _mainThread.Dispose();
            _renderThread.Dispose();
            _gpuFrame.Dispose();
            _gcAllocated.Dispose();
            _systemMemory.Dispose();
        }
    }
}
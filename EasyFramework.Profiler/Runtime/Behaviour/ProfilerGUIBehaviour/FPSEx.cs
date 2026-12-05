using UnityEngine;

namespace EasyFramework.Profiler
{
    public class FPSEx
    {
        public float FpsInterval { get; set; } = 1f;
        public int FPS { get; private set; }
        public float FrameTimeMs { get; private set; }

        private int _frameCount;
        private double _timePassed;
        private double _previousTime = -1;

        public void OnUpdate()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (_previousTime < 0)
            {
                _previousTime = now;
                return;
            }

            double frameTime = now - _previousTime;
            _previousTime = now;
            if (frameTime <= 0) return;

            _frameCount++;
            _timePassed += frameTime;
            if (_timePassed >= FpsInterval)
            {
                FrameTimeMs = (float)(_timePassed * 1000 / _frameCount);
                FPS = Mathf.RoundToInt(1000 / FrameTimeMs);
                _timePassed = 0;
                _frameCount = 0;
            }
        }
    }
}

using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 최근 5분(게임 시간) 동안 얻은 등급 점수 속도(2026-12-15 사용자 "최근 5분", 케주얼 전환 20장).
    /// 화면 쪽에서만 들고 저장하지 않는다. 시간이 뒤로 가거나 점수가 줄면(불러오기 · 새 판) 처음부터 다시 잰다.
    /// </summary>
    public sealed class HabitatGradePace
    {
        private const double SampleSeconds = 10d;
        private const double WindowSeconds = 300d;
        private const double MinSpanSeconds = 60d;
        private const int Capacity = (int)(WindowSeconds / SampleSeconds) + 1;

        private readonly double[] _times = new double[Capacity];
        private readonly int[] _points = new int[Capacity];
        private int _start;
        private int _count;

        /// <summary>지금 게임 시간과 등급 점수를 10초마다 하나씩 남긴다.</summary>
        public void Record(double time, int points)
        {
            if (_count > 0)
            {
                int last = Index(_count - 1);
                if (time < _times[last] || points < _points[last]) _count = 0;
                else if (time - _times[last] < SampleSeconds) return;
            }

            if (_count == Capacity)
            {
                _start = (_start + 1) % Capacity;
                _count--;
            }

            int slot = Index(_count);
            _times[slot] = time;
            _points[slot] = points;
            _count++;
        }

        /// <summary>남은 점수를 지금 배속의 실제 시간 분으로 낸다. 잰 시간이 1분 안쪽이거나 점수가 늘지 않았으면 false.</summary>
        public bool TryMinutes(int remainingPoints, int speed, out int minutes)
        {
            minutes = 0;
            if (_count < 2 || remainingPoints <= 0) return false;

            int first = Index(0);
            int last = Index(_count - 1);
            double span = _times[last] - _times[first];
            int gained = _points[last] - _points[first];
            if (span < MinSpanSeconds || gained <= 0) return false;

            double seconds = remainingPoints * span / gained / Mathf.Max(1, speed);
            minutes = Mathf.Max(1, Mathf.CeilToInt((float)(seconds / 60d)));
            return true;
        }

        private int Index(int offset) => (_start + offset) % Capacity;
    }
}

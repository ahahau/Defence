using System;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>소식 일지 한 줄(2026-12-14 사용자, 케주얼 전환 15장). 글은 한 줄 알림과 같은 문장이다.</summary>
    [Serializable]
    public sealed class HabitatNewsLine
    {
        /// <summary>판 안 시간(초).</summary>
        [field: SerializeField] public double Time { get; set; }

        [field: SerializeField] public string Text { get; set; }
    }
}

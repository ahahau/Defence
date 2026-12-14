using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>
    /// 소식 일지(2026-12-14 사용자 "가: 왼쪽 소식판" · "저장한다" · "큰 일만", 케주얼 전환 15장).
    /// 최근 줄만 판에 저장한다. 저장하는 줄 수는 소식판에 보이는 줄 수와 같다.
    /// </summary>
    public static class HabitatNewsRules
    {
        public const int Kept = 4;

        /// <summary>지금 판 시간으로 한 줄을 더하고 오래된 줄을 버린다.</summary>
        public static void Add(HabitatWorldState state, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (state.News == null) state.News = new List<HabitatNewsLine>();
            state.News.Add(new HabitatNewsLine { Time = state.Time, Text = text });
            while (state.News.Count > Kept) state.News.RemoveAt(0);
            state.NewsAdded++;
        }
    }
}

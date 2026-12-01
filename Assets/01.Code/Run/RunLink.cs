namespace Code.Run
{
    /// <summary>같은 층에서 맞닿은 방 사이 동서 또는 남북 복도, 또는 두 층을 잇는 층간 복도.</summary>
    public class RunLink
    {
        public RunLink(int index, int from, int to, bool isVertical, float length, float fromOffset, float toOffset, bool isFloorLink = false)
        {
            Index = index;
            From = from;
            To = to;
            IsVertical = isVertical;
            Length = length;
            FromOffset = fromOffset;
            ToOffset = toOffset;
            IsFloorLink = isFloorLink;
        }

        public int Index { get; }
        public int From { get; }
        public int To { get; }
        public bool IsVertical { get; }
        public RunAxis Axis => IsVertical ? RunAxis.Vertical : RunAxis.Horizontal;
        public float Length { get; }
        public float FromOffset { get; }
        public float ToOffset { get; }

        /// <summary>위층 방(<see cref="From"/>)에서 아래층 방(<see cref="To"/>)으로 내려가는 층간 복도다.</summary>
        public bool IsFloorLink { get; }
    }
}

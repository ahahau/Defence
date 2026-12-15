using System.Globalization;

namespace Code.UI.Habitat
{
    /// <summary>채집 던전 화면의 큰 수에 자릿점을 찍는다(2026-12-15 사용자 "자릿점", 케주얼 전환 19장). 예: 634634 → 634,634.</summary>
    public static class HabitatNumberText
    {
        public static string Group(long value) => value.ToString("N0", CultureInfo.InvariantCulture);
    }
}

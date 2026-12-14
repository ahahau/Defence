using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>
    /// 장식 세트(2026-12-14 사용자, 케주얼 전환 14-1): 기본 · 얼음 · 용암 · 무덤. 세트는 등급 문턱에 닿으면 열린다.
    /// 기본 세트는 처음부터 열려 있다.
    /// </summary>
    public static class HabitatDecorationRules
    {
        public const int SetCount = 4;

        private static readonly HabitatDecorationKind[][] SetKinds =
        {
            new[] { HabitatDecorationKind.Candle, HabitatDecorationKind.Pot, HabitatDecorationKind.Bookshelf, HabitatDecorationKind.Campfire, HabitatDecorationKind.Chest },
            new[] { HabitatDecorationKind.IceRock, HabitatDecorationKind.Icicle, HabitatDecorationKind.StoneUrns, HabitatDecorationKind.IceBarrel },
            new[] { HabitatDecorationKind.RedRock, HabitatDecorationKind.Stalagmite, HabitatDecorationKind.OrePile, HabitatDecorationKind.SteamVent },
            new[] { HabitatDecorationKind.Pumpkin, HabitatDecorationKind.Tombstone, HabitatDecorationKind.GraveCross, HabitatDecorationKind.Skull }
        };

        /// <summary>그 세트의 장식 종류. 카드 칸 순서와 같다.</summary>
        public static IReadOnlyList<HabitatDecorationKind> Kinds(int set) => set >= 0 && set < SetCount ? SetKinds[set] : System.Array.Empty<HabitatDecorationKind>();

        /// <summary>장식 종류가 든 세트. 모르는 종류는 -1.</summary>
        public static int SetOf(HabitatDecorationKind kind)
        {
            for (int set = 0; set < SetCount; set++)
            {
                if (System.Array.IndexOf(SetKinds[set], kind) >= 0) return set;
            }

            return -1;
        }

        /// <summary>세트가 열리는 등급. 설정에 값이 없으면 열리지 않는다(기본 세트는 늘 0).</summary>
        public static int SetGrade(HabitatSettings settings, int set)
        {
            if (set == 0) return 0;
            int[] grades = settings.DecorationSetGrades;
            return grades != null && set > 0 && set < grades.Length ? grades[set] : int.MaxValue;
        }

        public static bool IsSetOpen(HabitatSettings settings, int grade, int set) => set >= 0 && set < SetCount && grade >= SetGrade(settings, set);

        public static bool IsOpen(HabitatSettings settings, int grade, HabitatDecorationKind kind) => IsSetOpen(settings, grade, SetOf(kind));
    }
}

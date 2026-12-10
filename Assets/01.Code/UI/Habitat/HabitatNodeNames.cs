using Code.Habitat;

namespace Code.UI.Habitat
{
    /// <summary>노드 구역 이름(R1): 이끼 = 버섯 굴, 돌 = 수정 동굴, 흙 = 야영지.</summary>
    public static class HabitatNodeNames
    {
        public static string Name(HabitatMap map, int node)
        {
            switch (map.NodeTile(node))
            {
                case HabitatTile.Grass:
                    return "버섯 굴";
                case HabitatTile.Stone:
                    return "수정 동굴";
                default:
                    return "야영지";
            }
        }

        public static string FacilityName(HabitatFacilityKind kind) => kind == HabitatFacilityKind.Ore ? "수정 광맥" : "버섯밭";

        /// <summary>일꾼 종류 이름(2026-12-10 사용자: 슬라임 · 골렘 · 꽃눈).</summary>
        public static string WorkerName(HabitatWorkerKind kind) =>
            kind == HabitatWorkerKind.Golem ? "골렘" : kind == HabitatWorkerKind.Flower ? "꽃눈" : "슬라임";

        /// <summary>장식 이름(2026-12-10 사용자 꾸미기 장식).</summary>
        public static string DecorationName(HabitatDecorationKind kind) => kind switch
        {
            HabitatDecorationKind.Candle => "촛불",
            HabitatDecorationKind.Pot => "항아리",
            HabitatDecorationKind.Bookshelf => "책장",
            HabitatDecorationKind.Campfire => "모닥불",
            HabitatDecorationKind.Chest => "보물상자",
            _ => "장식"
        };

        /// <summary>도전 단계 이름. 마지막 단계는 "용사"다(2026-12-10 사용자).</summary>
        public static string ChallengeName(int stage) => stage == HabitatChallengeRules.FinalStage ? "용사" : $"{stage}단계";

        /// <summary>회차를 붙인 도전 이름. 용사 2회차부터 "용사 n회차"다(2026-12-10 사용자 "용사 뒤 끝없는 도전").</summary>
        public static string ChallengeName(int stage, int lap) => stage == HabitatChallengeRules.FinalStage && lap > 1 ? $"용사 {lap}회차" : ChallengeName(stage);

        /// <summary>숫자 뒤 목적격 조사(2 · 4 · 5 · 9는 "를").</summary>
        public static string ObjectParticle(int number)
        {
            int last = number % 10;
            return last == 2 || last == 4 || last == 5 || last == 9 ? "를" : "을";
        }
    }
}

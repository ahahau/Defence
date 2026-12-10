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
    }
}

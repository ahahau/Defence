using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 첫 지도(케주얼 전환 R1 · R2 · R5 · R8, 목업 Docs/Design/Mockups/habitat-mockup6-*.png). 곧은 벽의 노드 7개가
    /// 야영지(아래 가운데)에서 세 갈래로 뻗고 사다리로 이어진다. 처음엔 야영지 · 버섯 굴 1 · 수정 동굴 1만 열려 있다.
    /// 지도 데이터를 에셋으로 옮기기 전까지 규칙 모델과 에디터 시뮬레이션이 같이 쓴다.
    /// </summary>
    public static class HabitatDefaultMap
    {
        private const string Rows =
            "....................................................|" +
            "....................................................|" +
            "....................................................|" +
            "...gggggggggggggggggg...gggggg.......ssss....ssss...|" +
            "...gggggggggggggggggg...gggggg.......ssss....ssss...|" +
            "...ggggg....ggggggggg...gggggggggg...ssss....ssss...|" +
            "...ggggg....ggggggggg...gggggggggg...ssssssssssss...|" +
            "...gggggggggggggggggg...gggggggggg...ssssssssssss...|" +
            "...gggggggggggggggggg...gggggggggg...ssssssssssss...|" +
            "...gggggggggggggggggg...gggggggggg...ssssssssssss...|" +
            "........................gggggggggg...ssssssssssss...|" +
            ".....................................ssssssssssss...|" +
            "....................................................|" +
            "....................................................|" +
            "...gggggggggggggggg.................................|" +
            "...gggggggggggggggg................ssssssssss.......|" +
            "...gggggggg.ggggggg................ssssssssss.......|" +
            "...ggwwgggg.ggggggg....ssssssss....ssssssssss.......|" +
            "...ggwwgggg.ggggggg....ssssssss....ssssssssss.......|" +
            "...gggggggg.ggggggg....ssssssss....ssss.............|" +
            "...gggggggggggggggg....ssssssss....ssss.............|" +
            "...gggggggggggggggg....ssssssss....ssss.............|" +
            "...gggggggg............ssssssss....ssss.............|" +
            "...gggggggg........................ssssssssss.......|" +
            "...................................ssssssssss.......|" +
            "...................................ssssssssss.......|" +
            "...................................ssssssssss.......|" +
            "....................................................|" +
            "....................................................|" +
            "....................................................|" +
            "....................dddddddddddddd..................|" +
            "....................dddddddddddddd..................|" +
            "....................dddddddddddddd..................|" +
            "....................dddddddddddddd..................|" +
            "....................dddddddddddddd..................|" +
            "....................dddddddddddddd..................|" +
            "........................dddddd......................|" +
            "........................dddddd......................|" +
            "....................................................|" +
            "....................................................|" +
            "....................................................";

        public static readonly Vector2Int Entry = new Vector2Int(26, 37);
        public static readonly Vector2Int Exit = new Vector2Int(28, 36);

        // [야영지 쪽, 먼 쪽] 차례. 야영지 → 버섯 굴 · 가운데 수정 동굴 · 오른쪽 수정 동굴, 그 위로 한 노드씩.
        private static readonly Vector2Int[] LadderPairs =
        {
            new Vector2Int(20, 30), new Vector2Int(18, 21),
            new Vector2Int(26, 30), new Vector2Int(26, 22),
            new Vector2Int(33, 30), new Vector2Int(35, 26),
            new Vector2Int(12, 14), new Vector2Int(10, 9),
            new Vector2Int(28, 17), new Vector2Int(26, 10),
            new Vector2Int(42, 15), new Vector2Int(39, 11)
        };

        private static readonly Vector2Int PlantPreset = new Vector2Int(7, 18);
        private static readonly Vector2Int OrePreset = new Vector2Int(41, 23);

        // 잠긴 노드 넷을 열 때 함께 놓이는 역할 시설 자리. 놓을 수 있는 칸 중 노드 가운데에 가장 가까운 곳(2026-12-10 사용자 "열 때 시작 시설 하나").
        private static readonly Vector2Int[] StarterCells =
        {
            new Vector2Int(12, 6), new Vector2Int(28, 6), new Vector2Int(42, 7), new Vector2Int(26, 19)
        };

        /// <summary>지도를 새로 만든다. 부를 때마다 새 인스턴스다(노드 열림은 판마다 다르다).</summary>
        public static HabitatMap Create() => HabitatMap.FromRows(Rows.Split('|'), Entry, Exit, LadderPairs,
            new[] { Entry, PlantPreset, OrePreset }, StarterCells);

        /// <summary>시작할 때 미리 놓인 버섯밭 1 · 수정 광맥 1(7-1 · R2).</summary>
        public static HabitatFacilityPlacement[] CreatePresets() => new[]
        {
            new HabitatFacilityPlacement(HabitatFacilityKind.Plant, PlantPreset),
            new HabitatFacilityPlacement(HabitatFacilityKind.Ore, OrePreset)
        };
    }
}

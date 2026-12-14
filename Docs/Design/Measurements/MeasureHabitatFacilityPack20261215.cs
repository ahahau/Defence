// 2026-12-15 기획 점검: 노드 11개를 모두 열고 칸마다 수정 광맥 → 버섯밭 순으로 놓아 보아 놓을 수 있는 시설 수와 일하는 칸에 닿는 시설 수를 센다.
// 결과(씨앗 101): 시설 116곳(새로 106 + 처음부터 있던 10), 116곳 모두 일하는 칸에 닿음. 케주얼 전환 18장 · MaxHeroLap 주석의 "36곳"과 다르다.
// 실행: unity cmd eval_file Docs/Design/Measurements/MeasureHabitatFacilityPack20261215.cs (플레이 모드 · 저장 · 씬 물체를 쓰지 않는다)
var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<Code.Habitat.HabitatSettingsSO>("Assets/07.SO/Habitat/HabitatSettings.asset");
var settings = UnityEngine.JsonUtility.FromJson<Code.Habitat.HabitatSettings>(UnityEngine.JsonUtility.ToJson(asset.Settings));
var state = Code.Habitat.HabitatWorld.CreateNewState(settings, Code.Habitat.HabitatDefaultMap.CreatePresets(), 101);
var world = new Code.Habitat.HabitatWorld(settings, Code.Habitat.HabitatDefaultMap.Create(), state);
state.Mana = 1e9;
for (int pass = 0; pass < 20; pass++)
    for (int n = 0; n < world.Map.NodeCount; n++)
        if (world.Map.CanOpenNode(n)) Code.Habitat.HabitatCommands.OpenNode(world, n);
int open = 0;
for (int n = 0; n < world.Map.NodeCount; n++) if (world.Map.IsNodeOpen(n)) open++;
int placed = 0;
for (int y = 0; y < world.Map.Height - 1; y++)
{
    for (int x = 0; x < world.Map.Width - 1; x++)
    {
        var cell = new UnityEngine.Vector2Int(x, y);
        foreach (var kind in new[] { Code.Habitat.HabitatFacilityKind.Ore, Code.Habitat.HabitatFacilityKind.Plant })
        {
            if (!Code.Habitat.HabitatGridRules.CanPlace(world.Map, state.Facilities, state.Decorations, kind, cell)) continue;
            if (Code.Habitat.HabitatCommands.PlaceFacility(world, kind, cell) == Code.Habitat.HabitatCommandResult.Ok) { placed++; break; }
        }
    }
}
bool[] blocked = Code.Habitat.HabitatGridRules.BuildBlocked(world.Map, state.Facilities, state.Decorations);
int[] distances = Code.Habitat.HabitatGridRules.Distances(world.Map, blocked, world.Map.ToIndex(world.Map.Entry));
int reachable = 0;
foreach (var facility in state.Facilities) if (Code.Habitat.HabitatGridRules.FindWorkCell(world.Map, distances, facility.Cell) >= 0) reachable++;
return $"nodes open {open}/{world.Map.NodeCount}, facilities {state.Facilities.Count} (placed {placed}), reachable work cell {reachable}";

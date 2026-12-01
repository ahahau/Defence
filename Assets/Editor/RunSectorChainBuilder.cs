using Code.Run;
using UnityEditor;

/// <summary>
/// 시연 런 구역 순서를 전투 자산에 잇는다: 1구역(<c>RunEncounter_Stage1</c>) 다음은 2구역(<c>RunEncounter_Stage2</c>)
/// (2026-12-01 사용자 "이대로 고치기"). 2구역은 마지막 구역이라 비워 둔다. Unity CLI: <c>RunSectorChainBuilder.Apply()</c>.
/// </summary>
public static class RunSectorChainBuilder
{
    private const string FirstPath = "Assets/07.SO/Run/RunEncounter_Stage1.asset";
    private const string SecondPath = "Assets/07.SO/Run/RunEncounter_Stage2.asset";

    [MenuItem("Tools/Dungeon Keeper/Link Run Sectors")]
    public static string Apply()
    {
        RunEncounterSO first = AssetDatabase.LoadAssetAtPath<RunEncounterSO>(FirstPath);
        RunEncounterSO second = AssetDatabase.LoadAssetAtPath<RunEncounterSO>(SecondPath);
        if (first == null || second == null) return "encounter asset missing";
        Link(first, second);
        Link(second, null);
        AssetDatabase.SaveAssets();
        return $"{first.name} -> {second.name}";
    }

    private static void Link(RunEncounterSO encounter, RunEncounterSO next)
    {
        SerializedObject serialized = new(encounter);
        serialized.FindProperty("<NextSector>k__BackingField").objectReferenceValue = next;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(encounter);
    }
}

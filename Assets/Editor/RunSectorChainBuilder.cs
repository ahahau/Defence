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

    /// <summary>
    /// 2구역 2층 서쪽 치유 샘을 마법 방벽으로 바꾼다(2026-12-01 사용자 결정 "2구역 2층 샘 자리"). 1층 샘은 그대로다.
    /// Unity CLI: <c>RunSectorChainBuilder.PlaceSecondFloorBarrier()</c>.
    /// </summary>
    public static string PlaceSecondFloorBarrier()
    {
        RunEncounterSO second = AssetDatabase.LoadAssetAtPath<RunEncounterSO>(SecondPath);
        if (second == null) return "encounter asset missing";
        SerializedObject serialized = new(second);
        SerializedProperty layout = serialized.FindProperty("<GridLayout>k__BackingField");
        for (int i = 0; i < layout.arraySize; i++)
        {
            SerializedProperty room = layout.GetArrayElementAtIndex(i);
            SerializedProperty kind = room.FindPropertyRelative("<Kind>k__BackingField");
            if (room.FindPropertyRelative("<Floor>k__BackingField").intValue != 1 || kind.intValue != (int)RunRoomKind.HealingSpring) continue;
            kind.intValue = (int)RunRoomKind.MagicBarrier;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(second);
            AssetDatabase.SaveAssets();
            return $"room {i} -> MagicBarrier";
        }
        return "no second-floor spring";
    }

    /// <summary>
    /// 2구역 1층 서쪽 치유 샘을 굴 감옥으로 바꾼다(2026-12-02 사용자 결정 "2구역 1층 샘 자리 + 런 끝 정산").
    /// Unity CLI: <c>RunSectorChainBuilder.PlaceFirstFloorPrison()</c>.
    /// </summary>
    public static string PlaceFirstFloorPrison()
    {
        RunEncounterSO second = AssetDatabase.LoadAssetAtPath<RunEncounterSO>(SecondPath);
        if (second == null) return "encounter asset missing";
        SerializedObject serialized = new(second);
        SerializedProperty layout = serialized.FindProperty("<GridLayout>k__BackingField");
        for (int i = 0; i < layout.arraySize; i++)
        {
            SerializedProperty room = layout.GetArrayElementAtIndex(i);
            SerializedProperty kind = room.FindPropertyRelative("<Kind>k__BackingField");
            if (room.FindPropertyRelative("<Floor>k__BackingField").intValue != 0 || kind.intValue != (int)RunRoomKind.HealingSpring) continue;
            kind.intValue = (int)RunRoomKind.Prison;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(second);
            AssetDatabase.SaveAssets();
            return $"room {i} -> Prison";
        }
        return "no first-floor spring";
    }

    /// <summary>
    /// 2구역 2층 북 함정 방을 감시실, 동 금고를 전송 방으로 바꾼다(2026-12-02 사용자 결정 "2구역 2층 함정·금고 자리").
    /// Unity CLI: <c>RunSectorChainBuilder.PlaceSecondFloorRaidRooms()</c>.
    /// </summary>
    public static string PlaceSecondFloorRaidRooms()
    {
        RunEncounterSO second = AssetDatabase.LoadAssetAtPath<RunEncounterSO>(SecondPath);
        if (second == null) return "encounter asset missing";
        SerializedObject serialized = new(second);
        SerializedProperty layout = serialized.FindProperty("<GridLayout>k__BackingField");
        string result = string.Empty;
        for (int i = 0; i < layout.arraySize; i++)
        {
            SerializedProperty room = layout.GetArrayElementAtIndex(i);
            if (room.FindPropertyRelative("<Floor>k__BackingField").intValue != 1) continue;
            SerializedProperty kind = room.FindPropertyRelative("<Kind>k__BackingField");
            if (kind.intValue == (int)RunRoomKind.Trap) { kind.intValue = (int)RunRoomKind.Watch; result += $"room {i} -> Watch "; }
            else if (kind.intValue == (int)RunRoomKind.Vault) { kind.intValue = (int)RunRoomKind.Teleporter; result += $"room {i} -> Teleporter "; }
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(second);
        AssetDatabase.SaveAssets();
        return result.Length > 0 ? result : "no second-floor trap or vault";
    }

    /// <summary>
    /// 2구역 2층 서쪽 마법 방벽을 치유 샘으로 되돌린다(2026-12-02 사용자 결정 "넷 다 + 수배 +3%": 샘이 없어 2구역이 두 구역 시뮬레이션에서 0승).
    /// Unity CLI: <c>RunSectorChainBuilder.RestoreSecondFloorSpring()</c>.
    /// </summary>
    public static string RestoreSecondFloorSpring()
    {
        RunEncounterSO second = AssetDatabase.LoadAssetAtPath<RunEncounterSO>(SecondPath);
        if (second == null) return "encounter asset missing";
        SerializedObject serialized = new(second);
        SerializedProperty layout = serialized.FindProperty("<GridLayout>k__BackingField");
        for (int i = 0; i < layout.arraySize; i++)
        {
            SerializedProperty room = layout.GetArrayElementAtIndex(i);
            SerializedProperty kind = room.FindPropertyRelative("<Kind>k__BackingField");
            if (room.FindPropertyRelative("<Floor>k__BackingField").intValue != 1 || kind.intValue != (int)RunRoomKind.MagicBarrier) continue;
            kind.intValue = (int)RunRoomKind.HealingSpring;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(second);
            AssetDatabase.SaveAssets();
            return $"room {i} -> HealingSpring";
        }
        return "no second-floor barrier";
    }

    private static void Link(RunEncounterSO encounter, RunEncounterSO next)
    {
        SerializedObject serialized = new(encounter);
        serialized.FindProperty("<NextSector>k__BackingField").objectReferenceValue = next;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(encounter);
    }
}

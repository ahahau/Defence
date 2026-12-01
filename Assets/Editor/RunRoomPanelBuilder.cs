using Code.Run;
using Code.UI.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// DungeonRun 방 이름판을 가장 방이 많은 전투 자산의 방 수만큼 늘린다(2026-12-01 사용자 "이대로 고치기").
/// 씬에 손으로 놓인 이름판이 8개라 방이 10개인 2구역에서 2층 금고·심장에 이름판이 없었다.
/// 마지막 이름판을 복제해 바로 뒤에 두고 디렉터의 <c>roomPanels</c> 끝에 붙인다. 이미 충분하면 아무것도 하지 않는다.
/// Unity CLI: <c>RunRoomPanelBuilder.Apply()</c>.
/// </summary>
public static class RunRoomPanelBuilder
{
    private const string ScenePath = "Assets/00.Scenes/DungeonRun.unity";

    [MenuItem("Tools/Dungeon Keeper/Add Run Room Panels")]
    public static string Apply()
    {
        int needed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:RunEncounterSO"))
        {
            RunEncounterSO encounter = AssetDatabase.LoadAssetAtPath<RunEncounterSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (encounter != null && encounter.GridLayout != null) needed = Mathf.Max(needed, encounter.GridLayout.Length);
        }

        if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
        var scene = EditorSceneManager.GetActiveScene();
        RunBattleDirector director = Object.FindAnyObjectByType<RunBattleDirector>(FindObjectsInactive.Include);
        if (director == null) return "RunBattleDirector not found";

        SerializedObject serialized = new(director);
        SerializedProperty panels = serialized.FindProperty("roomPanels");
        int count = panels.arraySize;
        if (count == 0) return "no room panel to copy";
        if (count >= needed) return $"room panels {count} >= rooms {needed}";
        if (panels.GetArrayElementAtIndex(count - 1).objectReferenceValue is not Component source) return "last room panel missing";

        Transform parent = source.transform.parent;
        int sibling = source.transform.GetSiblingIndex();
        for (int i = count; i < needed; i++)
        {
            GameObject copy = Object.Instantiate(source.gameObject, parent, false);
            copy.name = $"RoomPanel_{i}";
            copy.transform.SetSiblingIndex(++sibling);
            Undo.RegisterCreatedObjectUndo(copy, "Add Run Room Panel");
            panels.arraySize = i + 1;
            panels.GetArrayElementAtIndex(i).objectReferenceValue = copy.GetComponent<RunRoomPanel>();
        }
        serialized.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"room panels {count} -> {needed}";
    }
}

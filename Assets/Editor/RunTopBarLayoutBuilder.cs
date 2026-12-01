using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// DungeonRun 위 막대에서 층 탭이 멈춤 버튼에 가리지 않게 장부·목표 막대·층 탭을 왼쪽으로 당긴다
/// (2026-12-01 사용자 결정 "장부·목표 막대를 왼쪽으로"). 층이 둘 이상인 2구역에서 둘째 탭이 멈춤 버튼에 26px 가렸다.
/// Unity CLI: <c>RunTopBarLayoutBuilder.Apply()</c>.
/// </summary>
public static class RunTopBarLayoutBuilder
{
    private const string ScenePath = "Assets/00.Scenes/DungeonRun.unity";

    // 1920×1080 기준. 장부 글은 약 350폭이라 460이면 남는다. 층 탭 세 칸(150 + 간격 6)은 1014~1476으로 멈춤 버튼(1544~)과 떨어진다.
    private const float LedgerWidth = 460f;
    private const float GoalX = 490f;
    private const float FloorTabsX = 1014f;

    [MenuItem("Tools/Dungeon Keeper/Layout Run Top Bar")]
    public static string Apply()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
        var scene = EditorSceneManager.GetActiveScene();
        Transform hud = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "RunHud") hud = root.transform;
            else if (hud == null) hud = root.transform.Find("RunHud");
        }
        if (hud == null) return "RunHud not found";

        string result = string.Empty;
        if (hud.Find("Ledger") is RectTransform ledger)
        {
            ledger.sizeDelta = new Vector2(LedgerWidth, ledger.sizeDelta.y);
            result += $" ledger {LedgerWidth}";
        }
        else result += " missing:Ledger";
        if (hud.Find("Goal") is RectTransform goal)
        {
            goal.anchoredPosition = new Vector2(GoalX, goal.anchoredPosition.y);
            result += $" goal x {GoalX}";
        }
        else result += " missing:Goal";
        if (hud.Find("FloorTabs") is RectTransform tabs)
        {
            tabs.anchoredPosition = new Vector2(FloorTabsX, tabs.anchoredPosition.y);
            result += $" floor tabs x {FloorTabsX}";
        }
        else result += " missing:FloorTabs";

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return result.Trim();
    }
}

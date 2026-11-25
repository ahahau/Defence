using UnityEngine;
using UnityEngine.SceneManagement;

namespace Code.UI.Run
{
    /// <summary>
    /// 던전 씬을 튜토리얼로 연다(2026-11-25 사용자 결정, 기존 DungeonRun 화면을 다시 쓴다).
    /// 씬이 올라오면 한 번만 세션에 튜토리얼을 요청하고 구독을 푼다. sceneLoaded는 Awake 뒤·Start 전에 불려
    /// 연출기(<c>RunBattleDirector.Start</c>)가 준비를 부르기 전에 요청이 닿는다. 시연 저장은 건드리지 않는다.
    /// </summary>
    public static class RunTutorialEntry
    {
        public static void Load(int buildIndex)
        {
            if (buildIndex < 0) return;
            void OnLoaded(Scene scene, LoadSceneMode mode)
            {
                SceneManager.sceneLoaded -= OnLoaded;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    RunSessionController session = root.GetComponentInChildren<RunSessionController>(true);
                    if (session == null) continue;
                    session.RequestTutorial();
                    return;
                }
                Debug.LogWarning("튜토리얼을 열 던전 화면(RunSessionController)을 찾지 못했습니다.");
            }
            SceneManager.sceneLoaded += OnLoaded;
            SceneManager.LoadScene(buildIndex);
        }
    }
}

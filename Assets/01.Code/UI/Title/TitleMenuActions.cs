using Code.Audio;
using Code.Habitat;
using Code.Stages;
using Code.Run;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Code.UI
{
    /// <summary>
    /// 타이틀 버튼이 부르는 곳.
    ///
    /// 화면은 씬에 세워 두고(에디터에서 보고 고칠 수 있게) 동작만 여기에 둔다.
    /// 버튼의 onClick 은 씬에 배선돼 있어서, 무엇이 걸려 있는지 인스펙터에서 보인다.
    /// </summary>
    public class TitleMenuActions : MonoBehaviour
    {
        /// <summary>타이틀이 올라가는 씬. 인게임 설정 창이 "타이틀로 나가기"에 쓴다.</summary>
        public const string TitleSceneName = "Start";

        /// <summary>시작하면 넘어갈 씬.</summary>
        public const string GameSceneName = "SampleScene";
        /// <summary>본편(새 게임·이어하기). 원본 StageDefense·연습 TrapLab 씬은 2026-11-04에 지웠다.</summary>
        public const string StageSceneName = "TrapCampaign";

        public static bool IsStageScene(string sceneName) => sceneName == StageSceneName;
        private static int DemoSceneIndex => SceneUtility.GetBuildIndexByScenePath(RunDemoSave.ScenePath);
        // 채집 던전이 빌드에 있으면 새 게임 · 이어하기는 그쪽으로 간다(2026-12-09 사용자). FTL 시연 씬 · 저장은 남긴다.
        private static int HabitatSceneIndex => SceneUtility.GetBuildIndexByScenePath(HabitatSave.ScenePath);

        /// <summary>새 게임 · 이어하기가 채집 던전 씬으로 가는지(빌드에 Habitat 씬이 있음).</summary>
        public static bool GoesToHabitat => HabitatSceneIndex >= 0;

        [SerializeField, Tooltip("저장이 없으면 잠글 버튼.")]
        private Button continueButton;

        [SerializeField, Tooltip("잠겼을 때 흐리게 만들 글자.")]
        private TMP_Text continueLabel;

        [SerializeField, Tooltip("채집 던전으로 갈 때 잠글 튜토리얼 버튼(FTL 시연 튜토리얼).")]
        private Button tutorialButton;

        // 카탈로그를 직접 참조하면 타이틀이 스테이지·적·부하 데이터와 프리팹을 모두 올린다. ID 문자열만 둔다.
        [SerializeField, Tooltip("마지막 스테이지 ID. 생성기 StageDefenseBuilder.AddTitleClearRecord가 카탈로그에서 써 넣는다(스테이지 목록이 바뀌면 다시 돌린다).")]
        private string finalStageId;

        [SerializeField, Tooltip("모든 스테이지를 지켜냈으면 보이는 기록. 아니면 비워 자리만 둔다.")]
        private TMP_Text clearRecord;

        [SerializeField, Tooltip("설정 버튼이 여는 창(장부형, SettingsBuilder가 놓고 잇는다). 비면 옛 설정 창을 연다.")]
        private SettingsScreenView settings;

        private bool _backupConfirmationPending;

        private void Start()
        {
            // 타이틀 곡(2026-12-15 사용자 "에셋 적용").
            GameMusicPlayer.Play(MusicCue.Title);
            // 채집 던전 튜토리얼은 아직 없다. 자리는 두고 잠근다(2026-12-09 사용자).
            if (tutorialButton != null && HabitatSceneIndex >= 0)
            {
                tutorialButton.interactable = false;
                // 잠긴 이어하기처럼 글자를 흐리게 해 잠긴 줄 알게 한다(2026-12-11 사용자).
                TMP_Text tutorialLabel = tutorialButton.GetComponentInChildren<TMP_Text>(true);
                if (tutorialLabel != null) tutorialLabel.color = HudPalette.TextMuted;
            }
            RefreshContinue();
            RefreshClearRecord();
        }

        /// <summary>
        /// 마지막 스테이지를 깬 프로필이면 "모든 스테이지 방어 완료"를 보인다(2026-11-02 사용자 결정).
        /// 따로 기록하지 않고 저장된 클리어 목록을 읽기만 한다.
        /// </summary>
        private void RefreshClearRecord()
        {
            if (clearRecord == null)
                return;
            // 읽기만 한다. 손상된 프로필은 기록 없음으로 보고 오류 로그는 스테이지 씬이 남긴다.
            bool allCleared = StageProfile.IsClearedOnDisk(Application.persistentDataPath, finalStageId);
            clearRecord.text = allCleared ? "모든 스테이지 방어 완료" : string.Empty;
        }

        /// <summary>
        /// 이어할 판이 있는지 실행할 때 다시 본다. 씬에 박아 둔 값은 만들 때의 상태일 뿐이라
        /// 저장을 지우고 돌아오면 어긋난다. 감추지 않고 잠그는 건 버튼 자리가 흔들리지 않게 하려는 것이다.
        /// 구 SampleScene 판은 이어하지 않는다(2026-11-02 사용자 결정). 그 저장 파일은 지우거나 바꾸지 않고 둔다.
        /// </summary>
        private void RefreshContinue()
        {
            bool demo = HabitatSceneIndex >= 0 || DemoSceneIndex >= 0;
            bool stageSave = HabitatSceneIndex >= 0 ? HabitatSave.CanContinue()
                : demo ? RunDemoSave.CanContinue() : StageCheckpointStore.HasSave(Application.persistentDataPath);

            if (continueButton != null)
                continueButton.interactable = stageSave;

            if (continueLabel != null)
            {
                continueLabel.color = stageSave ? HudPalette.TextBody : HudPalette.TextMuted;
                continueLabel.text = stageSave && !demo ? "스테이지 이어하기" : "이어하기";
            }
        }

        /// <summary>새 스테이지 판. 이전 준비 저장은 보관하고 영구 강화와 구 런 파일은 유지한다.</summary>
        public void StartNewRun()
        {
            _backupConfirmationPending = false;
            int habitatScene = HabitatSceneIndex;
            if (habitatScene >= 0)
            {
                // 초기 판 전체를 먼저 저장해야 넘어간다. 실패하면 타이틀과 기존 진행을 유지한다.
                if (HabitatSave.BeginNew())
                {
                    GameSfxPlayer.Play(GameSfxCue.UiClick);
                    SceneManager.LoadScene(habitatScene);
                }
                else
                {
                    GameSfxPlayer.Play(GameSfxCue.UiFail);
                    if (continueLabel != null) continueLabel.SetText("새 게임 저장 실패");
                }
                return;
            }
            int demoScene = DemoSceneIndex;
            if (demoScene >= 0)
            {
                if (RunDemoSave.BeginNew())
                {
                    GameSfxPlayer.Play(GameSfxCue.UiClick);
                    SceneManager.LoadScene(demoScene);
                }
                else GameSfxPlayer.Play(GameSfxCue.UiFail);
                return;
            }
            // 타이틀은 구 SampleScene 판으로 들어가지 않는다(2026-11-02 사용자 결정). 스테이지 씬이 빌드에 없으면
            // 구 런 파일을 지우고 SampleScene으로 가는 대신 멈춘다 — 빌드 설정 실수다.
            if (!Application.CanStreamedLevelBeLoaded(StageSceneName))
            {
                Debug.LogError($"{StageSceneName} 씬이 빌드 목록에 없어 새 게임을 시작할 수 없습니다", this);
                GameSfxPlayer.Play(GameSfxCue.UiFail);
                return;
            }
            // 이전 준비 저장을 보관하지 못하면 덮어쓰지 않게 멈춘다. 타이틀에는 팝업 화면이 없어 실패음으로 알린다.
            if (!StageCheckpointStore.EndRun(Application.persistentDataPath))
            {
                GameSfxPlayer.Play(GameSfxCue.UiFail);
                return;
            }
            GameSfxPlayer.Play(GameSfxCue.UiClick);
            SceneManager.LoadScene(StageSceneName);
        }

        /// <summary>스테이지 준비 저장을 그대로 두고 들어간다. 복원은 스테이지 씬이 맡는다.</summary>
        public void ContinueRun()
        {
            int habitatScene = HabitatSceneIndex;
            if (habitatScene >= 0)
            {
                bool loaded = HabitatSave.Load(out _, out bool blocked);
                if (!loaded || blocked)
                {
                    if (!HabitatSave.HasBackup)
                    {
                        if (continueLabel != null) continueLabel.SetText("저장 읽기 실패");
                        GameSfxPlayer.Play(GameSfxCue.UiFail);
                        return;
                    }
                    // 첫 클릭은 복구 선택을 알리고, 표시가 바뀐 버튼을 다시 눌러야 파일을 교체한다.
                    if (!_backupConfirmationPending)
                    {
                        if (continueLabel == null) return;
                        _backupConfirmationPending = true;
                        if (continueLabel != null) continueLabel.SetText("백업으로 이어하기");
                        return;
                    }
                    if (!HabitatSave.RestoreBackup())
                    {
                        if (continueLabel != null) continueLabel.SetText("복구 재시도");
                        GameSfxPlayer.Play(GameSfxCue.UiFail);
                        return;
                    }
                }
                _backupConfirmationPending = false;
                GameSfxPlayer.Play(GameSfxCue.UiClick);
                SceneManager.LoadScene(habitatScene);
                return;
            }
            int demoScene = DemoSceneIndex;
            if (demoScene >= 0)
            {
                if (!RunDemoSave.CanContinue()) return;
                GameSfxPlayer.Play(GameSfxCue.UiClick);
                SceneManager.LoadScene(demoScene);
                return;
            }
            if (!StageCheckpointStore.HasSave(Application.persistentDataPath))
                return;

            GameSfxPlayer.Play(GameSfxCue.UiClick);
            SceneManager.LoadScene(StageSceneName);
        }

        /// <summary>
        /// 별도 튜토리얼 전투(2026-11-23 확정, 2026-11-25 구성 결정). 던전 화면을 다시 쓰고 시연 저장은 읽거나 쓰지 않는다.
        /// </summary>
        public void StartTutorial()
        {
            int demoScene = DemoSceneIndex;
            if (demoScene < 0 || HabitatSceneIndex >= 0)
            {
                GameSfxPlayer.Play(GameSfxCue.UiFail);
                return;
            }
            GameSfxPlayer.Play(GameSfxCue.UiClick);
            Code.UI.Run.RunTutorialEntry.Load(demoScene);
        }

        public void OpenSettings()
        {
            _backupConfirmationPending = false;
            RefreshContinue();
            GameSfxPlayer.Play(GameSfxCue.UiClick);
            // 옛 설정 창은 타이틀 씬에 크기 0으로 놓여 보이지 않았다. 새 창이 있으면 그것을 연다(2026-11-12 사용자 결정).
            if (settings != null) settings.Open();
            else SettingsPanelView.Open();
        }

        public void QuitGame()
        {
            GameSfxPlayer.Play(GameSfxCue.UiClick);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

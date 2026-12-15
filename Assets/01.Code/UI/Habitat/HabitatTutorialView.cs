using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 왼쪽 아래 안내 카드. 지금 단계의 제목 · 설명을 보이고, 닫기는 컨트롤러에 맡긴다.
    /// 시간은 멈추지 않는다(2026-12-09 사용자 "본판 안 단계 카드").
    /// </summary>
    public sealed class HabitatTutorialView : MonoBehaviour
    {
        // 2026-12-09 사용자 승인 문구(9단계 안 + 10단계 손님 부르기), 11 · 12는 2026-12-10 사용자 승인.
        private static readonly string[] Titles =
        {
            "시설 놓기", "손님 만족", "시설 강화", "슬라임 들이기", "일꾼 옮기기", "전투 모험가", "모아 붙이기", "레벨 올리기", "진화", "손님 부르기", "장식", "용사 회차"
        };

        private static readonly string[] Bodies =
        {
            "굴을 누르고 설치에서 버섯밭이나 수정 광맥을 고른 뒤 밝은 칸에 놓으세요. 손님이 던전에 있는 동안 마력이 쌓입니다.",
            "손님은 시설을 4번 쓰면 만족하고 등급 점수를 줍니다. 등급이 오르면 손님이 더 들어옵니다.",
            "시설을 눌러 강화하면 쓸 수 있는 횟수가 늘어납니다.",
            "굴을 누르고 설치에서 슬라임을 고른 뒤 굴 안 칸을 누르세요. 가장 가까운 시설에 붙어 바로 일합니다.",
            "야영지나 시설 패널에서 옮기기를 누르고 굴 안 칸을 고르세요. 붙은 일꾼은 재생을 빨리합니다.",
            "일꾼이 있는 시설에는 활을 든 전투 모험가가 옵니다. 일꾼 힘 합이 더 크면 이깁니다.",
            "한 시설에 일꾼을 둘 이상 모으면 이기기 쉽습니다(최대 3명).",
            "야영지를 눌러 일꾼 레벨을 올리면 힘이 세집니다. 이기면 경험치도 쌓입니다.",
            "이긴 대결에 나선 일꾼은 1승씩 셉니다. 5승이면 진화해 크게 세집니다.",
            "마력이 남으면 야영지를 눌러 손님 부르기를 누르세요. 단계마다 손님이 10% 빨리 오고 한 명 더 머물 수 있습니다.",
            "마력이 남으면 굴을 누르고 설치의 장식 탭에서 촛불이나 모닥불을 골라 빈 칸에 놓으세요. 서로 다른 종류를 모으면 목표 조건이 채워집니다.",
            "용사를 이기면 다음 회차를 부를 수 있습니다. n회차 용사는 일꾼 있는 시설 n곳을 차례로 이겨야 합니다."
        };

        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private UiFrameButton closeButton;

        private int _shownStep = -1;

        private void OnEnable()
        {
            if (closeButton != null && controller != null) closeButton.Button.onClick.AddListener(controller.CloseTutorial);
        }

        private void OnDisable()
        {
            if (closeButton != null && controller != null) closeButton.Button.onClick.RemoveListener(controller.CloseTutorial);
        }

        private void Update()
        {
            HabitatWorldState state = controller.World.State;
            bool visible = HabitatTutorialRules.IsVisible(state);
            if (root.activeSelf != visible) root.SetActive(visible);
            if (!visible || state.TutorialStep == _shownStep) return;

            _shownStep = state.TutorialStep;
            title.SetText("안내 {0}/{1} · " + Titles[_shownStep], (float)(_shownStep + 1), (float)HabitatTutorialRules.StepCount);
            body.SetText(Bodies[_shownStep]);
        }
    }
}

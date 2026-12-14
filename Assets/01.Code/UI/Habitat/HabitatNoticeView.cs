using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 위 막대 아래 가운데에 몇 초 떴다 사라지는 한 줄 알림: 등급 오름 · 일꾼 진화(2026-12-09 사용자 "조용하게").
    /// 한꺼번에 둘이 오면 차례로 보인다.
    /// </summary>
    public sealed class HabitatNoticeView : MonoBehaviour
    {
        private const int MaxQueued = 4;

        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text text;
        [SerializeField] private float showSeconds = 3f;
        [SerializeField] private float fadeSeconds = 0.5f;

        private readonly Queue<string> _queue = new Queue<string>(MaxQueued);
        private int _seenVersion = -1;
        private int _knownGrade = -1;
        private int _knownCallLevel = -1;
        private float _left;
        private int _seenSaveFailure;
        private int _seenControllerNotice;
        private bool _shownLoadFailure;

        private void Start()
        {
            group.alpha = 0f;
        }

        private void Update()
        {
            HabitatWorld world = controller.World;
            if (controller.Director.SaveBlocked && !_shownLoadFailure)
            {
                _shownLoadFailure = true;
                Enqueue("저장을 읽지 못했습니다. 설정에서 타이틀로 돌아가 복구하세요");
            }
            if (controller.Director.SaveFailureVersion != _seenSaveFailure)
            {
                _seenSaveFailure = controller.Director.SaveFailureVersion;
                Enqueue("저장 실패 · 플레이는 유지됩니다. 설정에서 저장 재시도");
            }
            // 막힌 조작은 바로 보이게 줄 맨 앞으로 넣는다(R10).
            if (controller.NoticeVersion != _seenControllerNotice)
            {
                _seenControllerNotice = controller.NoticeVersion;
                _queue.Clear();
                _left = 0f;
                Enqueue(controller.Notice);
            }

            CollectNotices(world);
            // 목표를 마치면 한 번만 알린다. 알렸다는 표시는 판에 저장된다(F1 · 목표 사슬 6-3).
            while (HabitatChallengeRules.TakeGoalNotice(world.State, out int goal))
            {
                Enqueue(goal >= HabitatChallengeRules.GoalCount ? $"목표 {goal} 완료 · 용사를 물리쳤습니다 · 계속 운영할 수 있습니다"
                    : goal == HabitatChallengeRules.FinalStage ? $"목표 {goal} 완료 · 최종 도전 용사 열림"
                    : $"목표 {goal} 완료 · 도전 {goal}단계 열림");
                // 용사가 열릴 때 이길 조합을 한 줄 더 알린다. 맞는 종류는 설치 카드 글이 알린다(2026-12-14 사용자 "궁합 알리기" · "짧은 글").
                if (goal == HabitatChallengeRules.FinalStage) Enqueue(HeroHint(world.Settings));
            }

            if (_left <= 0f && _queue.Count > 0)
            {
                text.SetText(_queue.Dequeue());
                _left = showSeconds;
            }

            if (_left <= 0f) return;

            _left -= Time.unscaledDeltaTime;
            group.alpha = _left <= 0f ? 0f : Mathf.Clamp01(_left / fadeSeconds);
        }

        private void CollectNotices(HabitatWorld world)
        {
            // 같은 틀의 사건(용사 승리 등)을 그 결과인 등급 · 부르기 변화보다 먼저 알린다(2026-12-10 사용자 "알림 순서 바로잡기").
            if (world.EventsVersion != _seenVersion)
            {
                _seenVersion = world.EventsVersion;
                IReadOnlyList<HabitatEvent> events = world.Events;
                for (int i = 0; i < events.Count; i++)
                {
                    HabitatEvent e = events[i];
                    HabitatSettings settings = world.Settings;
                    switch (e.Kind)
                    {
                        case HabitatEventKind.Evolved:
                            Enqueue($"일꾼 {e.Value} 진화 · 힘이 크게 오릅니다");
                            break;
                        case HabitatEventKind.ChallengeWon:
                        {
                            int lap = world.State.Challenge.Lap;
                            string name = e.Value == HabitatChallengeRules.FinalStage ? HabitatNodeNames.ChallengeName(e.Value, lap) : $"도전 {e.Value}단계";
                            Enqueue($"{name} 승리 · 마력 +{HabitatChallengeRules.RewardMana(settings, e.Value, lap)} · 등급 +{HabitatChallengeRules.Points(settings, e.Value, lap)}점");
                            break;
                        }
                        case HabitatEventKind.ChallengeLost:
                        {
                            HabitatChallenge challenge = world.State.Challenge;
                            string name = e.Value == HabitatChallengeRules.FinalStage ? HabitatNodeNames.ChallengeName(e.Value, challenge.Lap) : $"도전 {e.Value}단계";
                            HabitatFacility lostAt = world.FindFacility(challenge.FacilityId);
                            // 용사 2회차부터는 몇 곳째 어느 시설이 힘 얼마로 졌는지 한 줄에 쓴다(2026-12-10 사용자 "한 줄에 모두").
                            // 대결 없이 진 회차(다음 시설로 갈 수 없음)는 결과 표시 없이 바로 귀환하므로 단계가 Showing이 아니다.
                            if (challenge.Lap > 1 && challenge.Cleared > 0 && challenge.Phase != HabitatChallengePhase.Showing)
                                Enqueue($"{name} 패배 · {challenge.Cleared}곳 이긴 뒤 다음 시설로 갈 수 없음");
                            else if (challenge.Lap > 1 && challenge.JudgedPower > 0 && lostAt != null)
                                Enqueue($"{name} 패배 · {challenge.Cleared + 1}곳째 {HabitatNodeNames.FacilityName(lostAt.Kind)} {challenge.JudgedPower} : {HabitatChallengeRules.Strength(settings, e.Value)} · 일꾼 하나 쉼");
                            else
                                Enqueue(challenge.JudgedPower > 0 ? $"{name} 패배 · 가장 약한 일꾼이 쉽니다" : $"{name} 패배 · 활동 일꾼 없음");
                            break;
                        }
                        case HabitatEventKind.ChallengeStepWon:
                        {
                            int lap = world.State.Challenge.Lap;
                            Enqueue($"{HabitatNodeNames.ChallengeName(HabitatChallengeRules.FinalStage, lap)} · {e.Value}/{lap}곳 승리 · 다음 시설로");
                            break;
                        }
                        case HabitatEventKind.ChallengeAborted:
                            Enqueue($"도전을 진행할 수 없어 마력 {e.Value}을 돌려받았습니다");
                            break;
                    }
                }
            }

            // 처음 본 등급은 알리지 않는다(이어하기로 들어온 판).
            int grade = world.Grade;
            if (_knownGrade < 0) _knownGrade = grade;
            if (grade > _knownGrade)
            {
                int previous = _knownGrade;
                _knownGrade = grade;
                Enqueue($"등급 {grade} · {HabitatGradeRules.Label(grade)} · 손님 최대 {world.GuestCap}명");
                // 그 사이 문턱을 넘은 장식 세트를 알린다(2026-12-14 사용자 "어디서 사는지까지", 케주얼 전환 14-1).
                for (int set = 1; set < HabitatDecorationRules.SetCount; set++)
                {
                    int setGrade = HabitatDecorationRules.SetGrade(world.Settings, set);
                    if (setGrade > previous && setGrade <= grade) Enqueue($"{HabitatNodeNames.DecorationSetName(set)} 장식 열림 · 설치 창 장식 탭");
                }
            }

            int callLevel = world.State.CallLevel;
            if (_knownCallLevel < 0) _knownCallLevel = callLevel;
            if (callLevel > _knownCallLevel)
            {
                _knownCallLevel = callLevel;
                Enqueue($"손님 부르기 {callLevel}단계 · 손님 최대 {world.GuestCap}명 · 빠르기 +{Mathf.RoundToInt(world.Settings.CallSpeedPerLevel * callLevel * 100f)}%");
            }
        }

        // "용사 힘 96 · 맞는 종류 진화 일꾼 3명이면 99".
        private static string HeroHint(HabitatSettings settings)
        {
            int hero = HabitatChallengeRules.Strength(settings, HabitatChallengeRules.FinalStage);
            int full = HabitatWorkerRules.FullTeamPower(settings, HabitatWorkerKind.Golem, HabitatFacilityKind.Ore);
            return $"{HabitatNodeNames.ChallengeName(HabitatChallengeRules.FinalStage)} 힘 {hero} · 맞는 종류 진화 일꾼 {settings.WorkersPerFacility}명이면 {full}";
        }

        private void Enqueue(string notice)
        {
            if (_queue.Count >= MaxQueued) _queue.Dequeue();
            _queue.Enqueue(notice);
        }
    }
}

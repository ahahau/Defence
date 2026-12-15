using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 위 막대 아래 가운데에 몇 초 떴다 사라지는 한 줄 알림: 등급 오름 · 일꾼 진화(2026-12-09 사용자 "조용하게").
    /// 한꺼번에 둘이 오면 차례로 보인다.
    /// 큰 일(등급 · 진화 · 도전 승패 · 목표 · 손님 부르기 · 장식 세트 열림)은 소식 일지에도 남기고, 목표 카드 아래 소식판에 최근 4줄을 보인다
    /// (2026-12-14 사용자 "가: 왼쪽 소식판" · "큰 일만" · "빌 때는 숨김", 케주얼 전환 15장).
    /// </summary>
    public sealed class HabitatNoticeView : MonoBehaviour
    {
        private const int MaxQueued = 4;

        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text text;
        [SerializeField] private float showSeconds = 3f;
        [SerializeField] private float fadeSeconds = 0.5f;
        [SerializeField, Tooltip("소식판. 일지가 비면 숨긴다.")] private GameObject newsRoot;
        [SerializeField, Tooltip("소식판 시간 글자. 위가 새 줄.")] private TMP_Text[] newsTimes;
        [SerializeField, Tooltip("소식판 글. newsTimes와 같은 순서.")] private TMP_Text[] newsLines;
        [SerializeField, Tooltip("위에서부터 줄 진하기. 오래된 줄일수록 흐리다.")] private float[] newsAlphas = { 1f, 0.85f, 0.65f, 0.45f };

        private readonly Queue<string> _queue = new Queue<string>(MaxQueued);
        private int _seenVersion = -1;
        private int _knownGrade = -1;
        private int _knownCallLevel = -1;
        private float _left;
        private int _seenSaveFailure;
        private int _seenControllerNotice;
        private bool _shownLoadFailure;
        private int _shownNews = -1;
        private readonly int[] _shownAges = { -1, -1, -1, -1 };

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
                // 알림 칸(560)에 들게 짧게 쓴다(2026-12-14 사용자 "문장 줄이기", 목업 habitat-text-fit-audit-20261214).
                Enqueue("저장을 읽지 못했습니다 · 설정에서 타이틀로 가 복구하세요");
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
                if (goal >= HabitatChallengeRules.GoalCount)
                    Announce($"목표 {goal} 완료 · 용사를 물리쳤습니다 · 계속 운영합니다", $"목표 {goal} 완료 · 용사를 물리쳤습니다");
                else
                    Announce(goal == HabitatChallengeRules.FinalStage ? $"목표 {goal} 완료 · 최종 도전 용사 열림" : $"목표 {goal} 완료 · 도전 {goal}단계 열림");
                // 용사가 열릴 때 이길 조합을 한 줄 더 알린다. 맞는 종류는 설치 카드 글이 알린다(2026-12-14 사용자 "궁합 알리기" · "짧은 글").
                if (goal == HabitatChallengeRules.FinalStage) Announce(HeroHint(world.Settings));
                // 다음 목표의 행동 조건을 한 줄 더 알린다(2026-12-15 사용자 "알림 한 줄 더"). 띠에는 긴 글(가장 긴 460 / 560), 소식판에는 짧은 글(316 / 420).
                if (goal < HabitatChallengeRules.GoalCount && HabitatChallengeRules.GoalAction(goal + 1) != HabitatGoalAction.None)
                    Announce($"다음 목표 · {NextActions(goal + 1, false)}", $"다음 · {NextActions(goal + 1, true)}");
            }

            // 큰 사건은 잠깐 알리고, 과거 시각을 나열하는 상시 소식판은 표시하지 않는다.
            if (newsRoot != null && newsRoot.activeSelf) newsRoot.SetActive(false);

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
                            Announce($"일꾼 {e.Value} 진화 · 힘이 크게 오릅니다");
                            break;
                        case HabitatEventKind.OwnerLevelUp:
                            Announce($"주인 레벨 {e.Value} · 일꾼 최대 레벨 {HabitatOwnerRules.WorkerCap(settings, e.Value)}");
                            break;
                        case HabitatEventKind.ChallengeWon:
                        {
                            int lap = world.State.Challenge.Lap;
                            string name = e.Value == HabitatChallengeRules.FinalStage ? HabitatNodeNames.ChallengeName(e.Value, lap) : $"도전 {e.Value}단계";
                            int reward = HabitatChallengeRules.RewardMana(settings, e.Value, lap);
                            Announce($"{name} 승리 · 마력 +{HabitatNumberText.Group(reward)} · 등급 +{HabitatNumberText.Group(HabitatChallengeRules.Points(settings, e.Value, lap))}점", $"{name} 승리 · 마력 +{HabitatNumberText.Group(reward)}");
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
                                Announce($"{name} 패배 · {challenge.Cleared}곳 이긴 뒤 다음 시설로 갈 수 없음", $"{name} 패배 · {challenge.Cleared}곳 이긴 뒤 멈춤");
                            else if (challenge.Lap > 1 && challenge.JudgedPower > 0 && lostAt != null)
                                {
                                string place = $"{name} 패배 · {challenge.Cleared + 1}곳째 {HabitatNodeNames.FacilityName(lostAt.Kind)}";
                                Announce($"{place} {challenge.JudgedPower} : {HabitatChallengeRules.Strength(settings, e.Value)} · 일꾼 하나 쉼", place);
                            }
                            else
                                Announce(challenge.JudgedPower > 0 ? $"{name} 패배 · 가장 약한 일꾼이 쉽니다" : $"{name} 패배 · 활동 일꾼 없음");
                            break;
                        }
                        case HabitatEventKind.ChallengeStepWon:
                        {
                            int lap = world.State.Challenge.Lap;
                            Announce($"{HabitatNodeNames.ChallengeName(HabitatChallengeRules.FinalStage, lap)} · {e.Value}/{lap}곳 승리 · 다음 시설로");
                            break;
                        }
                        case HabitatEventKind.RegularArrived:
                        {
                            // 단골은 가운데 알림 없이 소식판에만 남긴다(2026-12-14 사용자 "나: 들어올 때 한 번 + 소식판").
                            HabitatGuest regular = FindGuest(world, e.Value);
                            if (regular != null) controller.AddNews($"단골 {regular.RegularName} · {regular.RegularVisits}번째 방문");
                            break;
                        }
                        case HabitatEventKind.ChallengeAborted:
                            Enqueue($"도전을 진행할 수 없어 마력 {HabitatNumberText.Group(e.Value)}을 돌려받았습니다");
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
                Announce($"등급 {grade} · {HabitatGradeRules.Label(grade)} · 손님 최대 {world.GuestCap}명", $"등급 {grade} · {HabitatGradeRules.Label(grade)}");
                // 그 사이 문턱을 넘은 장식 세트를 알린다(2026-12-14 사용자 "어디서 사는지까지", 케주얼 전환 14-1).
                for (int set = 1; set < HabitatDecorationRules.SetCount; set++)
                {
                    int setGrade = HabitatDecorationRules.SetGrade(world.Settings, set);
                    if (setGrade > previous && setGrade <= grade) Announce($"{HabitatNodeNames.DecorationSetName(set)} 장식 열림 · 설치 창 장식 탭");
                }
            }

            int callLevel = world.State.CallLevel;
            if (_knownCallLevel < 0) _knownCallLevel = callLevel;
            if (callLevel > _knownCallLevel)
            {
                _knownCallLevel = callLevel;
                Announce($"손님 부르기 {callLevel}단계 · 손님 최대 {world.GuestCap}명 · 빠르기 +{Mathf.RoundToInt(world.Settings.CallSpeedPerLevel * callLevel * 100f)}%", $"손님 부르기 {callLevel}단계");
            }
        }

        // "용사 힘 96 · 맞는 종류 진화 일꾼 3명이면 99".
        // 목표 n의 행동 조건을 "장식 5종 모으기 · 손님 부르기 8단계"처럼 쓴다. 짧은 글은 소식판(폭 420)용이다.
        private static string NextActions(int goal, bool brief)
        {
            string first = ActionText(HabitatChallengeRules.GoalAction(goal), HabitatChallengeRules.GoalActionNeed(goal), brief);
            HabitatGoalAction extra = HabitatChallengeRules.GoalExtraAction(goal);
            return extra == HabitatGoalAction.None ? first : $"{first} · {ActionText(extra, HabitatChallengeRules.GoalExtraActionNeed(goal), brief)}";
        }

        private static string ActionText(HabitatGoalAction action, int need, bool brief) => action switch
        {
            HabitatGoalAction.DecorationKinds => brief ? $"장식 {need}종" : $"장식 {need}종 모으기",
            HabitatGoalAction.CallLevel => brief ? $"부르기 {need}단계" : $"손님 부르기 {need}단계",
            HabitatGoalAction.Upgrades => brief ? $"강화 {need}번" : $"시설 강화 {need}번",
            HabitatGoalAction.RegularReturns => brief ? $"재방문 {need}번" : $"단골 재방문 {need}번",
            _ => string.Empty
        };

        private static string HeroHint(HabitatSettings settings)
        {
            int hero = HabitatChallengeRules.Strength(settings, HabitatChallengeRules.FinalStage);
            int full = HabitatWorkerRules.FullTeamPower(settings, HabitatWorkerKind.Golem, HabitatFacilityKind.Ore);
            return $"{HabitatNodeNames.ChallengeName(HabitatChallengeRules.FinalStage)} 힘 {hero} · 맞는 종류 진화 일꾼 {settings.WorkersPerFacility}명이면 {full}";
        }

        // 한 줄 알림으로 띄우고 소식 일지에도 남긴다. 소식판 글 칸(420)에 안 드는 알림은 앞부분만 남긴다
        // (2026-12-14 사용자 "560 폭 + 일지용 짧은 글", 목업 habitat-news-log-fit-ingame-20261214).
        private void Announce(string notice, string news = null)
        {
            Enqueue(notice);
            controller.AddNews(news ?? notice);
        }

        private static HabitatGuest FindGuest(HabitatWorld world, int id)
        {
            List<HabitatGuest> guests = world.State.Guests;
            for (int i = 0; i < guests.Count; i++)
            {
                if (guests[i].Id == id) return guests[i];
            }
            return null;
        }

        // 글은 일지가 바뀔 때만 다시 쓴다. 위가 새 줄이다.
        // 시간은 지난 판 시간("방금" · "n분 전" · "n시간 전", 2026-12-14 사용자 "지난 시간")이라 단위가 바뀔 때마다 고친다.
        private void SyncNews(HabitatWorldState state)
        {
            if (newsRoot == null) return;
            List<HabitatNewsLine> news = state.News;
            int count = news != null ? news.Count : 0;
            if (state.NewsAdded != _shownNews)
            {
                _shownNews = state.NewsAdded;
                if (newsRoot.activeSelf != count > 0) newsRoot.SetActive(count > 0);
                for (int row = 0; row < newsLines.Length; row++)
                {
                    bool filled = row < count;
                    float alpha = filled && row < newsAlphas.Length ? newsAlphas[row] : 1f;
                    newsLines[row].SetText(filled ? news[count - 1 - row].Text : string.Empty);
                    newsTimes[row].alpha = alpha;
                    newsLines[row].alpha = alpha;
                    if (row < _shownAges.Length) _shownAges[row] = -1;
                }
            }

            for (int row = 0; row < newsTimes.Length && row < _shownAges.Length; row++)
            {
                int age = row < count ? AgeBucket(state.Time - news[count - 1 - row].Time) : -2;
                if (age == _shownAges[row]) continue;
                _shownAges[row] = age;
                if (age == -2) newsTimes[row].SetText(string.Empty);
                else if (age == 0) newsTimes[row].SetText("방금");
                else if (age < HourBucket) newsTimes[row].SetText("{0}분 전", age);
                else newsTimes[row].SetText("{0}시간 전", age - HourBucket);
            }
        }

        private const int HourBucket = 1000;

        // 0은 1분 안, 1 ~ 59는 분, HourBucket + n은 n시간.
        private static int AgeBucket(double seconds)
        {
            if (seconds < 60d) return 0;
            if (seconds < 3600d) return (int)(seconds / 60d);
            return HourBucket + (int)(seconds / 3600d);
        }

        private void Enqueue(string notice)
        {
            if (_queue.Count >= MaxQueued) _queue.Dequeue();
            _queue.Enqueue(notice);
        }
    }
}

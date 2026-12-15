using System.Collections.Generic;
using Code.Audio;
using Code.Habitat;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 채집 던전의 소리 · 음악을 고른다(2026-12-15 사용자 "에셋 적용" → 우선 1, Docs/Design/DungeonHabitatSoundList.md).
    /// 판 사건(진화 · 도전 승패)과 등급 · 목표 변화를 소리로, 용사 도전 중인지를 음악으로 바꾼다.
    /// 우선 2의 중간 승리 · 단골 · 도전 멈춤도 낸다(같은 날 "네, 넣어 줘"). 자주 나는 손님 만족 · 대결 소리는 넣지 않는다(묶음 규칙 미정). 화면 상태 없이 HabitatPlayController가 매 프레임 부른다.
    /// </summary>
    public sealed class HabitatSoundCues
    {
        private HabitatWorld _world;
        private int _seenVersion;
        private int _grade;
        private int _goals;
        private bool _heroMusic;
        private bool _musicStarted;

        /// <summary>명령 결과에 맞는 소리. 되면 okCue, 마력 · 자리 때문에 막히면 막힘 소리, 대상이 없으면 소리 없음.</summary>
        public static void Command(HabitatCommandResult result, GameSfxCue okCue)
        {
            if (result == HabitatCommandResult.Ok) GameSfxPlayer.Play(okCue);
            else if (result != HabitatCommandResult.NotFound) GameSfxPlayer.Play(GameSfxCue.UiFail);
        }

        public void Tick(HabitatWorld world)
        {
            if (world == null) return;

            // 판이 바뀌면(새 판 · 불러오기) 지금 값을 기준으로 다시 잡아 첫 프레임에 소리가 몰리지 않게 한다.
            if (!ReferenceEquals(world, _world))
            {
                _world = world;
                _seenVersion = world.EventsVersion;
                _grade = world.Grade;
                _goals = world.State.GoalsDone;
            }

            if (world.EventsVersion != _seenVersion)
            {
                _seenVersion = world.EventsVersion;
                PlayEvents(world.Events);
            }

            int grade = world.Grade;
            if (grade > _grade) GameSfxPlayer.Play(GameSfxCue.GradeUp);
            _grade = grade;

            int goals = world.State.GoalsDone;
            if (goals > _goals) GameSfxPlayer.Play(GameSfxCue.GoalDone);
            _goals = goals;

            HabitatChallenge challenge = world.State.Challenge;
            bool hero = challenge != null && challenge.IsActive && challenge.Stage == HabitatChallengeRules.FinalStage;
            if (!_musicStarted || hero != _heroMusic)
            {
                _musicStarted = true;
                _heroMusic = hero;
                GameMusicPlayer.Play(hero ? MusicCue.Boss : MusicCue.Management);
            }
        }

        private static void PlayEvents(IReadOnlyList<HabitatEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                switch (events[i].Kind)
                {
                    case HabitatEventKind.Evolved:
                        GameSfxPlayer.Play(GameSfxCue.Evolve);
                        break;
                    case HabitatEventKind.ChallengeWon:
                        GameSfxPlayer.Play(GameSfxCue.ChallengeWon);
                        break;
                    case HabitatEventKind.ChallengeLost:
                        GameSfxPlayer.Play(GameSfxCue.ChallengeLost);
                        break;
                    case HabitatEventKind.ChallengeStepWon:
                        GameSfxPlayer.Play(GameSfxCue.ChallengeStepWon);
                        break;
                    case HabitatEventKind.RegularArrived:
                        GameSfxPlayer.Play(GameSfxCue.RegularArrived);
                        break;
                    case HabitatEventKind.ChallengeAborted:
                        GameSfxPlayer.Play(GameSfxCue.UiFail);
                        break;
                }
            }
        }
    }
}

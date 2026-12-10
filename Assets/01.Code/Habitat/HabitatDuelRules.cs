using System;
using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>
    /// 전투 모험가와 일꾼의 대결 계산(K8). 상태를 바꾸지 않는다.
    /// 그 시설에서 일하는(쉬지 않는) 일꾼 힘 합 대 모험가 힘, 큰 쪽이 이기고 같으면 동전 던지기다.
    /// 힘이 같은 일꾼 중 쉬는 일꾼 · 1승을 세는 일꾼은 식별자가 작은 쪽이다(기술 기본값).
    /// </summary>
    public static class HabitatDuelRules
    {
        /// <summary>
        /// 힘 = 기본(10) + 초반 등급까지 초반 값 × 등급 + 그 뒤 3 × 등급, 상한 64(K8-7 · P4 · F2).
        /// 초반 늦추기는 2026-12-09 사용자 "초반 모험가 힘 늦추기".
        /// </summary>
        public static int GuestStrength(HabitatSettings settings, int grade)
        {
            int early = Math.Min(grade, Math.Max(0, settings.FightEarlyGrades));
            int strength = settings.FightBaseStrength + settings.FightEarlyStrengthPerGrade * early + settings.FightStrengthPerGrade * (grade - early);
            return Math.Min(strength, settings.FightStrengthCap);
        }

        /// <summary>체력 = 힘 × 2(K8-7).</summary>
        public static int GuestMaxHealth(HabitatSettings settings, int strength) => strength * settings.FightHealthPerStrength;

        /// <summary>남은 체력이 이 값 이하면 떠난다: 최대의 1/3, 올림(K8-9).</summary>
        public static int LeaveHealth(HabitatSettings settings, int maxHealth)
        {
            int divisor = settings.LeaveHealthDivisor < 1 ? 1 : settings.LeaveHealthDivisor;
            return (maxHealth + divisor - 1) / divisor;
        }

        /// <summary>시설에서 일하는 일꾼 힘 합(시설 궁합 반영). 0이면 싸울 일꾼이 없다.</summary>
        public static int FacilityPower(HabitatSettings settings, IReadOnlyList<HabitatWorker> workers, HabitatFacility facility)
        {
            int power = 0;
            for (int i = 0; i < workers.Count; i++)
            {
                HabitatWorker worker = workers[i];
                if (worker.FacilityId == facility.Id && HabitatWorkerRules.IsWorking(worker)) power += HabitatWorkerRules.Strength(settings, worker, facility.Kind);
            }

            return power;
        }

        /// <summary>일꾼이 이기는가. 힘이 같으면 coin(0 ~ 1)이 0.5보다 작을 때 일꾼이 이긴다(K8-6).</summary>
        public static bool WorkersWin(int workerPower, int guestStrength, double coin) =>
            workerPower > guestStrength || (workerPower == guestStrength && coin < 0.5);

        /// <summary>싸운 일꾼 중 가장 약한 일꾼(진 뒤 쉰다, K8-8). 없으면 null. 같은 힘이면 먼저 들인 일꾼.</summary>
        public static HabitatWorker Weakest(HabitatSettings settings, IReadOnlyList<HabitatWorker> workers, HabitatFacility facility)
        {
            HabitatWorker best = null;
            int bestStrength = 0;
            for (int i = 0; i < workers.Count; i++)
            {
                HabitatWorker worker = workers[i];
                if (worker.FacilityId != facility.Id || !HabitatWorkerRules.IsWorking(worker)) continue;

                int strength = HabitatWorkerRules.Strength(settings, worker, facility.Kind);
                if (best != null && strength >= bestStrength) continue;

                best = worker;
                bestStrength = strength;
            }

            return best;
        }
    }
}

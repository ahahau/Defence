using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Code.Run
{
    /// <summary>
    /// 던전 FTL 시연의 영구 강화 프로필(2026-11-25 사용자 결정 "부하 체력 + 시작 금화", "A 정산 창에서").
    /// 시연 체크포인트·경영 판·함정 캠페인 저장과 따로 둔다.
    /// </summary>
    [Serializable]
    internal sealed class RunDemoMetaProfile
    {
        public int Version = RunDemoMeta.Version;
        public int Points;
        public int HealthLevel;
        public int GoldLevel;
        // 이미 적립한 런 식별자(최근 것만). 정산을 다시 열거나 재시작해도 한 번만 적립한다.
        public List<string> SettledRuns = new();
    }

    /// <summary>영구 강화 값과 프로필 읽기·쓰기. 상태 없이 파일만 다룬다.</summary>
    internal static class RunDemoMeta
    {
        internal const int Version = 1;
        private const string FileName = "defence-dungeon-meta-v1.json";
        private const int KeptRuns = 20;

        // 값은 제안 값이다. 어려움 48판(모두 치료 정책) 부하 체력 +4는 27 → 45, 시작 금화 +30은 27 → 35였다.
        // 기획안의 심장 +2·금화 +5는 승패를 바꾸지 못해 넣지 않았다(2026-11-25).
        internal const int HealthPerLevel = 2;
        internal const int MaxHealthLevel = 2;
        internal const int GoldPerLevel = 10;
        internal const int MaxGoldLevel = 3;
        // 첫 단계는 15다(2026-11-25 사용자 결정 "첫 단계 15점"). 공병전 패배 런은 보통 13~15점이라 25면 첫 강화도 못 샀다.
        private static readonly int[] Prices = { 15, 50, 75 };

        internal static int PriceOf(int level) => level >= 0 && level < Prices.Length ? Prices[level] : int.MaxValue;

        internal static int MinionHealthBonus(RunDemoMetaProfile profile) => Math.Clamp(profile.HealthLevel, 0, MaxHealthLevel) * HealthPerLevel;

        internal static int StartGoldBonus(RunDemoMetaProfile profile) => Math.Clamp(profile.GoldLevel, 0, MaxGoldLevel) * GoldPerLevel;

        internal static bool CanBuyHealth(RunDemoMetaProfile profile) => profile.HealthLevel < MaxHealthLevel && profile.Points >= PriceOf(profile.HealthLevel);

        internal static bool CanBuyGold(RunDemoMetaProfile profile) => profile.GoldLevel < MaxGoldLevel && profile.Points >= PriceOf(profile.GoldLevel);

        /// <summary>한 단계를 사고 저장한다. 저장에 실패하면 프로필을 되돌리고 false.</summary>
        internal static bool TryBuy(RunDemoMetaProfile profile, bool health)
        {
            if (health ? !CanBuyHealth(profile) : !CanBuyGold(profile)) return false;
            int price = PriceOf(health ? profile.HealthLevel : profile.GoldLevel);
            profile.Points -= price;
            if (health) profile.HealthLevel++;
            else profile.GoldLevel++;
            if (Save(profile)) return true;
            profile.Points += price;
            if (health) profile.HealthLevel--;
            else profile.GoldLevel--;
            return false;
        }

        /// <summary>런의 정산 포인트를 한 번만 적립한다. 이미 적립했으면 그대로 두고 true.</summary>
        internal static bool Settle(RunDemoMetaProfile profile, string runId, int points)
        {
            if (string.IsNullOrEmpty(runId) || profile.SettledRuns.Contains(runId)) return true;
            profile.Points += Math.Max(0, points);
            profile.SettledRuns.Add(runId);
            if (profile.SettledRuns.Count > KeptRuns) profile.SettledRuns.RemoveRange(0, profile.SettledRuns.Count - KeptRuns);
            if (Save(profile)) return true;
            profile.Points -= Math.Max(0, points);
            profile.SettledRuns.Remove(runId);
            return false;
        }

        /// <summary>프로필을 읽는다. 없거나 읽을 수 없으면 빈 프로필(손상 파일은 그대로 둔다).</summary>
        internal static RunDemoMetaProfile Load()
        {
            string path = Path.Combine(Application.persistentDataPath, FileName);
            RunDemoMetaProfile profile = Read(path) ?? Read(path + ".bak");
            return profile ?? new RunDemoMetaProfile();
        }

        private static RunDemoMetaProfile Read(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                RunDemoMetaProfile value = JsonUtility.FromJson<RunDemoMetaProfile>(File.ReadAllText(path));
                if (value == null || value.Version != Version || value.Points < 0
                    || value.HealthLevel is < 0 or > MaxHealthLevel || value.GoldLevel is < 0 or > MaxGoldLevel) return null;
                value.SettledRuns ??= new List<string>();
                return value;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return null;
            }
        }

        private static bool Save(RunDemoMetaProfile profile)
        {
            string path = Path.Combine(Application.persistentDataPath, FileName);
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(temp, JsonUtility.ToJson(profile));
                if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
                else File.Move(temp, path);
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"영구 강화 프로필을 저장하지 못했습니다. {error.Message}");
                return false;
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    Debug.LogWarning($"영구 강화 임시 파일을 정리하지 못했습니다. {error.Message}");
                }
            }
        }
    }
}

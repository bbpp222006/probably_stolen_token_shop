using System;
using UnityEngine;

namespace TokenShop
{
    /// <summary>
    /// Persists v0.3 Relay telemetry and Q? repeat-customer "hooked" stacks.
    /// Does NOT store any virtual Token balance (v0.3 uses 100% physical media & Storage Arrays).
    /// </summary>
    public static class TokenRelayState
    {
        private const string RepeatStacksKey = "relay_repeat_stacks";
        private const string RepeatDaysLeftKey = "relay_repeat_days_left";

        private const string LastNightAccTokensKey = "last_night_acc_tokens";
        private const string LastNightRigTokensKey = "last_night_rig_tokens";
        private const string LastNightOverflowLostKey = "last_night_overflow_lost";
        private const string LastNightBannedAccKey = "last_night_banned_acc";

        public const int MAX_REPEAT_STACKS = 3;
        public const int REPEAT_DURATION_DAYS = 3;
        public const int REPEAT_BONUS_PER_STACK_PCT = 15;

        public static int GetRepeatStacks()
        {
            if (PlayerStore.Instance == null) return 0;
            int days = ModHelper.GetModDataInt(TokenConfig.ModId, RepeatDaysLeftKey, 0);
            if (days <= 0) return 0;
            return Mathf.Clamp(ModHelper.GetModDataInt(TokenConfig.ModId, RepeatStacksKey, 0), 0, MAX_REPEAT_STACKS);
        }

        public static int GetRepeatDaysLeft()
        {
            if (PlayerStore.Instance == null) return 0;
            int stacks = ModHelper.GetModDataInt(TokenConfig.ModId, RepeatStacksKey, 0);
            if (stacks <= 0) return 0;
            return Math.Max(0, ModHelper.GetModDataInt(TokenConfig.ModId, RepeatDaysLeftKey, 0));
        }

        public static int GetRepeatBonusPercent()
        {
            return GetRepeatStacks() * REPEAT_BONUS_PER_STACK_PCT;
        }

        public static double GetRepeatMultiplier()
        {
            return 1.0 + GetRepeatBonusPercent() / 100.0;
        }

        /// <summary>
        /// Called when player successfully sells Token media containing Q? tokens.
        /// Single sale with Q? >= 100 adds +2 stacks; Q? >= 20 or Q? ratio >= 5% adds +1 stack.
        /// Caps at 3 stacks and refreshes duration to 3 days.
        /// </summary>
        public static int OnSoldContrabandQx(int qxAmount, int totalAmount)
        {
            if (PlayerStore.Instance == null || qxAmount <= 0 || totalAmount <= 0)
            {
                return 0;
            }
            double ratio = (double)qxAmount / totalAmount;
            int delta = 0;
            if (qxAmount >= 100)
            {
                delta = 2;
            }
            else if (qxAmount >= 20 || ratio >= 0.05)
            {
                delta = 1;
            }
            if (delta <= 0) return 0;

            int nextStacks = Mathf.Clamp(GetRepeatStacks() + delta, 1, MAX_REPEAT_STACKS);
            ModHelper.SetModDataInt(TokenConfig.ModId, RepeatStacksKey, nextStacks);
            ModHelper.SetModDataInt(TokenConfig.ModId, RepeatDaysLeftKey, REPEAT_DURATION_DAYS);
            return nextStacks;
        }

        public static void OnNightDecayRepeatBuff()
        {
            if (PlayerStore.Instance == null) return;
            int days = GetRepeatDaysLeft();
            if (days <= 0) return;
            int nextDays = days - 1;
            if (nextDays <= 0)
            {
                ModHelper.SetModDataInt(TokenConfig.ModId, RepeatStacksKey, 0);
                ModHelper.SetModDataInt(TokenConfig.ModId, RepeatDaysLeftKey, 0);
            }
            else
            {
                ModHelper.SetModDataInt(TokenConfig.ModId, RepeatDaysLeftKey, nextDays);
            }
        }

        public static void BeginNightTracking()
        {
            if (PlayerStore.Instance == null) return;
            ModHelper.SetModDataInt(TokenConfig.ModId, LastNightAccTokensKey, 0);
            ModHelper.SetModDataInt(TokenConfig.ModId, LastNightRigTokensKey, 0);
            ModHelper.SetModDataInt(TokenConfig.ModId, LastNightOverflowLostKey, 0);
            ModHelper.SetModDataInt(TokenConfig.ModId, LastNightBannedAccKey, 0);
        }

        public static void RecordAccountProduction(int stored, int lost)
        {
            if (PlayerStore.Instance == null) return;
            if (stored > 0)
            {
                int cur = ModHelper.GetModDataInt(TokenConfig.ModId, LastNightAccTokensKey, 0);
                ModHelper.SetModDataInt(TokenConfig.ModId, LastNightAccTokensKey, cur + stored);
            }
            if (lost > 0)
            {
                int curLost = ModHelper.GetModDataInt(TokenConfig.ModId, LastNightOverflowLostKey, 0);
                ModHelper.SetModDataInt(TokenConfig.ModId, LastNightOverflowLostKey, curLost + lost);
            }
        }

        public static void RecordRigProduction(int stored, int lost)
        {
            if (PlayerStore.Instance == null) return;
            if (stored > 0)
            {
                int cur = ModHelper.GetModDataInt(TokenConfig.ModId, LastNightRigTokensKey, 0);
                ModHelper.SetModDataInt(TokenConfig.ModId, LastNightRigTokensKey, cur + stored);
            }
            if (lost > 0)
            {
                int curLost = ModHelper.GetModDataInt(TokenConfig.ModId, LastNightOverflowLostKey, 0);
                ModHelper.SetModDataInt(TokenConfig.ModId, LastNightOverflowLostKey, curLost + lost);
            }
        }

        public static void RecordAccountBanned()
        {
            if (PlayerStore.Instance == null) return;
            int cur = ModHelper.GetModDataInt(TokenConfig.ModId, LastNightBannedAccKey, 0);
            ModHelper.SetModDataInt(TokenConfig.ModId, LastNightBannedAccKey, cur + 1);
        }

        public static int GetLastNightAccountTokens() =>
            PlayerStore.Instance == null ? 0 : Math.Max(0, ModHelper.GetModDataInt(TokenConfig.ModId, LastNightAccTokensKey, 0));

        public static int GetLastNightRigTokens() =>
            PlayerStore.Instance == null ? 0 : Math.Max(0, ModHelper.GetModDataInt(TokenConfig.ModId, LastNightRigTokensKey, 0));

        public static int GetLastNightOverflowLost() =>
            PlayerStore.Instance == null ? 0 : Math.Max(0, ModHelper.GetModDataInt(TokenConfig.ModId, LastNightOverflowLostKey, 0));

        public static int GetLastNightBannedAccounts() =>
            PlayerStore.Instance == null ? 0 : Math.Max(0, ModHelper.GetModDataInt(TokenConfig.ModId, LastNightBannedAccKey, 0));
    }
}

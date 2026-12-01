using System.Collections.Generic;

namespace TokenShop
{
    public static class TokenRelayConsoleUI
    {
        private const string ConsoleWindowId = "token_shop.relay_console";

        private struct RelaySnapshot
        {
            public int arrayCount;
            public TokenBundle arrayPool;
            public int arrayTotalCap;

            public int looseDiskCount;
            public int flashChipCount;
            public TokenBundle looseMediaTokens;

            public int lastNightAcc;
            public int lastNightRig;
            public int lastNightLost;
            public int lastNightBanned;

            public int repeatStacks;
            public int repeatDays;

            public int enabledAccounts;
            public int pausedAccounts;
            public int expiredAccounts;
            public int bannedAccounts;
            public int riskyAccounts;
            public int maxBanRisk;
            public int projectedAccTonight;

            public int runningRigs;
            public int offlineRigs;
            public int projectedRigTonight;
        }

        public static void OpenConsole()
        {
            if (CustomUIManager.Instance == null || PlayerStore.Instance == null) return;

            CustomUIWindow window = null;

            void Refresh(string feedback = null)
            {
                if (window == null || !window.IsAlive) return;
                RelaySnapshot snap = CaptureSnapshot();
                int projectedTotal = snap.projectedAccTonight + snap.projectedRigTonight;

                window.Get("array_line")?.SetText(TokenConfig.Loc(
                    "ui_console_arrays_v3",
                    "Storage Arrays ({0}): {1} / {2} Tokens  |  True Val: {3}",
                    snap.arrayCount,
                    snap.arrayPool.Total,
                    snap.arrayTotalCap,
                    TokenQuality.ComputeTrueTokenValue(snap.arrayPool)
                ));
                window.Get("bands_line")?.SetText(TokenConfig.Loc(
                    "ui_console_bands_v3",
                    "Array Stock: {0}",
                    TokenQuality.FormatCompactBreakdown(snap.arrayPool)
                ));
                window.Get("loose_line")?.SetText(TokenConfig.Loc(
                    "ui_console_loose_v3",
                    "Loose Media: {0} Disk(s), {1} Flash Chip(s) ({2} Tokens total)",
                    snap.looseDiskCount,
                    snap.flashChipCount,
                    snap.looseMediaTokens.Total
                ));

                string lastNight = TokenConfig.Loc(
                    "ui_console_last_night_v3",
                    "Last Night: +{0} Stored (Acc: +{1} | Rig: +{2})",
                    snap.lastNightAcc + snap.lastNightRig,
                    snap.lastNightAcc,
                    snap.lastNightRig
                );
                if (snap.lastNightLost > 0)
                {
                    lastNight += TokenConfig.Loc("ui_console_last_lost", " | Lost(Full): {0}", snap.lastNightLost);
                }
                if (snap.lastNightBanned > 0)
                {
                    lastNight += TokenConfig.Loc("ui_console_last_night_banned", " | Banned: {0}", snap.lastNightBanned);
                }
                window.Get("last_night_line")?.SetText(lastNight);

                if (snap.repeatStacks > 0)
                {
                    int bonus = snap.repeatStacks * TokenRelayState.REPEAT_BONUS_PER_STACK_PCT;
                    window.Get("repeat_line")?.SetText(TokenConfig.Loc(
                        "ui_console_repeat_on",
                        "Q? Repeat Hooked Buff: {0}/3 stacks ({1}d left) -> Buyer Spawn +{2}%, Budget +{2}%",
                        snap.repeatStacks,
                        snap.repeatDays,
                        bonus
                    ));
                }
                else
                {
                    window.Get("repeat_line")?.SetText(TokenConfig.Loc(
                        "ui_console_repeat_off",
                        "Q? Repeat Hooked Buff: Inactive (0/3)"
                    ));
                }

                window.Get("accounts_line")?.SetText(TokenConfig.Loc(
                    "ui_console_accounts_v3",
                    "Accounts (2x2): {0} ON / {1} OFF / {2} Exp / {3} Ban -> Tonight: +{4}",
                    snap.enabledAccounts,
                    snap.pausedAccounts,
                    snap.expiredAccounts,
                    snap.bannedAccounts,
                    snap.projectedAccTonight
                ));

                if (snap.riskyAccounts > 0)
                {
                    window.Get("risk_line")?.SetText(TokenConfig.Loc(
                        "ui_console_ban_risk",
                        "Ban Risk Tonight: {0} enabled account(s) at risk (Max: {1}%)",
                        snap.riskyAccounts,
                        snap.maxBanRisk
                    ));
                }
                else
                {
                    window.Get("risk_line")?.SetText(TokenConfig.Loc(
                        "ui_console_ban_safe",
                        "Ban Risk Tonight: All enabled accounts safe (0%)"
                    ));
                }

                window.Get("rigs_line")?.SetText(TokenConfig.Loc(
                    "ui_console_rigs_v3",
                    "Compute Rigs: {0} Ready / {1} Idle(No Pwr/Target) -> Tonight: +{2}",
                    snap.runningRigs,
                    snap.offlineRigs,
                    snap.projectedRigTonight
                ));
                window.Get("tonight_line")?.SetText(TokenConfig.Loc(
                    "ui_console_tonight",
                    "Projected Tonight Total: +{0} Tokens",
                    projectedTotal
                ));

                if (!string.IsNullOrEmpty(feedback))
                {
                    window.Get("console_status")?.SetText(feedback);
                }
            }

            CustomUIBuilder builder = CustomUIManager.Window(
                    ConsoleWindowId,
                    TokenConfig.Loc("ui_console_title", "Token Relay Operations Console"),
                    CustomUIManager.LAYER_PAPER
                )
                .SetSize(575f, 435f)
                .Center()
                .SetDraggable(true)
                .SetCloseOnEscape(true)
                .AddLabel("", id: "array_line")
                .AddLabel("", id: "bands_line")
                .AddLabel("", id: "loose_line")
                .AddSeparator()
                .AddLabel("", id: "last_night_line")
                .AddLabel("", id: "repeat_line")
                .AddSeparator()
                .AddLabel("", id: "accounts_line")
                .AddLabel("", id: "risk_line")
                .AddLabel("", id: "rigs_line")
                .AddLabel("", id: "tonight_line")
                .AddSpace(8f)
                .BeginRow(6f)
                    .AddFlexibleSpace()
                    .AddButton(TokenConfig.Loc("ui_console_btn_refresh", "Refresh"), () => Refresh(TokenConfig.Loc("ui_console_msg_refreshed", "Status refreshed.")))
                    .AddButton(TokenConfig.Loc("ui_cfg_btn_close", "Close"), () => CustomUIManager.Instance.CloseWindow(ConsoleWindowId))
                .End()
                .AddSeparator()
                .AddLabel(TokenConfig.Loc("ui_console_ready_v3", "All Tokens live physically in Storage Arrays & Media. Open an Array to blend and write exact Q4/Q3/Q?/Q2/Q1 mixes."), id: "console_status");

            window = builder.Show();
            Refresh();
        }

        public static void Close()
        {
            if (CustomUIManager.Instance != null)
            {
                CustomUIManager.Instance.CloseWindow(ConsoleWindowId);
            }
        }

        private static RelaySnapshot CaptureSnapshot()
        {
            RelaySnapshot snap = new RelaySnapshot
            {
                lastNightAcc = TokenRelayState.GetLastNightAccountTokens(),
                lastNightRig = TokenRelayState.GetLastNightRigTokens(),
                lastNightLost = TokenRelayState.GetLastNightOverflowLost(),
                lastNightBanned = TokenRelayState.GetLastNightBannedAccounts(),
                repeatStacks = TokenRelayState.GetRepeatStacks(),
                repeatDays = TokenRelayState.GetRepeatDaysLeft()
            };

            if (PlayerStore.Instance == null) return snap;

            HashSet<GameItem> slottedDisks = new HashSet<GameItem>();
            HashSet<GameItem> seen = new HashSet<GameItem>();
            List<GameItem> allOwned = new List<GameItem>();

            foreach (GameItem item in PlayerStore.Instance.FindAllItem())
            {
                if (item == null || !seen.Add(item) || !GeneralHelper.IsItemOwned(item)) continue;
                allOwned.Add(item);
                if (TokenStorageArrayHelper.IsStorageArray(item))
                {
                    snap.arrayCount++;
                    snap.arrayPool = snap.arrayPool + TokenStorageArrayHelper.GetTotalPool(item);
                    snap.arrayTotalCap += TokenStorageArrayHelper.GetTotalCapacity(item);
                    foreach (GameItem d in TokenStorageArrayHelper.GetSlottedDisks(item))
                    {
                        slottedDisks.Add(d);
                    }
                }
            }

            foreach (GameItem item in allOwned)
            {
                if (TokenAccountHelper.IsAccount(item))
                {
                    if (TokenAccountHelper.IsBanned(item))
                    {
                        snap.bannedAccounts++;
                    }
                    else if (!TokenAccountHelper.IsValid(item))
                    {
                        snap.expiredAccounts++;
                    }
                    else if (TokenAccountHelper.IsEnabled(item))
                    {
                        snap.enabledAccounts++;
                        snap.projectedAccTonight += TokenAccountHelper.GetSpec(item).nightlyYield.Total;
                        int risk = TokenAccountHelper.GetBanChanceTonight(item);
                        if (risk > 0)
                        {
                            snap.riskyAccounts++;
                            if (risk > snap.maxBanRisk) snap.maxBanRisk = risk;
                        }
                    }
                    else
                    {
                        snap.pausedAccounts++;
                    }
                }
                else if (TokenComputeRigHelper.IsComputeRig(item))
                {
                    if (TokenComputeRigHelper.CanRunTonight(item))
                    {
                        snap.runningRigs++;
                        snap.projectedRigTonight += TokenComputeRigHelper.ComputeNightlyBundle(item).Total;
                    }
                    else
                    {
                        snap.offlineRigs++;
                    }
                }
                else if (TokenMediaHelper.IsTokenMedia(item) && !slottedDisks.Contains(item))
                {
                    if (TokenMediaHelper.IsFlashChip(item))
                    {
                        if (!TokenMediaHelper.IsEmpty(item)) snap.flashChipCount++;
                    }
                    else
                    {
                        snap.looseDiskCount++;
                    }
                    snap.looseMediaTokens = snap.looseMediaTokens + TokenMediaHelper.GetBundle(item);
                }
            }

            return snap;
        }
    }
}

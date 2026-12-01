using System;
using System.Collections.Generic;
using UnityEngine;

namespace TokenShop
{
    public sealed class TokenAccountSpec
    {
        public string typeId;
        public string spriteKey;
        public string locNameKey;
        public string fallbackName;
        public string locLogoHintKey;
        public string fallbackLogoHint;
        public TokenBundle nightlyYield;
        public int defaultDays;
        public int minDays;
        public int maxDays;
        public double marketCoef;
        public int heatGain;
        public int baseBanPercent;
        public int unlockDay;
        public int minScalperHeat;
        public int maxScalperHeat;
        public bool isContraband;
        public bool isHighTier;
    }

    public static class TokenAccountHelper
    {
        public const string TOKEN_ACCOUNT_TAG = "TOKEN_ACCOUNT_TAG";
        public const string TOKEN_ACC_TYPE_STRING = "TOKEN_ACC_TYPE_STRING";
        public const string TOKEN_ACC_DAYS_LEFT_INT = "TOKEN_ACC_DAYS_LEFT_INT";
        public const string TOKEN_ACC_DAYS_MAX_INT = "TOKEN_ACC_DAYS_MAX_INT";
        public const string TOKEN_ACC_TOTAL_PRODUCED_INT = "TOKEN_ACC_TOTAL_PRODUCED_INT";
        public const string TOKEN_ACC_BANNED_BOOL = "TOKEN_ACC_BANNED_BOOL";
        public const string TOKEN_ACC_ENABLED_BOOL = "TOKEN_ACC_ENABLED_BOOL";
        public const string TOKEN_ACC_PENDING_HEAT_INT = "TOKEN_ACC_PENDING_HEAT_INT";

        public const string TYPE_BLACK = "black";
        public const string TYPE_BLUE = "blue";
        public const string TYPE_BLACKPINK = "blackpink";
        public const string TYPE_RAINBOW = "rainbow";
        public const string TYPE_WHITE = "white";
        public const string TYPE_ORANGE = "orange";

        public const string SPRITE_EXPIRED = "token_account_expired";
        public const string SPRITE_BANNED = "token_account_banned";
        public const string SPRITE_PAUSED_OVERLAY = "token_paused_overlay";

        private static readonly Dictionary<string, TokenAccountSpec> Specs = new Dictionary<string, TokenAccountSpec>
        {
            {
                TYPE_BLACK, new TokenAccountSpec
                {
                    typeId = TYPE_BLACK,
                    spriteKey = "token_acc_black",
                    locNameKey = "acc_type_black",
                    fallbackName = "Black Account",
                    locLogoHintKey = "acc_logo_black",
                    fallbackLogoHint = "Black Bot (Open-Source)",
                    nightlyYield = new TokenBundle(q1: 40, q2: 40, q3: 0, qx: 0, q4: 0),
                    defaultDays = 5, minDays = 4, maxDays = 6,
                    marketCoef = 0.70,
                    heatGain = 0, baseBanPercent = 0,
                    unlockDay = 1,
                    minScalperHeat = 15, maxScalperHeat = 45,
                    isContraband = false, isHighTier = false
                }
            },
            {
                TYPE_BLUE, new TokenAccountSpec
                {
                    typeId = TYPE_BLUE,
                    spriteKey = "token_acc_blue",
                    locNameKey = "acc_type_blue",
                    fallbackName = "Blue Account",
                    locLogoHintKey = "acc_logo_blue",
                    fallbackLogoHint = "Blue Fish",
                    nightlyYield = new TokenBundle(q1: 0, q2: 60, q3: 50, qx: 0, q4: 0),
                    defaultDays = 6, minDays = 5, maxDays = 7,
                    marketCoef = 0.70,
                    heatGain = 0, baseBanPercent = 0,
                    unlockDay = 3,
                    minScalperHeat = 15, maxScalperHeat = 45,
                    isContraband = false, isHighTier = false
                }
            },
            {
                TYPE_BLACKPINK, new TokenAccountSpec
                {
                    typeId = TYPE_BLACKPINK,
                    spriteKey = "token_acc_blackpink",
                    locNameKey = "acc_type_blackpink",
                    fallbackName = "Blackpink Account",
                    locLogoHintKey = "acc_logo_blackpink",
                    fallbackLogoHint = "Pink Heart & Fangs (Uncensored)",
                    nightlyYield = new TokenBundle(q1: 0, q2: 0, q3: 0, qx: 130, q4: 0),
                    defaultDays = 6, minDays = 5, maxDays = 8,
                    marketCoef = 0.62,
                    heatGain = 20, baseBanPercent = 0,
                    unlockDay = 5,
                    minScalperHeat = 30, maxScalperHeat = 70,
                    isContraband = true, isHighTier = false
                }
            },
            {
                TYPE_RAINBOW, new TokenAccountSpec
                {
                    typeId = TYPE_RAINBOW,
                    spriteKey = "token_acc_rainbow",
                    locNameKey = "acc_type_rainbow",
                    fallbackName = "Rainbow Account",
                    locLogoHintKey = "acc_logo_rainbow",
                    fallbackLogoHint = "Rainbow Cat",
                    nightlyYield = new TokenBundle(q1: 0, q2: 0, q3: 105, qx: 0, q4: 35),
                    defaultDays = 9, minDays = 7, maxDays = 11,
                    marketCoef = 0.67,
                    heatGain = 14, baseBanPercent = 0,
                    unlockDay = 6,
                    minScalperHeat = 25, maxScalperHeat = 60,
                    isContraband = false, isHighTier = true
                }
            },
            {
                TYPE_WHITE, new TokenAccountSpec
                {
                    typeId = TYPE_WHITE,
                    spriteKey = "token_acc_white",
                    locNameKey = "acc_type_white",
                    fallbackName = "White Account",
                    locLogoHintKey = "acc_logo_white",
                    fallbackLogoHint = "White Dragon Tail",
                    nightlyYield = new TokenBundle(q1: 0, q2: 0, q3: 56, qx: 0, q4: 104),
                    defaultDays = 6, minDays = 5, maxDays = 8,
                    marketCoef = 0.65,
                    heatGain = 26, baseBanPercent = 0,
                    unlockDay = 8,
                    minScalperHeat = 35, maxScalperHeat = 75,
                    isContraband = false, isHighTier = true
                }
            },
            {
                TYPE_ORANGE, new TokenAccountSpec
                {
                    typeId = TYPE_ORANGE,
                    spriteKey = "token_acc_orange",
                    locNameKey = "acc_type_orange",
                    fallbackName = "Orange Account",
                    locLogoHintKey = "acc_logo_orange",
                    fallbackLogoHint = "Book & Orange Blossom",
                    nightlyYield = new TokenBundle(q1: 0, q2: 0, q3: 0, qx: 0, q4: 180),
                    defaultDays = 5, minDays = 4, maxDays = 6,
                    marketCoef = 0.58,
                    heatGain = 36, baseBanPercent = 10,
                    unlockDay = 12,
                    minScalperHeat = 45, maxScalperHeat = 85,
                    isContraband = false, isHighTier = true
                }
            }
        };

        public static readonly string[] AllTypeIds = new[]
        {
            TYPE_BLACK, TYPE_BLUE, TYPE_BLACKPINK, TYPE_RAINBOW, TYPE_WHITE, TYPE_ORANGE
        };

        public static TokenAccountSpec GetSpec(string typeId)
        {
            if (!string.IsNullOrEmpty(typeId) && Specs.TryGetValue(typeId, out TokenAccountSpec spec))
            {
                return spec;
            }
            return Specs[TYPE_BLACK];
        }

        public static bool IsAccount(GameItem item) => item != null && item.IsTag(TOKEN_ACCOUNT_TAG);

        public static TokenAccountSpec GetSpec(GameItem item)
        {
            if (!IsAccount(item)) return Specs[TYPE_BLACK];
            string id = item.GetTagReadonly(TOKEN_ACC_TYPE_STRING).GetString();
            return GetSpec(id);
        }

        public static int GetDaysLeft(GameItem item) =>
            IsAccount(item) ? Math.Max(0, item.GetTagReadonly(TOKEN_ACC_DAYS_LEFT_INT).GetInt()) : 0;

        public static int GetMaxDays(GameItem item)
        {
            if (!IsAccount(item)) return 0;
            int max = item.GetTagReadonly(TOKEN_ACC_DAYS_MAX_INT).GetInt();
            return Math.Max(max, GetDaysLeft(item));
        }

        public static int GetTotalProduced(GameItem item) =>
            IsAccount(item) ? Math.Max(0, item.GetTagReadonly(TOKEN_ACC_TOTAL_PRODUCED_INT).GetInt()) : 0;

        public static bool IsBanned(GameItem item) =>
            IsAccount(item) && item.GetTagReadonly(TOKEN_ACC_BANNED_BOOL).GetBool();

        public static bool IsExpired(GameItem item) =>
            IsAccount(item) && !IsBanned(item) && GetDaysLeft(item) <= 0;

        public static bool IsValid(GameItem item) =>
            IsAccount(item) && !IsBanned(item) && GetDaysLeft(item) > 0;

        public static bool IsEnabled(GameItem item) =>
            IsValid(item) && item.GetTagReadonly(TOKEN_ACC_ENABLED_BOOL).GetBool();

        public static bool IsHighTierAccount(GameItem item) => IsValid(item) && GetSpec(item).isHighTier;

        public static int GetStolenHeat(GameItem item)
        {
            if (item == null || !StolenHelper.IsStolenItem(item)) return 0;
            return Math.Max(0, StolenHelper.GetFoundChance(item));
        }

        public static int ComputeBanChancePercent(TokenAccountSpec spec, int preSleepHeat)
        {
            if (spec == null) return 0;
            int safeHeat = Math.Max(0, preSleepHeat);
            if (spec.baseBanPercent <= 0 && safeHeat <= 0) return 0;
            float mult = Mathf.Clamp(TokenConfig.AccountBanRiskMultiplier, 0.05f, 2.0f);
            int raw = spec.baseBanPercent + (int)Math.Round(safeHeat * (double)mult);
            return Mathf.Clamp(raw, 0, 95);
        }

        public static int GetBanChanceTonight(GameItem item)
        {
            if (!IsEnabled(item)) return 0;
            return ComputeBanChancePercent(GetSpec(item), GetStolenHeat(item));
        }

        public static GameItem CreateAccount(string typeId = TYPE_BLACK, int? customDays = null, int stolenHeat = 0, bool enabled = true)
        {
            TokenAccountSpec spec = GetSpec(typeId);
            int days = Math.Max(0, customDays ?? spec.defaultDays);

            GameItem item = ItemDirectory.CreateEmptyItem(TokenConfig.ItemIdTokenAccount);
            item.EnableTag(TOKEN_ACCOUNT_TAG);
            item.EnableTag("CONFIGURE_TAG");

            item.ModifyTag(TOKEN_ACC_TYPE_STRING, s => s.Enable().SetString(spec.typeId));
            item.ModifyTag(TOKEN_ACC_DAYS_LEFT_INT, s => s.Enable().SetInt(days));
            item.ModifyTag(TOKEN_ACC_DAYS_MAX_INT, s => s.Enable().SetInt(Math.Max(1, days)));
            item.ModifyTag(TOKEN_ACC_TOTAL_PRODUCED_INT, s => s.Enable().SetInt(0));
            item.ModifyTag(TOKEN_ACC_BANNED_BOOL, s => s.Enable().SetBool(false));
            item.ModifyTag(TOKEN_ACC_ENABLED_BOOL, s => s.Enable().SetBool(enabled));
            item.ModifyTag(TOKEN_ACC_PENDING_HEAT_INT, s => s.Enable().SetInt(-1));

            if (stolenHeat > 0)
            {
                StolenHelper.SetHeat(item, Mathf.Clamp(stolenHeat, 1, 100));
            }

            AudioHelper.InitPlasticCard(item);
            BindAccountLogic(item);
            RefreshAccountState(item);

            item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, new Action<GameItem>(OnAccountLoaded));
            return item;
        }

        public static GameItem SpawnAccount(string typeId, int? customDays = null, int stolenHeat = 0, bool enabled = true)
        {
            GameItem item = ModHelper.SpawnItem(TokenConfig.ItemIdTokenAccount);
            if (item != null)
            {
                ConfigureAccount(item, typeId, customDays, stolenHeat, enabled);
            }
            return item;
        }

        public static GameItem SpawnRandomAccount(int? forcedDay = null, bool applyScalperHeat = false)
        {
            int day = forcedDay ?? (StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 1);
            List<TokenAccountSpec> eligible = new List<TokenAccountSpec>();
            foreach (string id in AllTypeIds)
            {
                TokenAccountSpec s = Specs[id];
                if (day >= s.unlockDay)
                {
                    eligible.Add(s);
                }
            }
            if (eligible.Count == 0) eligible.Add(Specs[TYPE_BLACK]);

            int idx = RNG.GetRandomIntExculsive(0, eligible.Count);
            TokenAccountSpec chosen = eligible[Mathf.Clamp(idx, 0, eligible.Count - 1)];
            int days = RNG.GetRandomInt(chosen.minDays, chosen.maxDays);
            int heat = 0;
            if (applyScalperHeat && RNG.Roll(TokenConfig.ScalperStolenAccountChance))
            {
                heat = RNG.GetRandomInt(chosen.minScalperHeat, chosen.maxScalperHeat);
            }
            return SpawnAccount(chosen.typeId, days, heat, enabled: true);
        }

        public static void ConfigureAccount(GameItem item, string typeId, int? customDays = null, int stolenHeat = 0, bool enabled = true)
        {
            if (!IsAccount(item)) return;
            TokenAccountSpec spec = GetSpec(typeId);
            int days = Math.Max(0, customDays ?? spec.defaultDays);

            item.ModifyTag(TOKEN_ACC_TYPE_STRING, s => s.Enable().SetString(spec.typeId));
            item.ModifyTag(TOKEN_ACC_DAYS_LEFT_INT, s => s.Enable().SetInt(days));
            item.ModifyTag(TOKEN_ACC_DAYS_MAX_INT, s => s.Enable().SetInt(Math.Max(1, days)));
            item.ModifyTag(TOKEN_ACC_BANNED_BOOL, s => s.Enable().SetBool(false));
            item.ModifyTag(TOKEN_ACC_ENABLED_BOOL, s => s.Enable().SetBool(enabled));
            item.ModifyTag(TOKEN_ACC_PENDING_HEAT_INT, s => s.Enable().SetInt(-1));

            if (stolenHeat > 0)
            {
                StolenHelper.SetHeat(item, Mathf.Clamp(stolenHeat, 1, 100));
            }
            else
            {
                StolenHelper.RemoveStolenStatus(item);
            }

            RefreshAccountState(item);
        }

        public static void ToggleAccount(GameItem item)
        {
            if (!IsValid(item)) return;
            bool next = !IsEnabled(item);
            item.ModifyTag(TOKEN_ACC_ENABLED_BOOL, s => s.Enable().SetBool(next));
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.Play3("click_vintage");
            }
            RefreshAccountState(item);
        }

        public static void BanAccount(GameItem item)
        {
            if (!IsAccount(item)) return;
            item.ModifyTag(TOKEN_ACC_BANNED_BOOL, s => s.Enable().SetBool(true));
            item.ModifyTag(TOKEN_ACC_ENABLED_BOOL, s => s.Enable().SetBool(false));
            item.ModifyTag(TOKEN_ACC_PENDING_HEAT_INT, s => s.Enable().SetInt(-1));
            RefreshAccountState(item);
        }

        /// <summary>
        /// Upper-Level Broker chain penalty: immediately adds +heatDelta (capped at 100) to ALL owned active/disabled accounts
        /// (including Blue and Black accounts!).
        /// </summary>
        public static int AddHeatToAllOwnedAccounts(int heatDelta)
        {
            if (PlayerStore.Instance == null || heatDelta <= 0) return 0;
            int affected = 0;
            HashSet<GameItem> seen = new HashSet<GameItem>();
            foreach (GameItem item in PlayerStore.Instance.FindAllItem())
            {
                if (item == null || !seen.Add(item) || !GeneralHelper.IsItemOwned(item)) continue;
                if (!IsValid(item)) continue;

                int nextHeat = Mathf.Clamp(GetStolenHeat(item) + heatDelta, 1, 100);
                StolenHelper.SetHeat(item, nextHeat);
                RefreshAccountState(item);
                affected++;
            }
            return affected;
        }

        private static void OnAccountLoaded(GameItem item)
        {
            if (item == null) return;
            item.EnableTag(TOKEN_ACCOUNT_TAG);
            item.EnableTag("CONFIGURE_TAG");
            if (string.IsNullOrEmpty(item.GetTagReadonly(TOKEN_ACC_TYPE_STRING).GetString()))
            {
                item.ModifyTag(TOKEN_ACC_TYPE_STRING, s => s.Enable().SetString(TYPE_BLACK));
                item.ModifyTag(TOKEN_ACC_ENABLED_BOOL, s => s.Enable().SetBool(true));
            }
            BindAccountLogic(item);
            RefreshAccountState(item);
        }

        private static void BindAccountLogic(GameItem item)
        {
            // Right-click -> Toggle: switch Enabled / Disabled
            item.mayToggleSlotItemFunc = (self, _, __) => GeneralHelper.IsItemOwned(self) && IsValid(self);
            item.canToggleSlotItemFunc = (self, _, __) => GeneralHelper.IsItemOwned(self) && IsValid(self);
            item.onToggleSlotItemFunc = (self, _, __) => ToggleAccount(self);

            // Right-click -> Configure: open Relay Overview Console
            item.onConfigureSlotItemFunc = (self, _, __) =>
            {
                if (GeneralHelper.IsItemEffectivelyOwned(self))
                {
                    TokenRelayConsoleUI.OpenConsole();
                }
            };

            // Dimmed pause badge when disabled so the player can still see which of the 6 accounts it is
            item.getItemSpriteModifierForItemFunc = self =>
            {
                if (IsValid(self) && !IsEnabled(self))
                {
                    Sprite overlay = TokenConfig.GetModSprite(SPRITE_PAUSED_OVERLAY);
                    if (overlay != null)
                    {
                        return new List<ItemSpriteModifier>
                        {
                            new ItemSpriteModifier(overlay, Vector2.zero, 0, isFlipped: false, 10, haveMask: false, Color.white)
                        };
                    }
                }
                return null;
            };

            // Snapshot PreSleepHeat BEFORE PlayerStore runs StolenHelper.UpdateStolenItem
            item.onCycleEndEarlySlotItemFunc = (curItem, _, __) =>
            {
                if (!GeneralHelper.IsItemOwned(curItem) || !IsValid(curItem))
                {
                    curItem.ModifyTag(TOKEN_ACC_PENDING_HEAT_INT, s => s.Enable().SetInt(-1));
                    return;
                }
                int preSleepHeat = GetStolenHeat(curItem);
                curItem.ModifyTag(TOKEN_ACC_PENDING_HEAT_INT, s => s.Enable().SetInt(preSleepHeat));
            };

            // Nightly execution: Enabled -> BanCheck -> Produce to Storage Arrays -> Days-1 -> HeatDecay+Gain
            //                    Disabled -> No production, No ban check, Days unchanged -> HeatDecay (-18)
            item.onCycleEndSlotItemFunc = (curItem, _, __) =>
            {
                if (!GeneralHelper.IsItemOwned(curItem) || !IsValid(curItem))
                {
                    return;
                }

                TokenAccountSpec spec = GetSpec(curItem);
                int preSleepHeat = curItem.GetTagReadonly(TOKEN_ACC_PENDING_HEAT_INT).GetInt();
                if (preSleepHeat < 0)
                {
                    preSleepHeat = GetStolenHeat(curItem);
                }
                curItem.ModifyTag(TOKEN_ACC_PENDING_HEAT_INT, s => s.Enable().SetInt(-1));

                bool enabled = IsEnabled(curItem);
                if (!enabled)
                {
                    // Disabled: exact -18 natural heat decay, days left unchanged
                    int cooledHeat = Math.Max(0, preSleepHeat - 18);
                    ApplyHeatExact(curItem, cooledHeat);
                    RefreshAccountState(curItem);
                    return;
                }

                // Enabled: Ban roll using PreSleepHeat
                int banChance = ComputeBanChancePercent(spec, preSleepHeat);
                if (banChance > 0 && RNG.Roll(banChance))
                {
                    BanAccount(curItem);
                    TokenRelayState.RecordAccountBanned();
                    return;
                }

                // Survived: Deposit nightly TokenBundle into player's Token Storage Arrays (same-rack priority)
                TokenBundle yield = spec.nightlyYield;
                TokenBundle stored = TokenStorageArrayHelper.DepositFromAccount(curItem, yield);
                int lost = yield.Total - stored.Total;
                TokenRelayState.RecordAccountProduction(stored.Total, lost);

                if (stored.Total > 0)
                {
                    int nextTotal = GetTotalProduced(curItem) + stored.Total;
                    curItem.ModifyTag(TOKEN_ACC_TOTAL_PRODUCED_INT, s => s.Enable().SetInt(nextTotal));
                }

                // Decrement remaining nights
                int nextDays = Math.Max(0, GetDaysLeft(curItem) - 1);
                curItem.ModifyTag(TOKEN_ACC_DAYS_LEFT_INT, s => s.Enable().SetInt(nextDays));

                // Next-day heat: Clamp(Max(0, PreSleepHeat - 18) + HeatGain, 0, 100)
                int nextHeat = Mathf.Clamp(Math.Max(0, preSleepHeat - 18) + spec.heatGain, 0, 100);
                ApplyHeatExact(curItem, nextHeat);

                RefreshAccountState(curItem);
            };
        }

        private static void ApplyHeatExact(GameItem item, int heat)
        {
            if (heat > 0)
            {
                StolenHelper.SetHeat(item, Mathf.Clamp(heat, 1, 100));
            }
            else
            {
                StolenHelper.RemoveStolenStatus(item);
            }
        }

        public static void RefreshAccountState(GameItem item)
        {
            if (!IsAccount(item)) return;

            TokenAccountSpec spec = GetSpec(item);
            int daysLeft = GetDaysLeft(item);
            bool banned = IsBanned(item);
            bool enabled = IsEnabled(item);
            string typeName = TokenConfig.Loc(spec.locNameKey, spec.fallbackName);

            string spriteKey = banned ? SPRITE_BANNED : (daysLeft > 0 ? spec.spriteKey : SPRITE_EXPIRED);
            item.SetSpriteAndShapeFromMod(TokenConfig.ModId, spriteKey);
            Ensure2x2Shape(item);

            item.flavorText = TokenConfig.Loc(
                "item_token_account_flavor",
                "2x2 relay subscription credential ({0}). Right-click Toggle to enable/pause and manage stolen heat.",
                TokenConfig.Loc(spec.locLogoHintKey, spec.fallbackLogoHint)
            );

            if (banned)
            {
                item.RemoveGameItemType(TokenConfig.ItemTypeToken);
                item.SetGameItemType(TypeHelper.JUNK);
                ContrabandHelper.RemoveContrabandStatus(item);
                item.name = TokenConfig.Loc("item_token_account_banned_name", "{0} (Banned)", typeName);
                item.shortDescription = TokenConfig.Loc("item_token_account_banned_desc", "Upstream permanently suspended this account. No longer generates Tokens and has no trade value.");
                item.unitValue = 5L;
            }
            else if (daysLeft > 0)
            {
                item.SetGameItemType(TokenConfig.ItemTypeToken);
                item.RemoveGameItemType(TypeHelper.JUNK);
                if (spec.isContraband)
                {
                    ContrabandHelper.InitContrabandItem(item, 2);
                }
                else
                {
                    ContrabandHelper.RemoveContrabandStatus(item);
                }

                string stateTag = enabled
                    ? TokenConfig.Loc("acc_state_on", "ON")
                    : TokenConfig.Loc("acc_state_off", "OFF");
                item.name = TokenConfig.Loc("item_token_account_v3_name", "{0} [{1}] ({2}d)", typeName, stateTag, daysLeft);
                item.shortDescription = TokenConfig.Loc(
                    "item_token_account_v3_desc",
                    "2x2 subscription account ({0}). Nightly yield when ON: {1} ({2}) into your Token Storage Array. Valid: {3} night(s).",
                    TokenConfig.Loc(spec.locLogoHintKey, spec.fallbackLogoHint),
                    spec.nightlyYield.Total,
                    FormatYieldRatio(spec.nightlyYield),
                    daysLeft
                );

                double oneNightVal = (TokenQuality.MULT_Q1 * spec.nightlyYield.q1
                                    + TokenQuality.MULT_Q2 * spec.nightlyYield.q2
                                    + TokenQuality.MULT_Q3 * (spec.nightlyYield.q3 + spec.nightlyYield.qx)
                                    + TokenQuality.MULT_Q4 * spec.nightlyYield.q4) * TokenConfig.TokenUnitPrice;
                double remainingFullVal = oneNightVal * daysLeft;
                item.unitValue = Math.Max(15L, (long)Math.Round(remainingFullVal * spec.marketCoef));
            }
            else
            {
                item.RemoveGameItemType(TokenConfig.ItemTypeToken);
                item.SetGameItemType(TypeHelper.JUNK);
                ContrabandHelper.RemoveContrabandStatus(item);
                item.name = TokenConfig.Loc("item_token_account_expired_name", "{0} (Expired)", typeName);
                item.shortDescription = TokenConfig.Loc("item_token_account_expired_desc", "Subscription expired. No longer generates Tokens.");
                item.unitValue = 5L;
            }

            item.Validate();
        }

        public static void AppendTooltip(RichTextBuilder builder, GameItem item)
        {
            if (!IsAccount(item)) return;

            TokenAccountSpec spec = GetSpec(item);
            int daysLeft = GetDaysLeft(item);
            int maxDays = GetMaxDays(item);
            int totalProduced = GetTotalProduced(item);
            bool banned = IsBanned(item);
            bool enabled = IsEnabled(item);

            if (banned)
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_acc_banned", "Status: BANNED — Suspended due to risk check. No longer produces Tokens."),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightRed
                );
            }
            else if (daysLeft > 0)
            {
                builder.AddLine(
                    enabled
                        ? TokenConfig.Loc("tooltip_acc_status_on", "Status: ENABLED | Nightly Yield: +{0} ({1})", spec.nightlyYield.Total, FormatYieldRatio(spec.nightlyYield))
                        : TokenConfig.Loc("tooltip_acc_status_off", "Status: PAUSED (Cooling -18 heat/night, days preserved)"),
                    ignoreEmpty: true,
                    enabled ? RenderHandler.ColorPalette.LightGreen : RenderHandler.ColorPalette.LightOrange
                );

                builder.AddLine(
                    TokenConfig.Loc("tooltip_acc_days_v3", "Remaining Validity: {0} / {1} nights | Heat Gain when ON: +{2}/night", daysLeft, maxDays, spec.heatGain),
                    ignoreEmpty: true,
                    daysLeft <= 1 ? RenderHandler.ColorPalette.LightOrange : RenderHandler.ColorPalette.LightCyan
                );

                int heat = GetStolenHeat(item);
                int banChance = ComputeBanChancePercent(spec, heat);
                if (enabled)
                {
                    RenderHandler.ColorPalette riskColor = banChance >= 35
                        ? RenderHandler.ColorPalette.LightRed
                        : (banChance > 0 ? RenderHandler.ColorPalette.LightOrange : RenderHandler.ColorPalette.LightGreen);
                    builder.AddLine(
                        TokenConfig.Loc("tooltip_acc_ban_risk_v3", "Ban Risk Tonight: {0}% (Base {1}% + Heat {2})", banChance, spec.baseBanPercent, heat),
                        ignoreEmpty: true,
                        riskColor
                    );
                }
                else
                {
                    builder.AddLine(
                        TokenConfig.Loc("tooltip_acc_ban_paused", "Ban Risk Tonight: 0% (Paused | Current Heat: {0}, Base: {1}%)", heat, spec.baseBanPercent),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightCyan
                    );
                }
            }
            else
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_acc_expired", "Status: EXPIRED — No longer produces Tokens."),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightRed
                );
            }

            if (totalProduced > 0)
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_acc_produced", "Lifetime Produced: {0} Tokens", totalProduced),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightTurquoise
                );
            }

            if (GeneralHelper.IsItemOwned(item) && daysLeft > 0 && !banned)
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_acc_hint_v3", "Right-click Toggle to Enable/Pause. Output auto-routes into your Token Storage Arrays (same rack first)."),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.Gray
                );
            }
        }

        private static string FormatYieldRatio(TokenBundle y)
        {
            List<string> parts = new List<string>();
            if (y.q4 > 0) parts.Add($"{y.q4} Q4");
            if (y.q3 > 0) parts.Add($"{y.q3} Q3");
            if (y.qx > 0) parts.Add($"{y.qx} Q?");
            if (y.q2 > 0) parts.Add($"{y.q2} Q2");
            if (y.q1 > 0) parts.Add($"{y.q1} Q1");
            return string.Join(" + ", parts);
        }

        private static void Ensure2x2Shape(GameItem item)
        {
            if (item.shape == null || item.shape.width != 2 || item.shape.height != 2)
            {
                item.SetShape(new GridShapeBuilder(2, 2).SetDataFill(1).Build());
            }
        }
    }
}

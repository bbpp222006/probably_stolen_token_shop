using System;
using UnityEngine;

namespace TokenShop
{
    public enum TokenMediaKind
    {
        None = 0,
        FlashChip = 1,      // 1x1 read-only one-time chip
        StandardDisk = 2,   // 1x2 rewritable 800 cap
        EnterpriseDisk = 3  // 2x2 rewritable 3200 cap, LUXURY_ITEM
    }

    public static class TokenMediaHelper
    {
        public const string TOKEN_MEDIA_TAG = "TOKEN_MEDIA_TAG";
        public const string TOKEN_MEDIA_KIND_INT = "TOKEN_MEDIA_KIND_INT";
        public const string TOKEN_MEDIA_CAP_INT = "TOKEN_MEDIA_CAP_INT";
        public const string TOKEN_MEDIA_BASE_PRICE_INT = "TOKEN_MEDIA_BASE_PRICE_INT";
        public const string TOKEN_MEDIA_Q1_INT = "TOKEN_MEDIA_Q1_INT";
        public const string TOKEN_MEDIA_Q2_INT = "TOKEN_MEDIA_Q2_INT";
        public const string TOKEN_MEDIA_Q3_INT = "TOKEN_MEDIA_Q3_INT";
        public const string TOKEN_MEDIA_QX_INT = "TOKEN_MEDIA_QX_INT";
        public const string TOKEN_MEDIA_Q4_INT = "TOKEN_MEDIA_Q4_INT";
        public const string TOKEN_MEDIA_LABEL_GRADE_INT = "TOKEN_MEDIA_LABEL_GRADE_INT";
        public const string TOKEN_MEDIA_CUSTOM_LABEL_BOOL = "TOKEN_MEDIA_CUSTOM_LABEL_BOOL";
        public const string TOKEN_MEDIA_ANALYZED_BOOL = "TOKEN_MEDIA_ANALYZED_BOOL";

        public const int STD_CAPACITY = 800;
        public const int STD_BASE_PRICE = 25;
        public const int ENT_CAPACITY = 3200;
        public const int ENT_BASE_PRICE = 120;
        public const int FLASH_EMPTY_VALUE = 5;

        private static readonly int[] FlashCapacities = new[] { 80, 120, 160, 200, 320, 480 };

        private const string TransferWindowId = "token_shop.media_transfer";
        private const string LabelWindowId = "token_shop.media_labeler";

        public static bool IsTokenMedia(GameItem item)
        {
            return item != null && item.IsTag(TOKEN_MEDIA_TAG);
        }

        public static TokenMediaKind GetMediaKind(GameItem item)
        {
            if (!IsTokenMedia(item)) return TokenMediaKind.None;
            int raw = item.GetTagReadonly(TOKEN_MEDIA_KIND_INT).GetInt();
            if (raw >= 1 && raw <= 3) return (TokenMediaKind)raw;
            if (item.identifier == TokenConfig.ItemIdFlashChip || item.identifier == TokenConfig.LegacyItemIdTokenApiKey)
                return TokenMediaKind.FlashChip;
            if (item.identifier == TokenConfig.ItemIdDiskEnterprise)
                return TokenMediaKind.EnterpriseDisk;
            return TokenMediaKind.StandardDisk;
        }

        public static bool IsFlashChip(GameItem item) => GetMediaKind(item) == TokenMediaKind.FlashChip;
        public static bool IsStandardDisk(GameItem item) => GetMediaKind(item) == TokenMediaKind.StandardDisk;
        public static bool IsEnterpriseDisk(GameItem item) => GetMediaKind(item) == TokenMediaKind.EnterpriseDisk;
        public static bool IsWritableMedia(GameItem item) => IsStandardDisk(item) || IsEnterpriseDisk(item);

        public static int GetCapacity(GameItem item)
        {
            if (!IsTokenMedia(item)) return 0;
            int cap = item.GetTagReadonly(TOKEN_MEDIA_CAP_INT).GetInt();
            if (cap > 0) return cap;
            switch (GetMediaKind(item))
            {
                case TokenMediaKind.EnterpriseDisk: return ENT_CAPACITY;
                case TokenMediaKind.StandardDisk: return STD_CAPACITY;
                default: return 160;
            }
        }

        public static int GetBasePrice(GameItem item)
        {
            if (!IsTokenMedia(item)) return 0;
            int p = item.GetTagReadonly(TOKEN_MEDIA_BASE_PRICE_INT).GetInt();
            if (p > 0) return p;
            switch (GetMediaKind(item))
            {
                case TokenMediaKind.EnterpriseDisk: return ENT_BASE_PRICE;
                case TokenMediaKind.StandardDisk: return STD_BASE_PRICE;
                default: return FLASH_EMPTY_VALUE;
            }
        }

        public static TokenBundle GetBundle(GameItem item)
        {
            if (!IsTokenMedia(item)) return TokenBundle.Empty;
            return new TokenBundle(
                item.GetTagReadonly(TOKEN_MEDIA_Q1_INT).GetInt(),
                item.GetTagReadonly(TOKEN_MEDIA_Q2_INT).GetInt(),
                item.GetTagReadonly(TOKEN_MEDIA_Q3_INT).GetInt(),
                item.GetTagReadonly(TOKEN_MEDIA_QX_INT).GetInt(),
                item.GetTagReadonly(TOKEN_MEDIA_Q4_INT).GetInt()
            );
        }

        public static int GetTotalTokens(GameItem item) => GetBundle(item).Total;
        public static int GetFreeSpace(GameItem item) => IsWritableMedia(item) ? Math.Max(0, GetCapacity(item) - GetTotalTokens(item)) : 0;
        public static bool IsEmpty(GameItem item) => GetTotalTokens(item) <= 0;

        public static TokenGrade GetTrueGrade(GameItem item) => TokenQuality.ComputeTrueGrade(GetBundle(item));

        public static TokenGrade GetLabelGrade(GameItem item)
        {
            if (!IsTokenMedia(item) || IsEmpty(item)) return TokenGrade.None;
            int raw = item.GetTagReadonly(TOKEN_MEDIA_LABEL_GRADE_INT).GetInt();
            if (raw >= 1 && raw <= 4) return (TokenGrade)raw;
            return GetTrueGrade(item);
        }

        public static bool IsFakeLabeled(GameItem item)
        {
            if (!IsTokenMedia(item) || IsEmpty(item)) return false;
            return GetLabelGrade(item) != GetTrueGrade(item);
        }

        public static bool IsOverLabeled(GameItem item)
        {
            if (!IsTokenMedia(item) || IsEmpty(item)) return false;
            return (int)GetLabelGrade(item) > (int)GetTrueGrade(item);
        }

        public static bool IsAnalyzed(GameItem item)
        {
            return IsTokenMedia(item) && item.GetTagReadonly(TOKEN_MEDIA_ANALYZED_BOOL).GetBool();
        }

        public static void SetAnalyzed(GameItem item, bool analyzed)
        {
            if (!IsTokenMedia(item)) return;
            item.ModifyTag(TOKEN_MEDIA_ANALYZED_BOOL, s => s.Enable().SetBool(analyzed));
            item.Validate();
        }

        public static long GetDisplayValue(GameItem item)
        {
            if (!IsTokenMedia(item)) return 0L;
            TokenBundle b = GetBundle(item);
            if (b.IsEmpty) return GetBasePrice(item);
            int basePrice = IsFlashChip(item) ? 0 : GetBasePrice(item);
            return basePrice + TokenQuality.ComputeDisplayTokenValue(b, GetLabelGrade(item));
        }

        public static long GetTrueValue(GameItem item)
        {
            if (!IsTokenMedia(item)) return 0L;
            TokenBundle b = GetBundle(item);
            if (b.IsEmpty) return GetBasePrice(item);
            int basePrice = IsFlashChip(item) ? 0 : GetBasePrice(item);
            return basePrice + TokenQuality.ComputeTrueTokenValue(b);
        }

        public static void SetBundle(GameItem item, TokenBundle bundle, bool preserveCustomLabel = false, bool clearAnalyzed = true)
        {
            if (!IsTokenMedia(item)) return;
            int cap = GetCapacity(item);
            if (bundle.Total > cap)
            {
                bundle = TokenQuality.ExtractProportional(bundle, cap);
            }

            item.ModifyTag(TOKEN_MEDIA_Q1_INT, s => s.Enable().SetInt(bundle.q1));
            item.ModifyTag(TOKEN_MEDIA_Q2_INT, s => s.Enable().SetInt(bundle.q2));
            item.ModifyTag(TOKEN_MEDIA_Q3_INT, s => s.Enable().SetInt(bundle.q3));
            item.ModifyTag(TOKEN_MEDIA_QX_INT, s => s.Enable().SetInt(bundle.qx));
            item.ModifyTag(TOKEN_MEDIA_Q4_INT, s => s.Enable().SetInt(bundle.q4));

            if (clearAnalyzed)
            {
                item.ModifyTag(TOKEN_MEDIA_ANALYZED_BOOL, s => s.Enable().SetBool(false));
            }

            if (bundle.IsEmpty)
            {
                item.ModifyTag(TOKEN_MEDIA_LABEL_GRADE_INT, s => s.Enable().SetInt(0));
                item.ModifyTag(TOKEN_MEDIA_CUSTOM_LABEL_BOOL, s => s.Enable().SetBool(false));
            }
            else if (!preserveCustomLabel || !item.GetTagReadonly(TOKEN_MEDIA_CUSTOM_LABEL_BOOL).GetBool())
            {
                TokenGrade trueGrade = TokenQuality.ComputeTrueGrade(bundle);
                item.ModifyTag(TOKEN_MEDIA_LABEL_GRADE_INT, s => s.Enable().SetInt((int)trueGrade));
                item.ModifyTag(TOKEN_MEDIA_CUSTOM_LABEL_BOOL, s => s.Enable().SetBool(false));
            }

            RefreshMediaState(item);
        }

        public static void SetLabelGrade(GameItem item, TokenGrade grade, bool isCustomLabel = true)
        {
            if (!IsTokenMedia(item) || IsEmpty(item)) return;
            int g = Mathf.Clamp((int)grade, 1, 4);
            TokenGrade trueGrade = GetTrueGrade(item);
            item.ModifyTag(TOKEN_MEDIA_LABEL_GRADE_INT, s => s.Enable().SetInt(g));
            item.ModifyTag(TOKEN_MEDIA_CUSTOM_LABEL_BOOL, s => s.Enable().SetBool(isCustomLabel && g != (int)trueGrade));
            item.ModifyTag(TOKEN_MEDIA_ANALYZED_BOOL, s => s.Enable().SetBool(false));
            RefreshMediaState(item);
        }

        public static void MatchLabelToTrueGrade(GameItem item)
        {
            if (!IsTokenMedia(item) || IsEmpty(item)) return;
            TokenGrade trueGrade = GetTrueGrade(item);
            item.ModifyTag(TOKEN_MEDIA_LABEL_GRADE_INT, s => s.Enable().SetInt((int)trueGrade));
            item.ModifyTag(TOKEN_MEDIA_CUSTOM_LABEL_BOOL, s => s.Enable().SetBool(false));
            RefreshMediaState(item);
        }

        /// <summary>
        /// Adds up to free capacity of <paramref name="incoming"/> into writable <paramref name="target"/>.
        /// Returns the exact TokenBundle actually accepted.
        /// </summary>
        public static TokenBundle AddTokens(GameItem target, TokenBundle incoming)
        {
            if (!IsWritableMedia(target) || incoming.IsEmpty) return TokenBundle.Empty;
            int free = GetFreeSpace(target);
            if (free <= 0) return TokenBundle.Empty;

            TokenBundle accepted = incoming.Total <= free
                ? incoming
                : TokenQuality.ExtractProportional(incoming, free);

            TokenBundle merged = GetBundle(target) + accepted;
            SetBundle(target, merged, preserveCustomLabel: false, clearAnalyzed: true);
            return accepted;
        }

        public static TokenBundle TransferBetweenMedia(GameItem source, GameItem target, int requestedAmount)
        {
            if (!CanPourBetween(source, target) || requestedAmount <= 0) return TokenBundle.Empty;
            TokenBundle srcBundle = GetBundle(source);
            int maxPossible = Math.Min(srcBundle.Total, GetFreeSpace(target));
            int actual = Math.Min(requestedAmount, maxPossible);
            if (actual <= 0) return TokenBundle.Empty;

            TokenBundle moving = TokenQuality.ExtractProportional(srcBundle, actual);
            TokenBundle srcRemain = srcBundle - moving;
            TokenBundle dstNext = GetBundle(target) + moving;

            SetBundle(source, srcRemain, preserveCustomLabel: false, clearAnalyzed: true);
            SetBundle(target, dstNext, preserveCustomLabel: false, clearAnalyzed: true);
            return moving;
        }

        // === Factories ===

        public static GameItem CreateFlashChip(int? capacity = null, TokenBundle? initialBundle = null)
        {
            int cap = capacity ?? RollFlashCapacity();
            TokenBundle bundle = initialBundle ?? new TokenBundle(0, cap, 0, 0, 0);
            if (bundle.Total > cap) cap = bundle.Total;

            GameItem item = ItemDirectory.CreateEmptyItem(TokenConfig.ItemIdFlashChip);
            InitMediaTags(item, TokenMediaKind.FlashChip, cap, FLASH_EMPTY_VALUE, bundle);
            item.flavorText = TokenConfig.Loc("item_flash_chip_flavor", "Looks like it's just a string of keys inside.");
            AudioHelper.InitTinyItem(item);
            BindInteractions(item);
            RefreshMediaState(item);
            item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, new Action<GameItem>(OnMediaLoaded));
            return item;
        }

        public static GameItem CreateStandardDisk(TokenBundle? initialBundle = null)
        {
            TokenBundle bundle = initialBundle ?? TokenBundle.Empty;
            GameItem item = ItemDirectory.CreateEmptyItem(TokenConfig.ItemIdDiskStandard);
            InitMediaTags(item, TokenMediaKind.StandardDisk, STD_CAPACITY, STD_BASE_PRICE, bundle);
            item.flavorText = TokenConfig.Loc("item_disk_std_flavor", "Standard 1x2 rewritable Token cartridge. Slot into a Storage Array or park next to a Compute Rig.");
            AudioHelper.InitPlasticCard(item);
            BindInteractions(item);
            RefreshMediaState(item);
            item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, new Action<GameItem>(OnMediaLoaded));
            return item;
        }

        public static GameItem CreateEnterpriseDisk(TokenBundle? initialBundle = null)
        {
            TokenBundle bundle = initialBundle ?? TokenBundle.Empty;
            GameItem item = ItemDirectory.CreateEmptyItem(TokenConfig.ItemIdDiskEnterprise);
            InitMediaTags(item, TokenMediaKind.EnterpriseDisk, ENT_CAPACITY, ENT_BASE_PRICE, bundle);
            item.flavorText = TokenConfig.Loc("item_disk_ent_flavor", "Gold-bus 2x2 cold storage vault. Twice the storage density and trusted by Upper-Level brokers (+5% premium).");
            AudioHelper.InitSolidMetal(item);
            BindInteractions(item);
            RefreshMediaState(item);
            item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, new Action<GameItem>(OnMediaLoaded));
            return item;
        }

        public static GameItem SpawnStandardDisk(TokenBundle bundle, TokenGrade? forcedFakeLabel = null)
        {
            GameItem item = ModHelper.SpawnItem(TokenConfig.ItemIdDiskStandard);
            if (item != null)
            {
                SetBundle(item, bundle, preserveCustomLabel: false, clearAnalyzed: true);
                if (forcedFakeLabel.HasValue && !bundle.IsEmpty)
                {
                    SetLabelGrade(item, forcedFakeLabel.Value, isCustomLabel: true);
                }
            }
            return item;
        }

        public static GameItem SpawnEnterpriseDisk(TokenBundle bundle, TokenGrade? forcedFakeLabel = null)
        {
            GameItem item = ModHelper.SpawnItem(TokenConfig.ItemIdDiskEnterprise);
            if (item != null)
            {
                SetBundle(item, bundle, preserveCustomLabel: false, clearAnalyzed: true);
                if (forcedFakeLabel.HasValue && !bundle.IsEmpty)
                {
                    SetLabelGrade(item, forcedFakeLabel.Value, isCustomLabel: true);
                }
            }
            return item;
        }

        public static GameItem SpawnFlashChip(int capacity, TokenBundle bundle, TokenGrade? forcedFakeLabel = null)
        {
            GameItem item = ModHelper.SpawnItem(TokenConfig.ItemIdFlashChip);
            if (item != null)
            {
                int safeCap = Math.Max(capacity, bundle.Total);
                item.ModifyTag(TOKEN_MEDIA_CAP_INT, s => s.Enable().SetInt(safeCap));
                SetBundle(item, bundle, preserveCustomLabel: false, clearAnalyzed: true);
                if (forcedFakeLabel.HasValue && !bundle.IsEmpty)
                {
                    SetLabelGrade(item, forcedFakeLabel.Value, isCustomLabel: true);
                }
            }
            return item;
        }

        public static GameItem SpawnRandomFlashChip(bool allowHighTier = true, bool allowContraband = false, int fakeLabelChance = 0, int maxFakeBoost = 1)
        {
            int cap = RollFlashCapacity();
            TokenBundle bundle;

            int roll = RNG.GetRandomInt(1, 100);
            if (allowContraband && roll <= 28)
            {
                // Black-market contraband Q? chip (either pure Q? or high Q? mix)
                if (RNG.Roll(65))
                {
                    bundle = new TokenBundle(0, 0, 0, cap, 0);
                }
                else
                {
                    int qx = (int)Math.Round(cap * 0.45);
                    bundle = new TokenBundle(0, 0, cap - qx, qx, 0);
                }
            }
            else if (allowHighTier && roll <= 52)
            {
                // High-tier scarce Q4 chip (100% Q4 or 70% Q4 + 30% Q3)
                if (RNG.Roll(45))
                {
                    bundle = new TokenBundle(0, 0, 0, 0, cap);
                }
                else
                {
                    int q4 = (int)Math.Round(cap * 0.70);
                    bundle = new TokenBundle(0, 0, cap - q4, 0, q4);
                }
            }
            else
            {
                // Bulk low/mid tier chip (Q1/Q2 or mixed Q2/Q3)
                if (RNG.Roll(55))
                {
                    int q1 = (int)Math.Round(cap * (RNG.GetRandomInt(40, 80) / 100.0));
                    bundle = new TokenBundle(q1, cap - q1, 0, 0, 0);
                }
                else
                {
                    int q3 = (int)Math.Round(cap * (RNG.GetRandomInt(20, 60) / 100.0));
                    bundle = new TokenBundle(0, cap - q3, q3, 0, 0);
                }
            }

            TokenGrade? fakeLabel = null;
            if (fakeLabelChance > 0 && RNG.Roll(fakeLabelChance))
            {
                TokenGrade trueG = TokenQuality.ComputeTrueGrade(bundle);
                if (trueG < TokenGrade.Q4_Flagship)
                {
                    int boost = maxFakeBoost > 1 ? RNG.GetRandomInt(1, maxFakeBoost) : 1;
                    fakeLabel = (TokenGrade)Mathf.Clamp((int)trueG + boost, 1, 4);
                }
            }

            return SpawnFlashChip(cap, bundle, fakeLabel);
        }

        public static int RollFlashCapacity()
        {
            int idx = RNG.GetRandomIntExculsive(0, FlashCapacities.Length);
            return FlashCapacities[Mathf.Clamp(idx, 0, FlashCapacities.Length - 1)];
        }

        private static void InitMediaTags(GameItem item, TokenMediaKind kind, int capacity, int basePrice, TokenBundle bundle)
        {
            item.EnableTag(TOKEN_MEDIA_TAG);
            item.ModifyTag(TOKEN_MEDIA_KIND_INT, s => s.Enable().SetInt((int)kind));
            item.ModifyTag(TOKEN_MEDIA_CAP_INT, s => s.Enable().SetInt(capacity));
            item.ModifyTag(TOKEN_MEDIA_BASE_PRICE_INT, s => s.Enable().SetInt(basePrice));
            item.ModifyTag(TOKEN_MEDIA_Q1_INT, s => s.Enable().SetInt(bundle.q1));
            item.ModifyTag(TOKEN_MEDIA_Q2_INT, s => s.Enable().SetInt(bundle.q2));
            item.ModifyTag(TOKEN_MEDIA_Q3_INT, s => s.Enable().SetInt(bundle.q3));
            item.ModifyTag(TOKEN_MEDIA_QX_INT, s => s.Enable().SetInt(bundle.qx));
            item.ModifyTag(TOKEN_MEDIA_Q4_INT, s => s.Enable().SetInt(bundle.q4));
            TokenGrade g = TokenQuality.ComputeTrueGrade(bundle);
            item.ModifyTag(TOKEN_MEDIA_LABEL_GRADE_INT, s => s.Enable().SetInt((int)g));
            item.ModifyTag(TOKEN_MEDIA_CUSTOM_LABEL_BOOL, s => s.Enable().SetBool(false));
            item.ModifyTag(TOKEN_MEDIA_ANALYZED_BOOL, s => s.Enable().SetBool(false));
        }

        private static void OnMediaLoaded(GameItem item)
        {
            if (item == null) return;
            item.EnableTag(TOKEN_MEDIA_TAG);
            BindInteractions(item);
            RefreshMediaState(item);
        }

        private static void BindInteractions(GameItem item)
        {
            // Right-click -> Use on another writable media (proportional pour) OR on a Token Storage Array (dump into array)
            item.maySelectSlotItemFunc = (self, _, __) => GeneralHelper.IsItemOwned(self) && !IsEmpty(self);
            item.canSelectSlotItemFunc = (self, _, __) => GeneralHelper.IsItemOwned(self) && !IsEmpty(self);

            item.mayThisTargetItemFunc = (source, target) =>
                CanPourBetween(source, target) || TokenStorageArrayHelper.CanPourMediaIntoArray(source, target);
            item.canThisTargetItemFunc = (source, target) =>
                CanPourBetween(source, target) || TokenStorageArrayHelper.CanPourMediaIntoArray(source, target);
            item.onThisTargetItemFunc = (source, target) =>
            {
                if (TokenStorageArrayHelper.CanPourMediaIntoArray(source, target))
                {
                    TokenStorageArrayHelper.PourMediaIntoArray(source, target);
                    return;
                }
                if (CanPourBetween(source, target))
                {
                    OpenTransferWindow(source, target);
                }
            };
        }

        public static bool CanPourBetween(GameItem source, GameItem target)
        {
            if (source == null || target == null || source == target) return false;
            if (!IsTokenMedia(source) || !IsWritableMedia(target)) return false;
            if (!GeneralHelper.IsItemOwned(source) || !GeneralHelper.IsItemOwned(target)) return false;
            return !IsEmpty(source) && GetFreeSpace(target) > 0;
        }

        public static void RefreshMediaState(GameItem item)
        {
            if (!IsTokenMedia(item)) return;

            TokenMediaKind kind = GetMediaKind(item);
            TokenBundle bundle = GetBundle(item);
            int total = bundle.Total;
            int cap = GetCapacity(item);
            TokenGrade labelGrade = GetLabelGrade(item);

            bool wasHousehold = item.IsGameItemType(TypeHelper.HOUSEHOLD_GOOD);

            // Luxury tag for Enterprise Cold Storage Disk
            if (kind == TokenMediaKind.EnterpriseDisk)
            {
                item.SetGameItemType(TypeHelper.LUXURY_ITEM);
            }

            // Overt vs Covert Contraband handling
            if (bundle.IsOvertContraband)
            {
                ContrabandHelper.InitContrabandItem(item, 2);
            }
            else
            {
                ContrabandHelper.RemoveContrabandStatus(item);
            }

            // Sprite, Shape, Type, Name, Description
            if (kind == TokenMediaKind.FlashChip)
            {
                string spriteKey = total > 0 ? "token_flash_chip" : "token_flash_chip_empty";
                item.SetSpriteAndShapeFromMod(TokenConfig.ModId, spriteKey);
                EnsureShape(item, 1, 1);

                if (total <= 0)
                {
                    item.RemoveGameItemType(TokenConfig.ItemTypeToken);
                    item.RemoveGameItemType(TypeHelper.HOUSEHOLD_GOOD);
                    item.SetGameItemType(TypeHelper.JUNK);
                    item.name = TokenConfig.Loc("item_flash_chip_empty_name", "Spent Flash Chip");
                    item.shortDescription = TokenConfig.Loc("item_flash_chip_empty_desc", "Depleted one-time Token flash wafer. Cannot be rewritten.");
                }
                else
                {
                    item.SetGameItemType(TokenConfig.ItemTypeToken);
                    item.RemoveGameItemType(TypeHelper.JUNK);
                    string gradeTag = TokenQuality.GetGradeShortName(labelGrade);
                    item.name = TokenConfig.Loc("item_flash_chip_name", "Flash Chip [{0}] ({1})", gradeTag, total);
                    item.shortDescription = TokenConfig.Loc("item_flash_chip_desc", "Read-only one-time Token wafer ({0} Tokens, labeled {1}). Pour into a Token Storage Array or writable disk; becomes scrap once empty.", total, TokenQuality.GetGradeName(labelGrade));
                }
            }
            else
            {
                bool isEnt = kind == TokenMediaKind.EnterpriseDisk;
                string prefix = isEnt ? "token_disk_ent_" : "token_disk_std_";
                string suffix;
                if (total <= 0)
                {
                    suffix = "empty";
                }
                else if (bundle.IsOvertContraband)
                {
                    suffix = "qx";
                }
                else
                {
                    switch (labelGrade)
                    {
                        case TokenGrade.Q4_Flagship: suffix = "q4"; break;
                        case TokenGrade.Q3_Full: suffix = "q3"; break;
                        case TokenGrade.Q2_Standard: suffix = "q2"; break;
                        default: suffix = "q1"; break;
                    }
                }

                item.SetSpriteAndShapeFromMod(TokenConfig.ModId, prefix + suffix);
                EnsureShape(item, isEnt ? 2 : 1, 2);

                if (total <= 0)
                {
                    item.RemoveGameItemType(TokenConfig.ItemTypeToken);
                    item.SetGameItemType(TypeHelper.HOUSEHOLD_GOOD);
                    item.name = isEnt
                        ? TokenConfig.Loc("item_disk_ent_empty_name", "Enterprise Cold Disk (Empty)")
                        : TokenConfig.Loc("item_disk_std_empty_name", "Standard Token Disk (Empty)");
                    item.shortDescription = isEnt
                        ? TokenConfig.Loc("item_disk_ent_empty_desc", "High-density 2x2 luxury Token vault (Capacity: {0}). Insert into a Token Storage Array or place next to a Compute Rig.", cap)
                        : TokenConfig.Loc("item_disk_std_empty_desc", "Standard 1x2 rewritable Token disk (Capacity: {0}). Insert into a Token Storage Array or place next to a Compute Rig.", cap);
                }
                else
                {
                    item.SetGameItemType(TokenConfig.ItemTypeToken);
                    item.RemoveGameItemType(TypeHelper.HOUSEHOLD_GOOD);
                    string gradeTag = TokenQuality.GetGradeShortName(labelGrade);
                    item.name = isEnt
                        ? TokenConfig.Loc("item_disk_ent_filled_name", "Cold Disk [{0}] ({1})", gradeTag, total)
                        : TokenConfig.Loc("item_disk_std_filled_name", "Token Disk [{0}] ({1})", gradeTag, total);
                    item.shortDescription = isEnt
                        ? TokenConfig.Loc("item_disk_ent_filled_desc", "Luxury 2x2 disk holding {0}/{1} Tokens (labeled {2}). Earns +5% trust bonus from Upper-Level brokers.", total, cap, TokenQuality.GetGradeName(labelGrade))
                        : TokenConfig.Loc("item_disk_std_filled_desc", "Rewritable 1x2 disk holding {0}/{1} Tokens (labeled {2}). Pour between disks, slot into an Array, or relabel.", total, cap, TokenQuality.GetGradeName(labelGrade));
                }
            }

            item.unitValue = GetDisplayValue(item);

            if (wasHousehold != item.IsGameItemType(TypeHelper.HOUSEHOLD_GOOD)
                && item.IsRootedInBackInv()
                && (item.parentInventory == null || item.parentInventory.GetParentItem() == null))
            {
                item.RemoveFeatureRelatedToEvent();
                item.AddFeatureRelatedToEvent();
            }

            item.Validate();
        }

        public static void AppendTooltip(RichTextBuilder builder, GameItem item)
        {
            if (!IsTokenMedia(item)) return;

            TokenMediaKind kind = GetMediaKind(item);
            TokenBundle bundle = GetBundle(item);
            int total = bundle.Total;
            int cap = GetCapacity(item);

            if (total <= 0)
            {
                if (kind == TokenMediaKind.FlashChip)
                {
                    builder.AddLine(TokenConfig.Loc("tooltip_flash_spent", "Status: Depleted (Read-Only Scrap)"), ignoreEmpty: true, RenderHandler.ColorPalette.Gray);
                }
                else
                {
                    builder.AddLine(
                        TokenConfig.Loc("tooltip_media_empty", "Empty Media (Capacity: {0} Tokens | Base: {1} Credits)", cap, GetBasePrice(item)),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightCyan
                    );
                }
                return;
            }

            TokenGrade labelGrade = GetLabelGrade(item);
            TokenGrade trueGrade = GetTrueGrade(item);
            bool analyzed = IsAnalyzed(item);

            builder.AddLine(
                TokenConfig.Loc("tooltip_media_amount", "Stored: {0} / {1} Tokens", total, cap),
                ignoreEmpty: true,
                RenderHandler.ColorPalette.LightGreen
            );

            builder.AddLine(
                TokenConfig.Loc("tooltip_media_label", "Labeled Grade: {0} ({1}x)", TokenQuality.GetGradeName(labelGrade), TokenQuality.GetGradeMultiplier(labelGrade).ToString("0.00")),
                ignoreEmpty: true,
                TokenQuality.GetGradeColor(labelGrade)
            );

            if (bundle.IsOvertContraband)
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_media_overt_qx", "CONTRABAND: High concentration of uncensored Q? Tokens!"),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightRed
                );
            }

            if (analyzed)
            {
                double purity = TokenQuality.ComputePurityScore(bundle);
                bool match = labelGrade == trueGrade;
                builder.AddLine(
                    TokenConfig.Loc(
                        "tooltip_media_analyzed_grade",
                        "[Analyzed] True Grade: {0} (Purity S={1}) — {2}",
                        TokenQuality.GetGradeName(trueGrade),
                        purity.ToString("0.00"),
                        match ? TokenConfig.Loc("tooltip_label_match", "Label Genuine") : TokenConfig.Loc("tooltip_label_fake", "FAKE LABEL!")
                    ),
                    ignoreEmpty: true,
                    match ? RenderHandler.ColorPalette.LightGreen : RenderHandler.ColorPalette.LightRed
                );
                builder.AddLine(
                    TokenConfig.Loc("tooltip_media_breakdown", "Composition: {0}", TokenQuality.FormatCompactBreakdown(bundle)),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightTurquoise
                );
                builder.AddLine(
                    TokenConfig.Loc("tooltip_media_true_val", "True Value: {0} Credits (Display: {1})", GetTrueValue(item), GetDisplayValue(item)),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan
                );
                if (bundle.IsCovertContraband)
                {
                    builder.AddLine(
                        TokenConfig.Loc("tooltip_media_covert_qx", "WARNING: Covert Q? adulteration detected ({0} Q?, {1}%)!", bundle.qx, (bundle.QxRatio * 100.0).ToString("0.0")),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightOrange
                    );
                }
            }
            else
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_media_unverified", "Unverified — Use Token Analyzer to inspect true Q1-Q4/Q? composition."),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.Gray
                );
            }

            if (GeneralHelper.IsItemOwned(item))
            {
                string hint = kind == TokenMediaKind.FlashChip
                    ? TokenConfig.Loc("tooltip_flash_hint", "Use on a Token Storage Array to dump all Tokens (chip becomes scrap), or Use on a writable disk to pour.")
                    : TokenConfig.Loc("tooltip_disk_hint", "Use on another disk to pour/mix, Use on a Storage Array to dump, or use Labeler to edit grade label.");
                builder.AddLine(hint, ignoreEmpty: true, RenderHandler.ColorPalette.Gray);
            }
        }

        public static void OpenTransferWindow(GameItem source, GameItem target)
        {
            if (!CanPourBetween(source, target) || CustomUIManager.Instance == null) return;

            int srcTotal = GetTotalTokens(source);
            int srcCap = GetCapacity(source);
            int dstTotal = GetTotalTokens(target);
            int dstCap = GetCapacity(target);
            int maxTransfer = Math.Min(srcTotal, GetFreeSpace(target));
            int halfTransfer = Math.Max(1, maxTransfer / 2);
            int selectedAmount = maxTransfer;

            bool syncing = false;
            CustomUIWindow window = null;

            void SetAmount(int val, bool updateInput, bool updateSlider)
            {
                selectedAmount = Mathf.Clamp(val, 1, maxTransfer);
                if (window == null || !window.IsAlive) return;
                syncing = true;
                try
                {
                    if (updateInput) window.Get("xfer_input")?.SetString(selectedAmount.ToString());
                    if (updateSlider) window.Get("xfer_slider")?.SetFloat(selectedAmount);
                }
                finally
                {
                    syncing = false;
                }
            }

            CustomUIBuilder builder = CustomUIManager.Window(
                    TransferWindowId,
                    TokenConfig.Loc("ui_xfer_title", "Pour & Mix Tokens"),
                    CustomUIManager.LAYER_PAPER
                )
                .SetSize(460f, 305f)
                .Center()
                .SetDraggable(true)
                .SetCloseOnEscape(true)
                .AddLabel(TokenConfig.Loc("ui_xfer_source", "Source: {0} ({1}/{2})", source.name, srcTotal, srcCap))
                .AddLabel(TokenConfig.Loc("ui_xfer_target", "Target: {0} ({1}/{2}, Max: {3})", target.name, dstTotal, dstCap, maxTransfer))
                .AddLabel(TokenConfig.Loc("ui_xfer_mix_note", "Qualities Q1-Q4 & Q? mix proportionally upon pouring."))
                .AddSeparator()
                .AddInput(
                    TokenConfig.Loc("ui_xfer_placeholder", "Enter amount..."),
                    selectedAmount.ToString(),
                    onChanged: text =>
                    {
                        if (syncing) return;
                        if (int.TryParse(text?.Trim(), out int parsed)) SetAmount(parsed, true, true);
                    },
                    id: "xfer_input",
                    onTyping: text =>
                    {
                        if (syncing) return;
                        if (int.TryParse(text?.Trim(), out int parsed)) SetAmount(parsed, false, true);
                    }
                )
                .AddSlider(
                    1f,
                    Math.Max(1, maxTransfer),
                    selectedAmount,
                    onChanged: v =>
                    {
                        if (syncing) return;
                        SetAmount(Mathf.RoundToInt(v), true, false);
                    },
                    wholeNumbers: true,
                    id: "xfer_slider"
                )
                .BeginRow(6f)
                    .AddButton("10", () => SetAmount(10, true, true))
                    .AddButton("50", () => SetAmount(50, true, true))
                    .AddButton("100", () => SetAmount(100, true, true))
                    .AddButton(TokenConfig.Loc("ui_xfer_btn_half", "Half ({0})", halfTransfer), () => SetAmount(halfTransfer, true, true))
                    .AddButton(TokenConfig.Loc("ui_xfer_btn_max", "Max ({0})", maxTransfer), () => SetAmount(maxTransfer, true, true))
                .End()
                .AddSpace(8f)
                .BeginRow(6f)
                    .AddFlexibleSpace()
                    .AddButton(TokenConfig.Loc("ui_xfer_btn_confirm", "Pour & Mix"), () =>
                    {
                        TokenBundle moved = TransferBetweenMedia(source, target, selectedAmount);
                        if (!moved.IsEmpty)
                        {
                            TokenConfig.PlaySuccessSound();
                        }
                        CustomUIManager.Instance.CloseWindow(TransferWindowId);
                    })
                    .AddButton(TokenConfig.Loc("ui_xfer_btn_cancel", "Cancel"), () => CustomUIManager.Instance.CloseWindow(TransferWindowId))
                .End();

            window = builder.Show();
        }

        /// <summary>
        /// Opened when the vanilla Labeler targets any non-empty Token media.
        /// </summary>
        public static void OpenLabelerWindow(GameItem item)
        {
            if (!IsTokenMedia(item) || IsEmpty(item) || CustomUIManager.Instance == null) return;

            TokenGrade current = GetLabelGrade(item);
            TokenGrade trueGrade = GetTrueGrade(item);
            int total = GetTotalTokens(item);

            void ApplyGrade(TokenGrade g)
            {
                SetLabelGrade(item, g, isCustomLabel: g != trueGrade);
                if (EmporiumAudioPlayer.Instance != null && EmporiumAudioPlayer.Instance.audioLabeler != null)
                {
                    EmporiumAudioPlayer.Instance.audioLabeler.Play();
                }
                CustomUIManager.Instance.CloseWindow(LabelWindowId);
            }

            CustomUIManager.Window(
                    LabelWindowId,
                    TokenConfig.Loc("ui_label_title", "Token Grade Labeler"),
                    CustomUIManager.LAYER_PAPER
                )
                .SetSize(410f, 290f)
                .Center()
                .SetDraggable(true)
                .SetCloseOnEscape(true)
                .AddLabel(TokenConfig.Loc("ui_label_target", "Media: {0} ({1} Tokens)", item.name, total))
                .AddLabel(TokenConfig.Loc("ui_label_current", "Current Label: {0}", TokenQuality.GetGradeName(current)))
                .AddSeparator()
                .AddLabel(TokenConfig.Loc("ui_label_prompt", "Choose printed grade label (forging high labels risks buyer inspection!):"))
                .AddButton($"{TokenQuality.GetGradeName(TokenGrade.Q1_Low)} (0.60x)", () => ApplyGrade(TokenGrade.Q1_Low))
                .AddButton($"{TokenQuality.GetGradeName(TokenGrade.Q2_Standard)} (1.00x)", () => ApplyGrade(TokenGrade.Q2_Standard))
                .AddButton($"{TokenQuality.GetGradeName(TokenGrade.Q3_Full)} (1.55x)", () => ApplyGrade(TokenGrade.Q3_Full))
                .AddButton($"{TokenQuality.GetGradeName(TokenGrade.Q4_Flagship)} (2.40x)", () => ApplyGrade(TokenGrade.Q4_Flagship))
                .AddSpace(4f)
                .BeginRow(6f)
                    .AddFlexibleSpace()
                    .AddButton(TokenConfig.Loc("ui_cfg_btn_close", "Close"), () => CustomUIManager.Instance.CloseWindow(LabelWindowId))
                .End()
                .Show();
        }

        public static void CloseWindows()
        {
            if (CustomUIManager.Instance != null)
            {
                CustomUIManager.Instance.CloseWindow(TransferWindowId);
                CustomUIManager.Instance.CloseWindow(LabelWindowId);
            }
        }

        private static void EnsureShape(GameItem item, int w, int h)
        {
            if (item.shape == null || item.shape.width != w || item.shape.height != h)
            {
                item.SetShape(new GridShapeBuilder(w, h).SetDataFill(1).Build());
            }
        }
    }
}

using System;
using UnityEngine;

namespace TokenShop
{
    public static class TokenConfig
    {
        public const string ModId = "token_shop";

        // v0.3 Item IDs
        public const string ItemIdFlashChip = "token_flash_chip";
        public const string ItemIdDiskStandard = "token_disk_std";
        public const string ItemIdDiskEnterprise = "token_disk_ent";
        public const string ItemIdTokenAccount = "token_account";
        public const string ItemIdTokenComputeRig = "token_compute_rig";
        public const string ItemIdTokenStorageArray = "token_storage_array";
        public const string ItemIdTokenAnalyzer = "token_analyzer";

        // Custom Item Type
        public const string ItemTypeToken = "TOKEN";

        // Wild's Network Upgrade IDs
        public const string NetworkTabId = "token_relay";
        public const string UpgradeStarterPackId = "token_shop.relay_rack";
        public const string UpgradeComputeRigId = "token_shop.compute_rig";
        public const string UpgradeExtraRigId = "token_shop.extra_rig";
        public const string UpgradeHighDensityPackId = "token_shop.high_density_pack";

        private static ConfigEntry<float> _tokenUnitPrice;
        private static ConfigEntry<int> _computeBaseOutput;
        private static ConfigEntry<int> _computeBasePower;
        private static ConfigEntry<float> _accountBanRiskMultiplier;
        private static ConfigEntry<int> _scalperStolenAccountChance;
        private static ConfigEntry<int> _dailyBuyerChance;
        private static ConfigEntry<int> _dailySellerChance;
        private static ConfigEntry<int> _dailyTraderChance;
        private static ConfigEntry<int> _dailyAccountBrokerChance;
        private static ConfigEntry<int> _dailyHardwareDealerChance;

        public static float TokenUnitPrice => _tokenUnitPrice != null ? _tokenUnitPrice.Value : 1.0f;
        public static int ComputeBaseOutput => _computeBaseOutput != null ? _computeBaseOutput.Value : 100;
        public static int ComputeBasePower => _computeBasePower != null ? _computeBasePower.Value : 8;
        public static float AccountBanRiskMultiplier => _accountBanRiskMultiplier != null ? _accountBanRiskMultiplier.Value : 0.5f;
        public static int ScalperStolenAccountChance => _scalperStolenAccountChance != null ? _scalperStolenAccountChance.Value : 75;
        public static int DailyBuyerChance => _dailyBuyerChance != null ? _dailyBuyerChance.Value : 45;
        public static int DailySellerChance => _dailySellerChance != null ? _dailySellerChance.Value : 40;
        public static int DailyTraderChance => _dailyTraderChance != null ? _dailyTraderChance.Value : 25;
        public static int DailyAccountBrokerChance => _dailyAccountBrokerChance != null ? _dailyAccountBrokerChance.Value : 35;
        public static int DailyHardwareDealerChance => _dailyHardwareDealerChance != null ? _dailyHardwareDealerChance.Value : 25;

        public static void Init()
        {
            ModConfig cfg = ModHelper.GetConfig(ModId);

            _tokenUnitPrice = cfg.Define(
                "token_unit_price",
                1.0f,
                "Economy",
                () => Loc("cfg_unit_price_label", "Base Token Unit Price (Credits)"),
                min: 0.2f,
                max: 20.0f,
                tooltip: () => Loc("cfg_unit_price_tip", "Base credit multiplier per 1 Token before Q1-Q4/Q? quality multipliers (default: 1.0).")
            );

            _computeBaseOutput = cfg.Define(
                "compute_base_output",
                100,
                "Relay",
                () => Loc("cfg_compute_output_label", "Compute Rig Base Nightly Output"),
                min: 20,
                max: 2000,
                tooltip: () => Loc("cfg_compute_output_tip", "Base Tokens generated per night by a powered Compute Rig before module & cluster bonuses (default: 100).")
            );

            _computeBasePower = cfg.Define(
                "compute_base_power",
                8,
                "Relay",
                () => Loc("cfg_compute_power_label", "Compute Rig Base Power Usage (kJ/night)"),
                min: 1,
                max: 50,
                tooltip: () => Loc("cfg_compute_power_tip", "Base energy drawn per night by a Compute Rig before vanilla efficiency modules (default: 8).")
            );

            _accountBanRiskMultiplier = cfg.Define(
                "account_ban_risk_multiplier",
                0.5f,
                "Relay",
                () => Loc("cfg_ban_risk_mult_label", "Account Ban Risk Multiplier (vs Stolen Heat)"),
                min: 0.1f,
                max: 1.5f,
                tooltip: () => Loc("cfg_ban_risk_mult_tip", "Nightly ban chance = BaseBan + Round(PreSleepHeat * Multiplier) (default: 0.5).")
            );

            _scalperStolenAccountChance = cfg.Define(
                "scalper_stolen_account_chance",
                75,
                "Relay",
                () => Loc("cfg_scalper_stolen_chance_label", "Scalper Stolen Account Chance (%)"),
                min: 0,
                max: 100,
                tooltip: () => Loc("cfg_scalper_stolen_chance_tip", "Chance that an account sold by the Account & API Scalper carries stolen heat (default: 75%).")
            );

            _dailyBuyerChance = cfg.Define(
                "daily_buyer_chance",
                45,
                "Customers",
                () => Loc("cfg_buyer_chance_label", "Daily Token Buyer Chance (%)"),
                min: 0,
                max: 100
            );

            _dailySellerChance = cfg.Define(
                "daily_seller_chance",
                40,
                "Customers",
                () => Loc("cfg_seller_chance_label", "Daily Token Seller Chance (%)"),
                min: 0,
                max: 100
            );

            _dailyTraderChance = cfg.Define(
                "daily_trader_chance",
                25,
                "Customers",
                () => Loc("cfg_trader_chance_label", "Daily Token Trader Chance (%)"),
                min: 0,
                max: 100
            );

            _dailyAccountBrokerChance = cfg.Define(
                "daily_account_broker_chance",
                35,
                "Customers",
                () => Loc("cfg_account_broker_chance_label", "Daily Account Scalper Chance (%)"),
                min: 0,
                max: 100
            );

            _dailyHardwareDealerChance = cfg.Define(
                "daily_hardware_dealer_chance",
                25,
                "Customers",
                () => Loc("cfg_hardware_dealer_chance_label", "Daily Compute Hardware Dealer Chance (%)"),
                min: 0,
                max: 100
            );
        }

        public static string Loc(string key, string fallback, params object[] args)
        {
            string value = ModHelper.GetLocalized(ModId, key, args);
            if (string.IsNullOrEmpty(value) || value == key)
            {
                if (args != null && args.Length > 0)
                {
                    try
                    {
                        return string.Format(fallback, args);
                    }
                    catch (FormatException)
                    {
                        return fallback;
                    }
                }
                return fallback;
            }
            return value;
        }

        public static Sprite GetModSprite(string spriteKey)
        {
            LoadedMod mod = ModLoader.Mods.Find(m => m.Manifest != null && m.Manifest.ID == ModId);
            if (mod != null && mod.Sprites != null && mod.Sprites.TryGetValue(spriteKey, out Sprite sprite))
            {
                return sprite;
            }
            return null;
        }

        public static bool IsModLoaded =>
            ModLoader.Mods != null && ModLoader.Mods.Exists(m => m != null && m.Manifest != null && m.Manifest.ID == ModId);

        public static GameItem ApplyModSprite(GameItem item, string spriteKey)
        {
            if (item == null || string.IsNullOrEmpty(spriteKey)) return item;
            if (IsModLoaded)
            {
                item.SetSpriteAndShapeFromMod(ModId, spriteKey);
            }
            return item;
        }

        public static void EnsureShape(GameItem item, int width, int height)
        {
            if (item != null && (item.shape == null || item.shape.width != width || item.shape.height != height))
            {
                item.SetShape(new GridShapeBuilder(width, height).SetDataFill(1).Build());
            }
        }

        public static void PlaySound3(string clipName)
        {
            if (!IsModLoaded || string.IsNullOrEmpty(clipName)) return;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.Play3(clipName);
            }
        }

        public static void PlaySuccessSound()
        {
            if (EmporiumAudioPlayer.Instance != null)
            {
                EmporiumAudioPlayer.Instance.PlayBeatVictory();
            }
            else
            {
                PlaySound3("scanner_activate");
            }
        }
    }
}

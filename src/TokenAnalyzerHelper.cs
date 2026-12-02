using System;
using System.Collections.Generic;
using UnityEngine;

namespace TokenShop
{
    public static class TokenAnalyzerHelper
    {
        public const string TOKEN_ANALYZER_TAG = "TOKEN_ANALYZER_TAG";
        private static readonly Color BlackCasingTint = new Color(0.22f, 0.22f, 0.25f, 1f);

        private static Sprite _cachedCasingSprite;

        public static bool IsAnalyzer(GameItem item) => item != null && item.IsTag(TOKEN_ANALYZER_TAG);

        public static GameItem CreateAnalyzer()
        {
            // Reuse aquascan atlas sprite & grid shape so silhouette and footprint match vanilla Water/Gene Analyzers 1:1
            GameItem item = ItemDirectory.CreateEmptyItem(TokenConfig.ItemIdTokenAnalyzer)
                .SetSpriteAndShape("Items/items_amenities", "aquascan");

            item.name = TokenConfig.Loc("item_token_analyzer_name", "Token Analyzer");
            item.shortDescription = TokenConfig.Loc(
                "item_token_analyzer_desc",
                "Zero-power black diagnostic scanner matching the Water/Gene Analyzer casing and activation flow. Double-click or Use to equip, then click any Token media (including unowned items on the counter) to open the analyzer readout."
            );
            item.flavorText = TokenConfig.Loc("item_token_analyzer_flavor", "Never buy a flagship disk without checking the weights first.");
            item.SetGameItemType("TOOL");
            item.unitValue = 180L;

            item.EnableTag(TOKEN_ANALYZER_TAG);
            item.EnableTag("IMPORTANT_TAG");
            item.EnableTag("CAN_USE_ON_NON_OWNED_TAG");
            AudioHelper.InitScanner(item);

            BindInteractions(item);
            item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, new Action<GameItem>(OnAnalyzerLoaded));
            return item;
        }

        private static void OnAnalyzerLoaded(GameItem item)
        {
            if (item == null) return;
            item.EnableTag(TOKEN_ANALYZER_TAG);
            item.EnableTag("IMPORTANT_TAG");
            item.EnableTag("CAN_USE_ON_NON_OWNED_TAG");
            BindInteractions(item);
            item.Validate();
        }

        private static Sprite GetBlackCasingSprite()
        {
            if (!TokenConfig.IsModLoaded) return null;
            if (_cachedCasingSprite == null)
            {
                _cachedCasingSprite = RenderHandler.LoadFromAtlas("Items/items_amenities", "aquascan");
            }
            return _cachedCasingSprite;
        }

        private static void BindInteractions(GameItem item)
        {
            // Match vanilla AquaScan / PlantAnalyser 1:1:
            // NO mayActivateSlotItemFunc so double-click enters ItemSelectHandler equip/activation cursor mode!
            item.maySelectSlotItemFunc = (s, _, __) => GeneralHelper.IsItemOwned(s);
            item.canSelectSlotItemFunc = (s, _, __) => GeneralHelper.IsItemOwned(s);

            item.mayItemTargetItemFunc = (s, t) =>
                GeneralHelper.IsItemOwned(s) && TokenMediaHelper.IsTokenMedia(t);
            item.canItemTargetItemFunc = (s, t) => true;
            item.onItemTargetItemFunc = (s, t) =>
            {
                if (!TokenMediaHelper.IsTokenMedia(t)) return;
                TokenConfig.PlaySound3("scanner_activate");
                TokenMediaHelper.SetAnalyzed(t, true);
                if (WaterScannerUIManager.Instance != null)
                {
                    WaterScannerUIManager.Instance.Open(s, t);
                }
            };

            // Matte-black casing recolor matching vanilla aquascan silhouette (also copied onto equip cursor)
            item.getItemSpriteModifierForItemFunc = _ =>
            {
                Sprite casing = GetBlackCasingSprite();
                if (casing == null) return null;
                return new List<ItemSpriteModifier>
                {
                    new ItemSpriteModifier(casing, Vector2.zero, 0, isFlipped: false, 10, haveMask: false, BlackCasingTint)
                };
            };
        }

        // === Vanilla WaterScannerUIManager Integration (called by Harmony prefixes in TokenPatches.cs) ===

        public static void RefreshVanillaScannerUI(WaterScannerUIManager ui)
        {
            if (ui == null || !TokenMediaHelper.IsTokenMedia(ui.currentWaterContainer)) return;

            GameItem target = ui.currentWaterContainer;
            TokenBundle b = TokenMediaHelper.GetBundle(target);
            int total = b.Total;
            bool owned = GeneralHelper.IsItemOwned(target);

            if (total <= 0)
            {
                if (ui.testedTMP != null) ui.testedTMP.text = TokenConfig.Loc("ui_scan_tested_empty", "TESTED\n--");
                if (ui.labelTMP != null) ui.labelTMP.text = TokenConfig.Loc("ui_scan_labeled_empty", "LABELED\n--");
                if (ui.contaminantTMP != null) ui.contaminantTMP.text = TokenConfig.Loc("ui_scan_no_tokens", "No Tokens stored inside.");
                if (ui.confrontButton != null) ui.confrontButton.gameObject.SetActive(false);
                if (ui.matchButton != null) ui.matchButton.gameObject.SetActive(false);
                return;
            }

            TokenGrade trueGrade = TokenMediaHelper.GetTrueGrade(target);
            TokenGrade labelGrade = TokenMediaHelper.GetLabelGrade(target);
            double purity = TokenQuality.ComputePurityScore(b);
            long trueVal = TokenMediaHelper.GetTrueValue(target);
            long dispVal = TokenMediaHelper.GetDisplayValue(target);
            bool isFake = labelGrade != trueGrade;

            if (ui.testedTMP != null)
            {
                ui.testedTMP.text = TokenConfig.Loc(
                    "ui_scan_tested_col",
                    "TESTED\n{0}\nPurity S={1}\nTrue Value: {2} Cr",
                    TokenQuality.GetGradeName(trueGrade),
                    purity.ToString("0.00"),
                    trueVal
                );
            }

            if (ui.labelTMP != null)
            {
                ui.labelTMP.text = TokenConfig.Loc(
                    "ui_scan_labeled_col",
                    "LABELED\n{0}\nCounter Price: {1} Cr\n[{2}]",
                    TokenQuality.GetGradeName(labelGrade),
                    dispVal,
                    isFake ? TokenConfig.Loc("tooltip_label_fake", "FAKE LABEL!") : TokenConfig.Loc("tooltip_label_match", "GENUINE")
                );
            }

            if (ui.contaminantTMP != null)
            {
                string pct(int v) => total > 0 ? $"{(100.0 * v / total):0.0}%" : "0.0%";
                string warn;
                if (b.IsOvertContraband)
                {
                    warn = TokenConfig.Loc("ui_scan_warn_overt", "ALERT: Overt Contraband Q? ({0}% >= 25%)!", (b.QxRatio * 100.0).ToString("0.0"));
                }
                else if (b.IsCovertContraband)
                {
                    warn = TokenConfig.Loc("ui_scan_warn_covert", "WARNING: Covert Q? adulteration ({0} Q?, {1}%)!", b.qx, (b.QxRatio * 100.0).ToString("0.0"));
                }
                else
                {
                    warn = TokenConfig.Loc("ui_scan_warn_clean", "Contraband Check: Clean (0 Q?)");
                }

                ui.contaminantTMP.text =
                    $"Q4: {b.q4} ({pct(b.q4)})\n" +
                    $"Q3: {b.q3} ({pct(b.q3)})\n" +
                    $"Q?: {b.qx} ({pct(b.qx)})\n" +
                    $"Q2: {b.q2} ({pct(b.q2)})\n" +
                    $"Q1: {b.q1} ({pct(b.q1)})\n\n" +
                    warn;
            }

            if (ui.confrontButton != null)
            {
                ui.confrontButton.gameObject.SetActive(!owned && isFake);
            }
            if (ui.matchButton != null)
            {
                ui.matchButton.gameObject.SetActive(owned && isFake);
            }
        }

        public static void HandleVanillaConfront(WaterScannerUIManager ui)
        {
            if (ui == null || !TokenMediaHelper.IsTokenMedia(ui.currentWaterContainer)) return;
            GameItem target = ui.currentWaterContainer;
            if (GeneralHelper.IsItemOwned(target) || !TokenMediaHelper.IsFakeLabeled(target)) return;

            TokenMediaHelper.MatchLabelToTrueGrade(target);
            TokenMediaHelper.SetAnalyzed(target, true);

            if (EmporiumAudioPlayer.Instance != null && EmporiumAudioPlayer.Instance.audioLabeler != null)
            {
                EmporiumAudioPlayer.Instance.audioLabeler.Play();
            }
            if (PlayerStore.HasInstance && PlayerStore.Instance.currentClientInstance != null && DialogUIManager.Instance != null)
            {
                StoreClient bp = PlayerStore.Instance.currentClientInstance.GetClientBlueprint();
                Dialogue d = new Dialogue();
                d.SetText(bp.displayName, TokenConfig.Loc("dialog_confront_fake_token", "Alright, alright — you caught the mislabel. I'll adjust it to the true grade."));
                d.priority = 3;
                DialogUIManager.Instance.StartDialogue(d);
            }

            ui.RefreshUI();
        }

        public static void HandleVanillaMatch(WaterScannerUIManager ui)
        {
            if (ui == null || !TokenMediaHelper.IsTokenMedia(ui.currentWaterContainer)) return;
            GameItem target = ui.currentWaterContainer;
            if (!GeneralHelper.IsItemOwned(target) || !TokenMediaHelper.IsFakeLabeled(target)) return;

            TokenMediaHelper.MatchLabelToTrueGrade(target);
            TokenMediaHelper.SetAnalyzed(target, true);

            if (EmporiumAudioPlayer.Instance != null && EmporiumAudioPlayer.Instance.audioLabeler != null)
            {
                EmporiumAudioPlayer.Instance.audioLabeler.Play();
            }

            ui.RefreshUI();
        }

        public static void HandleVanillaClose(WaterScannerUIManager ui)
        {
            if (ui == null) return;
            if (ui.panel != null)
            {
                ui.panel.SetActive(false);
            }
            if (EmporiumAudioPlayer.Instance != null && EmporiumAudioPlayer.Instance.audioButton1 != null)
            {
                EmporiumAudioPlayer.Instance.audioButton1.Play();
            }
            if (ui.coroutine != null)
            {
                ui.StopCoroutine(ui.coroutine);
                ui.coroutine = null;
            }
            ui.currentWaterContainer = null;
        }

        public static void CloseWindow()
        {
            if (WaterScannerUIManager.Instance != null
                && TokenMediaHelper.IsTokenMedia(WaterScannerUIManager.Instance.currentWaterContainer))
            {
                WaterScannerUIManager.Instance.Close();
            }
        }
    }
}

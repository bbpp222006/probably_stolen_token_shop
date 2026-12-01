using System;
using System.Collections.Generic;
using UnityEngine;

namespace TokenShop
{
    public static class TokenAnalyzerHelper
    {
        public const string TOKEN_ANALYZER_TAG = "TOKEN_ANALYZER_TAG";
        public const string BADGE_SPRITE_KEY = "token_analyzer_badge";
        private const string AnalyzerWindowId = "token_shop.analyzer";

        public static bool IsAnalyzer(GameItem item) => item != null && item.IsTag(TOKEN_ANALYZER_TAG);

        public static GameItem CreateAnalyzer()
        {
            // Reuse aquascan atlas sprite & grid shape so footprint is 100% identical to vanilla Water Quality Analyzer
            GameItem item = ItemDirectory.CreateEmptyItem(TokenConfig.ItemIdTokenAnalyzer)
                .SetSpriteAndShape("Items/items_amenities", "aquascan");

            item.name = TokenConfig.Loc("item_token_analyzer_name", "Token Analyzer");
            item.shortDescription = TokenConfig.Loc(
                "item_token_analyzer_desc",
                "Zero-power diagnostic scanner matching the Water Analyzer footprint. Use on any Token media (including unowned items on the counter) to permanently reveal Q1-Q4/Q? breakdown, true value, fake labels, and covert Q? adulteration."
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

        private static void BindInteractions(GameItem item)
        {
            item.maySelectSlotItemFunc = (s, _, __) => GeneralHelper.IsItemOwned(s);
            item.canSelectSlotItemFunc = (s, _, __) => GeneralHelper.IsItemOwned(s);

            item.mayItemTargetItemFunc = (s, t) =>
                GeneralHelper.IsItemOwned(s) && TokenMediaHelper.IsTokenMedia(t);
            item.canItemTargetItemFunc = (s, t) =>
                GeneralHelper.IsItemOwned(s) && TokenMediaHelper.IsTokenMedia(t);
            item.onItemTargetItemFunc = (s, t) =>
            {
                if (!TokenMediaHelper.IsTokenMedia(t)) return;
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.Play3("scanner_activate");
                }
                TokenMediaHelper.SetAnalyzed(t, true);
                OpenAnalyzerWindow(t);
            };

            // Add golden 'T' badge overlay on top of aquascan sprite to visually distinguish it at a glance
            item.getItemSpriteModifierForItemFunc = _ =>
            {
                Sprite badge = TokenConfig.GetModSprite(BADGE_SPRITE_KEY);
                if (badge == null) return null;
                return new List<ItemSpriteModifier>
                {
                    new ItemSpriteModifier(badge, Vector2.zero, 0, isFlipped: false, 10, haveMask: false, Color.white)
                };
            };
        }

        public static void OpenAnalyzerWindow(GameItem target)
        {
            if (!TokenMediaHelper.IsTokenMedia(target) || CustomUIManager.Instance == null) return;

            CustomUIWindow window = null;

            void Refresh(string statusMsg = null)
            {
                if (window == null || !window.IsAlive) return;
                TokenBundle b = TokenMediaHelper.GetBundle(target);
                int total = b.Total;
                int cap = TokenMediaHelper.GetCapacity(target);
                bool owned = GeneralHelper.IsItemOwned(target);

                if (total <= 0)
                {
                    window.Get("scan_header")?.SetText(TokenConfig.Loc("ui_scan_empty", "Media: {0} (Empty 0/{1})", target.name, cap));
                    window.Get("scan_grade")?.SetText("-");
                    window.Get("scan_value")?.SetText("-");
                    window.Get("scan_bands")?.SetText(TokenConfig.Loc("ui_scan_no_tokens", "No Tokens stored inside."));
                    window.Get("scan_warning")?.SetText("");
                    window.Get("btn_confront")?.SetVisible(false);
                    window.Get("btn_match")?.SetVisible(false);
                    return;
                }

                TokenGrade trueGrade = TokenMediaHelper.GetTrueGrade(target);
                TokenGrade labelGrade = TokenMediaHelper.GetLabelGrade(target);
                double purity = TokenQuality.ComputePurityScore(b);
                long trueVal = TokenMediaHelper.GetTrueValue(target);
                long dispVal = TokenMediaHelper.GetDisplayValue(target);
                bool isFake = labelGrade != trueGrade;

                window.Get("scan_header")?.SetText(TokenConfig.Loc("ui_scan_header", "Target: {0} ({1} / {2} Tokens)", target.name, total, cap));
                window.Get("scan_grade")?.SetText(TokenConfig.Loc(
                    "ui_scan_grade",
                    "Labeled: {0}  |  True: {1} (Purity S={2})  [{3}]",
                    TokenQuality.GetGradeName(labelGrade),
                    TokenQuality.GetGradeName(trueGrade),
                    purity.ToString("0.00"),
                    isFake ? TokenConfig.Loc("tooltip_label_fake", "FAKE LABEL!") : TokenConfig.Loc("tooltip_label_match", "GENUINE")
                ));
                window.Get("scan_value")?.SetText(TokenConfig.Loc(
                    "ui_scan_value",
                    "True Value: {0} Credits  |  Labeled Price: {1} Credits",
                    trueVal,
                    dispVal
                ));

                string pct(int v) => total > 0 ? $"{(100.0 * v / total):0.0}%" : "0.0%";
                window.Get("scan_bands")?.SetText(
                    $"Q4: {b.q4} ({pct(b.q4)})  |  Q3: {b.q3} ({pct(b.q3)})  |  Q?: {b.qx} ({pct(b.qx)})\n" +
                    $"Q2: {b.q2} ({pct(b.q2)})  |  Q1: {b.q1} ({pct(b.q1)})"
                );

                if (b.IsOvertContraband)
                {
                    window.Get("scan_warning")?.SetText(TokenConfig.Loc("ui_scan_warn_overt", "ALERT: Overt Contraband Q? ({0}% >= 25%)!", (b.QxRatio * 100.0).ToString("0.0")));
                }
                else if (b.IsCovertContraband)
                {
                    window.Get("scan_warning")?.SetText(TokenConfig.Loc("ui_scan_warn_covert", "WARNING: Covert Q? adulteration detected ({0} Q?, {1}%)!", b.qx, (b.QxRatio * 100.0).ToString("0.0")));
                }
                else
                {
                    window.Get("scan_warning")?.SetText(TokenConfig.Loc("ui_scan_warn_clean", "Contraband Check: Clean (0 Q?)"));
                }

                bool canConfront = !owned && isFake;
                bool canMatch = owned && isFake;
                window.Get("btn_confront")?.SetVisible(canConfront);
                window.Get("btn_match")?.SetVisible(canMatch);

                if (!string.IsNullOrEmpty(statusMsg))
                {
                    window.Get("scan_status")?.SetText(statusMsg);
                }
            }

            CustomUIBuilder builder = CustomUIManager.Window(
                    AnalyzerWindowId,
                    TokenConfig.Loc("ui_scan_title", "Token Quality Analyzer"),
                    CustomUIManager.LAYER_PAPER
                )
                .SetSize(510f, 345f)
                .Center()
                .SetDraggable(true)
                .SetCloseOnEscape(true)
                .AddLabel("", id: "scan_header")
                .AddSeparator()
                .AddLabel("", id: "scan_grade")
                .AddLabel("", id: "scan_value")
                .AddSpace(4f)
                .AddLabel("", id: "scan_bands")
                .AddSpace(4f)
                .AddLabel("", id: "scan_warning")
                .AddSeparator()
                .BeginRow(6f)
                    .AddButton(TokenConfig.Loc("ui_scan_btn_confront", "Confront Fake Label"), () =>
                    {
                        if (!GeneralHelper.IsItemOwned(target) && TokenMediaHelper.IsFakeLabeled(target))
                        {
                            TokenMediaHelper.MatchLabelToTrueGrade(target);
                            TokenMediaHelper.SetAnalyzed(target, true);
                            if (EmporiumAudioPlayer.Instance != null && EmporiumAudioPlayer.Instance.audioLabeler != null)
                            {
                                EmporiumAudioPlayer.Instance.audioLabeler.Play();
                            }
                            if (PlayerStore.Instance?.currentClientInstance != null && DialogUIManager.Instance != null)
                            {
                                StoreClient bp = PlayerStore.Instance.currentClientInstance.GetClientBlueprint();
                                Dialogue d = new Dialogue();
                                d.SetText(bp.displayName, TokenConfig.Loc("dialog_confront_fake_token", "Alright, alright — you caught the mislabel. I'll adjust it to the true grade."));
                                d.priority = 3;
                                DialogUIManager.Instance.StartDialogue(d);
                            }
                            Refresh(TokenConfig.Loc("ui_scan_msg_confronted", "Exposed mislabel! Counter price adjusted to true grade."));
                        }
                    }, id: "btn_confront")
                    .AddButton(TokenConfig.Loc("ui_scan_btn_match", "Match Label to True Grade"), () =>
                    {
                        if (GeneralHelper.IsItemOwned(target) && TokenMediaHelper.IsFakeLabeled(target))
                        {
                            TokenMediaHelper.MatchLabelToTrueGrade(target);
                            TokenMediaHelper.SetAnalyzed(target, true);
                            if (EmporiumAudioPlayer.Instance != null && EmporiumAudioPlayer.Instance.audioLabeler != null)
                            {
                                EmporiumAudioPlayer.Instance.audioLabeler.Play();
                            }
                            Refresh(TokenConfig.Loc("ui_scan_msg_matched", "Label calibrated to true grade."));
                        }
                    }, id: "btn_match")
                    .AddFlexibleSpace()
                    .AddButton(TokenConfig.Loc("ui_cfg_btn_close", "Close"), () => CustomUIManager.Instance.CloseWindow(AnalyzerWindowId))
                .End()
                .AddLabel(TokenConfig.Loc("ui_scan_status_ready", "Scan saved to item tooltip until mixed or relabeled."), id: "scan_status");

            window = builder.Show();
            Refresh();
        }

        public static void CloseWindow()
        {
            if (CustomUIManager.Instance != null)
            {
                CustomUIManager.Instance.CloseWindow(AnalyzerWindowId);
            }
        }
    }
}

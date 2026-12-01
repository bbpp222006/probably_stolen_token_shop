using System;
using System.Collections.Generic;
using UnityEngine;

namespace TokenShop
{
    public static class TokenClients
    {
        public const string ClientIdBuyer = "token_shop_buyer";
        public const string ClientIdBroker = "token_shop_broker";
        public const string ClientIdSeller = "token_shop_seller";
        public const string ClientIdTrader = "token_shop_trader";
        public const string ClientIdAccountBroker = "token_shop_account_broker";
        public const string ClientIdHardwareDealer = "token_shop_hardware_dealer";

        private enum InspectionOutcome
        {
            CleanOrUnnoticed = 0,
            RejectedFake = 1,
            TraderExposedDiscount = 2,
            BrokerWalkoutPenalty = 3
        }

        // Per-client visit inspection cache so placing/re-evaluating an item doesn't re-roll infinitely
        private static StoreClient _trackedClient;
        private static readonly Dictionary<GameItem, InspectionOutcome> _inspectedItems = new Dictionary<GameItem, InspectionOutcome>();

        public static void ResetClientInspectionState(StoreClient current)
        {
            if (_trackedClient != current)
            {
                _trackedClient = current;
                _inspectedItems.Clear();
            }
        }

        public static bool IsItemRejectedByCurrentClient(StoreClient client, GameItem item)
        {
            if (client == null || item == null) return false;
            ResetClientInspectionState(client);
            if (_inspectedItems.TryGetValue(item, out InspectionOutcome outcome))
            {
                return outcome == InspectionOutcome.RejectedFake || outcome == InspectionOutcome.BrokerWalkoutPenalty;
            }
            return false;
        }

        public static bool IsItemExposedTraderDiscount(StoreClient client, GameItem item)
        {
            if (client == null || item == null) return false;
            ResetClientInspectionState(client);
            return _inspectedItems.TryGetValue(item, out InspectionOutcome outcome)
                && outcome == InspectionOutcome.TraderExposedDiscount;
        }

        public static bool DoesUpperBrokerAcceptItem(GameItem item)
        {
            if (item == null) return false;
            if (TokenMediaHelper.IsTokenMedia(item))
            {
                if (TokenMediaHelper.IsEmpty(item)) return false;
                if (ContrabandHelper.IsContraband(item)) return false;
                TokenGrade label = TokenMediaHelper.GetLabelGrade(item);
                return label >= TokenGrade.Q3_Full; // Only Full-Spec (Q3) or Flagship (Q4) compliant media
            }
            if (TokenAccountHelper.IsAccount(item))
            {
                return TokenAccountHelper.IsHighTierAccount(item) && !ContrabandHelper.IsContraband(item);
            }
            return false;
        }

        public static void RegisterClientFactories()
        {
            StoreClientListDict.storeClientDict[ClientIdBuyer] = CreateTokenBuyer;
            StoreClientListDict.storeClientDict[ClientIdBroker] = CreateTokenBroker;
            StoreClientListDict.storeClientDict[ClientIdSeller] = CreateTokenSeller;
            StoreClientListDict.storeClientDict[ClientIdTrader] = CreateTokenTrader;
            StoreClientListDict.storeClientDict[ClientIdAccountBroker] = CreateAccountBroker;
            StoreClientListDict.storeClientDict[ClientIdHardwareDealer] = CreateHardwareDealer;
            StoreClientListDict.ClearDisplayNameCache();
        }

        public static void UnregisterClientFactories()
        {
            StoreClientListDict.storeClientDict.Remove(ClientIdBuyer);
            StoreClientListDict.storeClientDict.Remove(ClientIdBroker);
            StoreClientListDict.storeClientDict.Remove(ClientIdSeller);
            StoreClientListDict.storeClientDict.Remove(ClientIdTrader);
            StoreClientListDict.storeClientDict.Remove(ClientIdAccountBroker);
            StoreClientListDict.storeClientDict.Remove(ClientIdHardwareDealer);
            StoreClientListDict.ClearDisplayNameCache();
        }

        public static void OnGenerateCustomers(StoreClientManager manager)
        {
            if (manager == null) return;

            double repeatMult = TokenRelayState.GetRepeatMultiplier();
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 1;

            if (RNG.Roll(TokenConfig.DailySellerChance))
            {
                StoreClient seller = CreateTokenSeller();
                ModHelper.SetClientSource(seller, TokenConfig.ModId);
                manager.AddClient(seller);
            }

            int buyerChance = Mathf.Clamp((int)Math.Round(TokenConfig.DailyBuyerChance * repeatMult), 0, 100);
            if (RNG.Roll(buyerChance))
            {
                int brokerUpgradeChance = Mathf.Clamp((int)Math.Round(35.0 * repeatMult), 0, 100);
                StoreClient buyer = (day >= 8 && RNG.Roll(brokerUpgradeChance)) ? CreateTokenBroker() : CreateTokenBuyer();
                ModHelper.SetClientSource(buyer, TokenConfig.ModId);
                manager.AddClient(buyer);
            }

            if (RNG.Roll(TokenConfig.DailyTraderChance))
            {
                StoreClient trader = CreateTokenTrader();
                ModHelper.SetClientSource(trader, TokenConfig.ModId);
                manager.AddClient(trader);
            }

            if (RNG.Roll(TokenConfig.DailyAccountBrokerChance))
            {
                StoreClient accBroker = CreateAccountBroker();
                ModHelper.SetClientSource(accBroker, TokenConfig.ModId);
                manager.AddClient(accBroker);
            }

            if (RNG.Roll(TokenConfig.DailyHardwareDealerChance))
            {
                StoreClient hwDealer = CreateHardwareDealer();
                ModHelper.SetClientSource(hwDealer, TokenConfig.ModId);
                manager.AddClient(hwDealer);
            }
        }

        // === 1. Lower-Level Token Buyer (All grades, 10% fake-label check, tolerates covert Q?) ===
        public static StoreClient CreateTokenBuyer()
        {
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 1;
            double mult = TokenRelayState.GetRepeatMultiplier();
            int budget = (int)Math.Round((200 + day * 10 + RNG.GetRandomInt(0, 80)) * mult);

            StoreClient client = new StoreClient();
            client.identifier = ClientIdBuyer;
            client.displayName = TokenConfig.Loc("client_token_buyer_name", "Lower-Level Token Buyer");
            client.spriteName = SpriteDict.GetRandomLowerLevelSpriteName();
            StoreClientFactionSetup.InitLowerLevelCitizen(client);
            client.clientIntent = StoreClient.ClientIntent.BUY;
            client.SetBudget(budget);
            client.clientBuyingTagList.Add(TokenConfig.ItemTypeToken);
            client.AddBasicCheck();

            client.mainDialogue.SetText(
                client.displayName,
                TokenConfig.Loc("client_token_buyer_greet", "Heard you run a Token relay. Any grade works for me — put loaded disks, flash chips, or valid accounts on the counter.")
            );

            AttachBuyerInspection(client, isUpperBroker: false, isTrader: false);
            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, TokenConfig.ModId);
            return client;
        }

        // === 2. Upper-Level Token Broker (Only Full/Flagship compliant media or high-tier accounts, +10% premium, +5% Cold Disk, 80%/95% inspection, +25 heat walkout!) ===
        public static StoreClient CreateTokenBroker()
        {
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 1;
            double mult = TokenRelayState.GetRepeatMultiplier();
            int budget = (int)Math.Round((550 + day * 22 + RNG.GetRandomInt(0, 220)) * mult);

            StoreClient client = new StoreClient();
            client.identifier = ClientIdBroker;
            client.displayName = TokenConfig.Loc("client_token_broker_name", "Upper-Level Token Broker");
            client.spriteName = SpriteDict.GetRandomUpperSpriteName();
            StoreClientFactionSetup.InitUpperLevelCitizen(client);
            client.clientIntent = StoreClient.ClientIntent.BUY;
            client.noAcceptingContraband = true;
            client.SetBudget(budget);
            client.buyPriceModifier = 10; // +10% base premium (+5% extra for Enterprise Cold Disk in TokenPatches)
            client.clientBuyingTagList.Add(TokenConfig.ItemTypeToken);
            client.AddBasicCheck();

            client.mainDialogue.SetText(
                client.displayName,
                TokenConfig.Loc("client_token_broker_greet", "I only buy compliant Full-Spec or Flagship Token media and high-tier accounts. I pay a +10% premium (+5% more on Enterprise Cold Disks) — and I verify everything.")
            );

            AttachBuyerInspection(client, isUpperBroker: true, isTrader: false);
            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, TokenConfig.ModId);
            return client;
        }

        // === 3. Token Peddler (Wholesale -16%~-26%, 30% +1 fake-label risk) ===
        public static StoreClient CreateTokenSeller()
        {
            StoreClient client = new StoreClient();
            client.identifier = ClientIdSeller;
            client.displayName = TokenConfig.Loc("client_token_seller_name", "Token Peddler");
            client.spriteName = SpriteDict.GetRandomScavSpriteName();
            StoreClientFactionSetup.InitScav(client);
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.SetWholesale(-RNG.GetRandomInt(16, 26));

            client.mainDialogue
                .SetText(
                    client.displayName,
                    TokenConfig.Loc("client_token_seller_greet", "Got loaded standard disks, blank disks, and cheap flash chips well below market rate. Wanna inspect 'em?")
                )
                .SetEndAction(() =>
                {
                    int diskCount = RNG.GetRandomInt(1, 2);
                    for (int i = 0; i < diskCount; i++)
                    {
                        PlayerStore.Instance.AddDirectSellingItemToTable(SpawnSellerStandardDisk(fakeChance: 30, maxBoost: 1));
                    }
                    if (RNG.Roll(70))
                    {
                        PlayerStore.Instance.AddDirectSellingItemToTable(
                            TokenMediaHelper.SpawnRandomFlashChip(allowHighTier: true, allowContraband: false, fakeLabelChance: 30, maxFakeBoost: 1)
                        );
                    }
                    PlayerStore.Instance.AddDirectSellingItemToTable(ModHelper.SpawnItem(TokenConfig.ItemIdDiskStandard));
                });

            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, TokenConfig.ModId);
            return client;
        }

        // === 4. Token Trader (BUY & SELL, 10% fake-label on sold disks, 35% inspection -> 70% TrueValue on caught fake/Q?) ===
        public static StoreClient CreateTokenTrader()
        {
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 1;
            double mult = TokenRelayState.GetRepeatMultiplier();
            int budget = (int)Math.Round((320 + day * 14 + RNG.GetRandomInt(0, 140)) * mult);

            StoreClient client = new StoreClient();
            client.identifier = ClientIdTrader;
            client.displayName = TokenConfig.Loc("client_token_trader_name", "Token Trader");
            client.spriteName = SpriteDict.GetRandomMerchantSpriteName();
            StoreClientFactionSetup.InitLowerLevelCitizen(client);
            client.clientIntent = StoreClient.ClientIntent.SELLNBUY;
            client.SetBudget(budget);
            client.SetWholesale(-RNG.GetRandomInt(10, 18));
            client.clientBuyingTagList.Add(TokenConfig.ItemTypeToken);
            client.AddBasicCheck();

            client.mainDialogue
                .SetText(
                    client.displayName,
                    TokenConfig.Loc("client_token_trader_greet", "Bringing blank and loaded Token disks to trade — and I'll buy any Token media you want to offload.")
                )
                .SetEndAction(() =>
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(ModHelper.SpawnItem(TokenConfig.ItemIdDiskStandard));
                    PlayerStore.Instance.AddDirectSellingItemToTable(SpawnSellerStandardDisk(fakeChance: 10, maxBoost: 1));
                    if (RNG.Roll(60))
                    {
                        PlayerStore.Instance.AddDirectSellingItemToTable(
                            TokenMediaHelper.SpawnRandomFlashChip(allowHighTier: true, allowContraband: false, fakeLabelChance: 10, maxFakeBoost: 1)
                        );
                    }
                });

            AttachBuyerInspection(client, isUpperBroker: false, isTrader: true);
            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, TokenConfig.ModId);
            return client;
        }

        // === 5. Account & Flash Scalper (-18%~-28%, 45% +1~+2 fake chips, Day 5+ Blackpink & Q? chips, initial account heat) ===
        public static StoreClient CreateAccountBroker()
        {
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 1;
            StoreClient client = new StoreClient();
            client.identifier = ClientIdAccountBroker;
            client.displayName = TokenConfig.Loc("client_acc_broker_name", "Account & Flash Scalper");
            client.spriteName = SpriteDict.GetRandomShadySpriteName();
            StoreClientFactionSetup.InitBlackMarket(client);
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.SetWholesale(-RNG.GetRandomInt(18, 28));

            client.mainDialogue
                .SetText(
                    client.displayName,
                    TokenConfig.Loc("client_acc_broker_greet_v3", "Freshly pulled 2x2 subscription accounts and one-time flash chips! Hot accounts go cheap — pause 'em to cool down before running if you're nervous.")
                )
                .SetEndAction(() =>
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(TokenAccountHelper.SpawnRandomAccount(day, applyScalperHeat: true));
                    if (RNG.Roll(60))
                    {
                        PlayerStore.Instance.AddDirectSellingItemToTable(TokenAccountHelper.SpawnRandomAccount(day, applyScalperHeat: true));
                    }
                    int chipCount = RNG.GetRandomInt(1, 2);
                    bool allowContraband = day >= 5;
                    for (int i = 0; i < chipCount; i++)
                    {
                        PlayerStore.Instance.AddDirectSellingItemToTable(
                            TokenMediaHelper.SpawnRandomFlashChip(allowHighTier: true, allowContraband: allowContraband, fakeLabelChance: 45, maxFakeBoost: 2)
                        );
                    }
                });

            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, TokenConfig.ModId);
            return client;
        }

        // === 6. Compute Hardware Dealer (Rigs, Storage Arrays, Analyzer, Machine Rack, Standard Disks, Day 6+ Enterprise Cold Disk) ===
        public static StoreClient CreateHardwareDealer()
        {
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 1;
            StoreClient client = new StoreClient();
            client.identifier = ClientIdHardwareDealer;
            client.displayName = TokenConfig.Loc("client_hw_dealer_name", "Compute Hardware Dealer");
            client.spriteName = SpriteDict.GetRandomEngSpriteName();
            StoreClientFactionSetup.InitWorker(client);
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.SetWholesale(-RNG.GetRandomInt(8, 16));

            client.mainDialogue
                .SetText(
                    client.displayName,
                    TokenConfig.Loc("client_hw_dealer_greet_v3", "Scaling up your Token relay? I stock Compute Rigs, Token Storage Arrays, Token Analyzers, dedicated Racks, and Enterprise Cold Disks.")
                )
                .SetEndAction(() =>
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(ModHelper.SpawnItem(TokenConfig.ItemIdTokenComputeRig));

                    int arrCount = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetItemCountById(TokenConfig.ItemIdTokenStorageArray) : 0;
                    if (arrCount == 0 || RNG.Roll(55))
                    {
                        PlayerStore.Instance.AddDirectSellingItemToTable(ModHelper.SpawnItem(TokenConfig.ItemIdTokenStorageArray));
                    }

                    int analyzerCount = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetItemCountById(TokenConfig.ItemIdTokenAnalyzer) : 0;
                    if (analyzerCount == 0 || RNG.Roll(30))
                    {
                        PlayerStore.Instance.AddDirectSellingItemToTable(ModHelper.SpawnItem(TokenConfig.ItemIdTokenAnalyzer));
                    }

                    int bayCount = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetItemCountById(TokenConfig.ItemIdTokenMachineBay) : 0;
                    if (bayCount == 0 || RNG.Roll(40))
                    {
                        PlayerStore.Instance.AddDirectSellingItemToTable(ModHelper.SpawnItem(TokenConfig.ItemIdTokenMachineBay));
                    }

                    PlayerStore.Instance.AddDirectSellingItemToTable(ModHelper.SpawnItem(TokenConfig.ItemIdDiskStandard));
                    if (day >= 6)
                    {
                        PlayerStore.Instance.AddDirectSellingItemToTable(ModHelper.SpawnItem(TokenConfig.ItemIdDiskEnterprise));
                    }
                });

            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, TokenConfig.ModId);
            return client;
        }

        private static GameItem SpawnSellerStandardDisk(int fakeChance, int maxBoost)
        {
            int amt = RNG.GetRandomInt(120, 420);
            int roll = RNG.GetRandomInt(1, 100);
            TokenBundle b;
            if (roll <= 45)
            {
                int q1 = (int)Math.Round(amt * (RNG.GetRandomInt(50, 85) / 100.0));
                b = new TokenBundle(q1, amt - q1, 0, 0, 0);
            }
            else if (roll <= 85)
            {
                int q3 = (int)Math.Round(amt * (RNG.GetRandomInt(15, 45) / 100.0));
                b = new TokenBundle(0, amt - q3, q3, 0, 0);
            }
            else
            {
                int q3 = (int)Math.Round(amt * 0.70);
                b = new TokenBundle(0, amt - q3, q3, 0, 0);
            }

            TokenGrade? fakeLabel = null;
            if (fakeChance > 0 && RNG.Roll(fakeChance))
            {
                TokenGrade trueG = TokenQuality.ComputeTrueGrade(b);
                if (trueG < TokenGrade.Q4_Flagship)
                {
                    int boost = maxBoost > 1 ? RNG.GetRandomInt(1, maxBoost) : 1;
                    fakeLabel = (TokenGrade)Mathf.Clamp((int)trueG + boost, 1, 4);
                }
            }

            return TokenMediaHelper.SpawnStandardDisk(b, fakeLabel);
        }

        private static void AttachBuyerInspection(StoreClient client, bool isUpperBroker, bool isTrader)
        {
            client.onItemAddedToWeighted = (Action<GameItem>)Delegate.Combine(
                client.onItemAddedToWeighted,
                (Action<GameItem>)(item =>
                {
                    if (item == null || !GeneralHelper.IsItemOwned(item)) return;
                    ResetClientInspectionState(client);

                    if (!item.IsGameItemType(TokenConfig.ItemTypeToken))
                    {
                        Say(client, TokenConfig.Loc("client_token_wrong_item", "I only buy valid Token media or active accounts — not empty, expired, or banned junk."), priority: 2);
                        return;
                    }

                    if (isUpperBroker && !DoesUpperBrokerAcceptItem(item))
                    {
                        Say(client, TokenConfig.Loc("client_broker_below_grade", "I only deal in compliant Full-Spec/Flagship Token media or high-tier accounts. Take lower grades or contraband elsewhere."), priority: 2);
                        return;
                    }

                    if (!TokenMediaHelper.IsTokenMedia(item))
                    {
                        Say(client, TokenConfig.Loc("client_token_right_item", "Verified. That is valid Token value."), priority: 1);
                        return;
                    }

                    // Roll inspection once per item per client visit
                    if (!_inspectedItems.TryGetValue(item, out InspectionOutcome outcome))
                    {
                        outcome = RollInspection(item, isUpperBroker, isTrader);
                        _inspectedItems[item] = outcome;
                    }

                    if (outcome == InspectionOutcome.RejectedFake)
                    {
                        Say(client, TokenConfig.Loc("client_buyer_caught_fake", "Hey! This label doesn't match the actual Token weights inside. Not buying a fake-labeled disk!"), priority: 3);
                        return;
                    }

                    if (outcome == InspectionOutcome.TraderExposedDiscount)
                    {
                        TokenMediaHelper.SetAnalyzed(item, true);
                        Say(client, TokenConfig.Loc("client_trader_caught_fake", "Nice try — my tester caught the mismatch/adulteration. Best I'll offer is 70% of true content value, take it or leave it."), priority: 3);
                        return;
                    }

                    if (outcome == InspectionOutcome.BrokerWalkoutPenalty)
                    {
                        TokenMediaHelper.SetAnalyzed(item, true);
                        int affected = TokenAccountHelper.AddHeatToAllOwnedAccounts(25);
                        Dialogue walkout = new Dialogue();
                        walkout.SetText(
                            client.displayName,
                            TokenConfig.Loc(
                                "client_broker_caught_report",
                                "Fraudulent label or contraband Q? trace detected! I'm reporting your relay to upstream risk control — enjoy +25 heat across all your accounts ({0} flagged)!",
                                affected
                            )
                        );
                        walkout.priority = 5;
                        walkout.SetEndAction(() =>
                        {
                            PlayerStore.Instance?.DismissCurrentClient(callNextWhenPossible: false);
                        });
                        DialogUIManager.Instance?.StartDialogue(walkout);
                        return;
                    }

                    Say(client, TokenConfig.Loc("client_token_right_item", "Verified. That is valid Token value."), priority: 1);
                })
            );
        }

        private static InspectionOutcome RollInspection(GameItem media, bool isUpperBroker, bool isTrader)
        {
            TokenBundle b = TokenMediaHelper.GetBundle(media);
            bool overLabeled = TokenMediaHelper.IsOverLabeled(media);
            bool hasCovertQx = b.IsCovertContraband;

            if (isUpperBroker)
            {
                if (!overLabeled && !hasCovertQx) return InspectionOutcome.CleanOrUnnoticed;
                int checkChance = TokenMediaHelper.GetLabelGrade(media) == TokenGrade.Q4_Flagship ? 95 : 80;
                return RNG.Roll(checkChance) ? InspectionOutcome.BrokerWalkoutPenalty : InspectionOutcome.CleanOrUnnoticed;
            }

            if (isTrader)
            {
                if (!overLabeled && !hasCovertQx) return InspectionOutcome.CleanOrUnnoticed;
                return RNG.Roll(35) ? InspectionOutcome.TraderExposedDiscount : InspectionOutcome.CleanOrUnnoticed;
            }

            // Lower-Level Buyer: 10% check on over-labeled fake disks ONLY; tolerates covert Q? and does NOT report it
            if (overLabeled && RNG.Roll(10))
            {
                return InspectionOutcome.RejectedFake;
            }
            return InspectionOutcome.CleanOrUnnoticed;
        }

        private static void Say(StoreClient client, string text, int priority)
        {
            Dialogue d = new Dialogue();
            d.SetText(client.displayName, text);
            d.priority = priority;
            DialogUIManager.Instance?.StartDialogue(d);
        }
    }
}

using System.Collections.Generic;

namespace TokenShop
{
    public class TokenModEntry : IMod
    {
        private ModLog _log;

        public void Init(ModManifest manifest)
        {
            _log = new ModLog(manifest);
            TokenConfig.Init();
            _log.Log("Initialized Token Shop Relay v" + manifest.ModVersion + ".");
        }

        public void OnEnable()
        {
            RegisterItemType();
            TokenClients.RegisterClientFactories();
            RegisterNetworkUpgrades();

            ModHook.OnModItemDirectoryInit += OnItemDirectoryInit;
            ModHook.OnCreateTooltipEarly += OnCreateTooltipEarly;
            ModHook.OnGenerateCustomerNormal += TokenClients.OnGenerateCustomers;
            ModHook.OnPlaceInventorInventoryItemLate += OnPlaceInventorItems;
            ModHook.OnGameLoadedNormal += OnGameLoaded;
            ModHook.OnGoingSleepEarly += OnGoingSleepEarly;
            ModHook.OnGoingSleepLate += OnGoingSleepLate;

            ModHelper.AddLootEntry(TokenConfig.ModId, "householdTable", TokenConfig.ItemIdDiskStandard, 10f);
            ModHelper.AddLootEntry(TokenConfig.ModId, "junkTable", TokenConfig.ItemIdFlashChip, 8f);

            RegisterDebugButtons();
            _log?.Log("Token Shop v0.3 Relay enabled.");
        }

        public void OnDisable()
        {
            CloseAllModWindows();

            ModHook.OnModItemDirectoryInit -= OnItemDirectoryInit;
            ModHook.OnCreateTooltipEarly -= OnCreateTooltipEarly;
            ModHook.OnGenerateCustomerNormal -= TokenClients.OnGenerateCustomers;
            ModHook.OnPlaceInventorInventoryItemLate -= OnPlaceInventorItems;
            ModHook.OnGameLoadedNormal -= OnGameLoaded;
            ModHook.OnGoingSleepEarly -= OnGoingSleepEarly;
            ModHook.OnGoingSleepLate -= OnGoingSleepLate;

            ModHelper.RemoveDebugFunctions(TokenConfig.ModId);
            ModHelper.RemoveNetworkUpgrades(TokenConfig.ModId);
            TokenClients.UnregisterClientFactories();
            UnregisterItemType();

            _log?.Log("Token Shop Relay disabled.");
        }

        private void OnItemDirectoryInit(ModItemDirectory directory)
        {
            // v0.3 Core Items
            directory.Add(TokenConfig.ItemIdFlashChip, () => TokenMediaHelper.CreateFlashChip());
            directory.Add(TokenConfig.ItemIdDiskStandard, () => TokenMediaHelper.CreateStandardDisk());
            directory.Add(TokenConfig.ItemIdDiskEnterprise, () => TokenMediaHelper.CreateEnterpriseDisk());
            directory.Add(TokenConfig.ItemIdTokenAccount, () => TokenAccountHelper.CreateAccount(TokenAccountHelper.TYPE_BLACK));
            directory.Add(TokenConfig.ItemIdTokenComputeRig, () => TokenComputeRigHelper.CreateComputeRig());
            directory.Add(TokenConfig.ItemIdTokenStorageArray, () => TokenStorageArrayHelper.CreateStorageArray());
            directory.Add(TokenConfig.ItemIdTokenAnalyzer, () => TokenAnalyzerHelper.CreateAnalyzer());
            directory.Add(TokenConfig.ItemIdTokenMachineBay, () => TokenMachineBayHelper.CreateTokenMachineBay());

            // Backward-compatible legacy factories for v0.2 saves
            directory.Add(TokenConfig.LegacyItemIdTokenDisk, () => TokenMediaHelper.CreateStandardDisk());
            directory.Add(TokenConfig.LegacyItemIdTokenApiKey, () => TokenMediaHelper.CreateFlashChip(160));

            _log?.Log("Registered v0.3 Token Relay items (flash_chip, disk_std, disk_ent, account, compute_rig, storage_array, analyzer, machine_bay).");
        }

        private void OnCreateTooltipEarly(RichTextBuilder builder, GameItem item)
        {
            TokenMediaHelper.AppendTooltip(builder, item);
            TokenAccountHelper.AppendTooltip(builder, item);
            TokenComputeRigHelper.AppendTooltip(builder, item);
            TokenStorageArrayHelper.AppendTooltip(builder, item);
            TokenMachineBayHelper.AppendTooltip(builder, item);
        }

        private void OnPlaceInventorItems(List<GameItem> ownedItems)
        {
            if (PlayerStore.Instance == null) return;
            if (RNG.Roll(50))
            {
                PlayerStore.Instance.AddDirectSellingItemToTable(ModHelper.SpawnItem(TokenConfig.ItemIdDiskStandard));
            }
            if (RNG.Roll(25))
            {
                PlayerStore.Instance.AddDirectSellingItemToTable(ModHelper.SpawnItem(TokenConfig.ItemIdTokenAnalyzer));
            }
        }

        private void OnGameLoaded()
        {
            CloseAllModWindows();
            _log?.Log("Save loaded. Q? Repeat Buff: " + TokenRelayState.GetRepeatStacks() + "/3 (" + TokenRelayState.GetRepeatDaysLeft() + "d).");
        }

        private void OnGoingSleepEarly()
        {
            CloseAllModWindows();
            TokenRelayState.BeginNightTracking();
        }

        private void OnGoingSleepLate()
        {
            TokenRelayState.OnNightDecayRepeatBuff();

            int acc = TokenRelayState.GetLastNightAccountTokens();
            int rig = TokenRelayState.GetLastNightRigTokens();
            int lost = TokenRelayState.GetLastNightOverflowLost();
            int banned = TokenRelayState.GetLastNightBannedAccounts();
            int total = acc + rig;
            if (total > 0 || lost > 0 || banned > 0)
            {
                _log?.Log($"Nightly Relay Report: +{total} Stored (Accounts: +{acc}, Rigs: +{rig}), Lost(Full): {lost}, Banned: {banned}.");
            }
        }

        private static void CloseAllModWindows()
        {
            TokenMediaHelper.CloseWindows();
            TokenAnalyzerHelper.CloseWindow();
            TokenRelayConsoleUI.Close();
        }

        private void RegisterNetworkUpgrades()
        {
            ModHelper.SetNetworkTabLabel(
                TokenConfig.NetworkTabId,
                () => TokenConfig.Loc("net_tab_relay", "Token Relay")
            );

            // 1. Starter Pack (400): 12x10 Rack + Storage Array + Token Analyzer + 2x Std Disk + 1x clean 4-day Black Account
            ModHelper.AddNetworkUpgrade(
                TokenConfig.ModId,
                TokenConfig.UpgradeStarterPackId,
                cost: 400,
                subtitle: "RelaySetup",
                title: () => TokenConfig.Loc("net_upg_starter_title", "Relay Starter Package"),
                description: () => TokenConfig.Loc(
                    "net_upg_starter_desc",
                    "Delivers a 12x10 Token Machine Rack, 1 Token Storage Array, 1 Token Analyzer, 2 Standard 1x2 Disks, and a clean 4-day Black Account to your back counter."
                ),
                onUnlock: () =>
                {
                    if (EmporiumEntry.Instance == null) return;
                    GameInventory back = EmporiumEntry.Instance.backInvinvElement;
                    GraphUtils.EmporiumTryAdd(back, ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenMachineBay), true));
                    GraphUtils.EmporiumTryAdd(back, ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenStorageArray), true));
                    GraphUtils.EmporiumTryAdd(back, ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenAnalyzer), true));
                    GraphUtils.EmporiumTryAdd(back, ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdDiskStandard), true));
                    GraphUtils.EmporiumTryAdd(back, ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdDiskStandard), true));
                    GraphUtils.EmporiumTryAdd(back, ModHelper.SetItemOwnerShip(TokenAccountHelper.SpawnAccount(TokenAccountHelper.TYPE_BLACK, customDays: 4, stolenHeat: 0), true));
                },
                tab: TokenConfig.NetworkTabId,
                iconKey: TokenConfig.ModId + ":" + TokenMachineBayHelper.SPRITE_KEY,
                subtitleLabel: () => TokenConfig.Loc("net_sub_relay", "Relay Infrastructure"),
                recommended: true
            );

            // 2. Compute Rig Package (650): 1x Compute Rig + 1x Standard Disk
            ModHelper.AddNetworkUpgrade(
                TokenConfig.ModId,
                TokenConfig.UpgradeComputeRigId,
                cost: 650,
                subtitle: "RelaySetup",
                title: () => TokenConfig.Loc("net_upg_rig_title", "Token Compute Rig Package"),
                description: () => TokenConfig.Loc(
                    "net_upg_rig_desc_v3",
                    "Delivers a 3x3 Token Compute Rig and 1 Standard 1x2 Disk. Uses vanilla Universal modules; place orthogonally next to a Storage Array or disk to output overnight."
                ),
                onUnlock: () =>
                {
                    if (EmporiumEntry.Instance == null) return;
                    GameInventory back = EmporiumEntry.Instance.backInvinvElement;
                    GraphUtils.EmporiumTryAdd(back, ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenComputeRig), true));
                    GraphUtils.EmporiumTryAdd(back, ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdDiskStandard), true));
                },
                tab: TokenConfig.NetworkTabId,
                iconKey: TokenConfig.ModId + ":" + TokenComputeRigHelper.SPRITE_ON,
                prerequisites: new[] { TokenConfig.UpgradeStarterPackId },
                subtitleLabel: () => TokenConfig.Loc("net_sub_relay", "Relay Infrastructure")
            );

            // 3. Extra Compute Rig (580, repeatable 5d): 1x Compute Rig
            ModHelper.AddNetworkUpgrade(
                TokenConfig.ModId,
                TokenConfig.UpgradeExtraRigId,
                cost: 580,
                subtitle: "RelaySetup",
                title: () => TokenConfig.Loc("net_upg_extra_rig_title", "Order Additional Compute Rig"),
                description: () => TokenConfig.Loc(
                    "net_upg_extra_rig_desc_v3",
                    "Repeatable every 5 days: delivers an extra 3x3 Token Compute Rig to build an orthogonally adjacent Compute Cluster (+15% Perf, +12% Qual per neighbor)."
                ),
                onUnlock: () =>
                {
                    if (EmporiumEntry.Instance == null) return;
                    GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.backInvinvElement, ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenComputeRig), true));
                },
                tab: TokenConfig.NetworkTabId,
                iconKey: TokenConfig.ModId + ":" + TokenComputeRigHelper.SPRITE_IDLE,
                prerequisites: new[] { TokenConfig.UpgradeComputeRigId },
                cooldownDays: 5,
                subtitleLabel: () => TokenConfig.Loc("net_sub_relay", "Relay Infrastructure")
            );

            // 4. High-Density Storage Expansion Pack (520, repeatable 6d): 1x Storage Array + 1x Enterprise Cold Disk
            ModHelper.AddNetworkUpgrade(
                TokenConfig.ModId,
                TokenConfig.UpgradeHighDensityPackId,
                cost: 520,
                subtitle: "RelaySetup",
                title: () => TokenConfig.Loc("net_upg_hd_title", "High-Density Storage Pack"),
                description: () => TokenConfig.Loc(
                    "net_upg_hd_desc",
                    "Repeatable every 6 days: delivers 1 extra Token Storage Array and 1 Enterprise Cold Storage Disk (2x2, 3,200 cap, LUXURY). Upgrade capacity/slots with Electronic Parts & Metal Ingots."
                ),
                onUnlock: () =>
                {
                    if (EmporiumEntry.Instance == null) return;
                    GameInventory back = EmporiumEntry.Instance.backInvinvElement;
                    GraphUtils.EmporiumTryAdd(back, ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenStorageArray), true));
                    GraphUtils.EmporiumTryAdd(back, ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdDiskEnterprise), true));
                },
                tab: TokenConfig.NetworkTabId,
                iconKey: TokenConfig.ModId + ":" + TokenStorageArrayHelper.SPRITE_KEY,
                prerequisites: new[] { TokenConfig.UpgradeStarterPackId },
                cooldownDays: 6,
                subtitleLabel: () => TokenConfig.Loc("net_sub_relay", "Relay Infrastructure")
            );
        }

        private static void RegisterItemType()
        {
            if (!TypeHelper.ALL_TYPES_LIST.Contains(TokenConfig.ItemTypeToken))
            {
                TypeHelper.ALL_TYPES_LIST.Add(TokenConfig.ItemTypeToken);
            }
            if (!TypeHelper.MAJOR_TYPES_LIST.Contains(TokenConfig.ItemTypeToken))
            {
                TypeHelper.MAJOR_TYPES_LIST.Add(TokenConfig.ItemTypeToken);
            }
        }

        private static void UnregisterItemType()
        {
            TypeHelper.ALL_TYPES_LIST.Remove(TokenConfig.ItemTypeToken);
            TypeHelper.MAJOR_TYPES_LIST.Remove(TokenConfig.ItemTypeToken);
        }

        private void RegisterDebugButtons()
        {
            // Spawn category
            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Token Starter Kit", () =>
            {
                ModHelper.MoveItemToInventory(ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenMachineBay), true));
                ModHelper.MoveItemToInventory(ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenStorageArray), true));
                ModHelper.MoveItemToInventory(ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenComputeRig), true));
                ModHelper.MoveItemToInventory(ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenAnalyzer), true));
                ModHelper.MoveItemToInventory(ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdDiskStandard), true));
                ModHelper.MoveItemToInventory(ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdDiskEnterprise), true));
            }, tall: true);

            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Storage Array (Seeded)", () =>
            {
                GameItem arr = ModHelper.SetItemOwnerShip(ModHelper.SpawnItem(TokenConfig.ItemIdTokenStorageArray), true);
                TokenStorageArrayHelper.DepositTokens(arr, new TokenBundle(q1: 80, q2: 120, q3: 150, qx: 50, q4: 100));
                ModHelper.MoveItemToInventory(arr);
            });

            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Flash Chip (Q4 320)", () =>
            {
                GameItem chip = ModHelper.SetItemOwnerShip(TokenMediaHelper.SpawnFlashChip(320, new TokenBundle(0, 0, 0, 0, 320)), true);
                ModHelper.MoveItemToInventory(chip);
            });

            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Flash Chip (Q? 160)", () =>
            {
                GameItem chip = ModHelper.SetItemOwnerShip(TokenMediaHelper.SpawnFlashChip(160, new TokenBundle(0, 0, 0, 160, 0)), true);
                ModHelper.MoveItemToInventory(chip);
            });

            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "All 6 Accounts (2x2)", () =>
            {
                foreach (string typeId in TokenAccountHelper.AllTypeIds)
                {
                    GameItem acc = ModHelper.SetItemOwnerShip(TokenAccountHelper.SpawnAccount(typeId, stolenHeat: typeId == TokenAccountHelper.TYPE_ORANGE ? 40 : 0), true);
                    ModHelper.MoveItemToInventory(acc);
                }
            });

            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Upgrade Mats (Elec+Ingot)", () =>
            {
                for (int i = 0; i < 3; i++)
                {
                    ModHelper.MoveItemToInventory(ModHelper.SetItemOwnerShip(DirectoryMaster.Item("common_electronic"), true));
                    ModHelper.MoveItemToInventory(ModHelper.SetItemOwnerShip(DirectoryMaster.Item("metal_ingot"), true));
                }
            });

            // Command category
            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_COMMAND, "Open Relay Console", () =>
            {
                TokenRelayConsoleUI.OpenConsole();
            }, tall: true);

            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_COMMAND, "Q? Repeat Buff +1", () =>
            {
                TokenRelayState.OnSoldContrabandQx(40, 200);
            });

            // Special category (Customers)
            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPECIAL, "Queue Lower Buyer", () =>
            {
                PlayerStore.Instance?.storeClientManager?.AddClient(TokenClients.CreateTokenBuyer());
            });

            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPECIAL, "Queue Upper Broker", () =>
            {
                PlayerStore.Instance?.storeClientManager?.AddClient(TokenClients.CreateTokenBroker());
            });

            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPECIAL, "Queue Token Trader", () =>
            {
                PlayerStore.Instance?.storeClientManager?.AddClient(TokenClients.CreateTokenTrader());
            });

            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPECIAL, "Queue Account Scalper", () =>
            {
                PlayerStore.Instance?.storeClientManager?.AddClient(TokenClients.CreateAccountBroker());
            });

            ModHelper.AddDebugFunction(TokenConfig.ModId, ModHelper.DEBUG_CATEGORY_SPECIAL, "Queue HW Dealer", () =>
            {
                PlayerStore.Instance?.storeClientManager?.AddClient(TokenClients.CreateHardwareDealer());
            });
        }
    }
}

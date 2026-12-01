using System;

namespace TokenShop
{
    public static class TokenMachineBayHelper
    {
        public const string TOKEN_MACHINE_BAY_TAG = "TOKEN_MACHINE_BAY_TAG";
        public const string SPRITE_KEY = "token_machine_bay";

        public static bool IsTokenMachineBay(GameItem item) => item != null && item.IsTag(TOKEN_MACHINE_BAY_TAG);

        public static bool IsAllowedInTokenBay(GameItem addedItem)
        {
            if (addedItem == null) return false;
            if (TokenComputeRigHelper.IsComputeRig(addedItem)) return true;
            if (TokenStorageArrayHelper.IsStorageArray(addedItem)) return true;
            if (TokenAccountHelper.IsAccount(addedItem)) return true;
            if (TokenMediaHelper.IsTokenMedia(addedItem)) return true;
            if (TokenAnalyzerHelper.IsAnalyzer(addedItem)) return true;
            if (addedItem.IsTag(ModuleHelper.MODULE_TAG) || addedItem.IsGameItemType("MODULE")) return true;
            if (addedItem.IsTag("power_source_item") || addedItem.IsGameItemType("ENERGY_CELL")) return true;
            if (addedItem.identifier == "recharger" || addedItem.identifier == "postit" || addedItem.identifier == "labeler") return true;
            return false;
        }

        public static GameItem CreateTokenMachineBay()
        {
            GameGridInventory bayGrid = new GameGridInventory(12, 10);
            MachineryButton consoleBtn = new MachineryButton(
                TokenConfig.Loc("ui_bay_btn_console", "Relay Console"),
                () => TokenRelayConsoleUI.OpenConsole()
            );

            PixelWindow contentWindow = MachineHelper.CreateMachineryWindow(
                canMove: true,
                MachineHelper.Panel(TokenConfig.Loc("ui_bay_panel_zone", "Token Machine Zone"), bayGrid, "token_zone"),
                MachineHelper.Panel(TokenConfig.Loc("ui_bay_panel_ctrl", "Relay"), MachineryStack.Vertical(consoleBtn), "control")
            );

            GameItem bay = ItemDirectory.CreateEmptyItem(TokenConfig.ItemIdTokenMachineBay)
                .SetContentWindow(contentWindow)
                .SetSpriteAndShapeFromMod(TokenConfig.ModId, SPRITE_KEY);
            Ensure3x3Shape(bay);

            bay.name = TokenConfig.Loc("item_token_bay_name", "Token Machine Rack");
            bay.shortDescription = TokenConfig.Loc(
                "item_token_bay_desc_v3",
                "Dedicated 12x10 Token Machine Zone. Place Compute Rigs orthogonally next to Token Storage Arrays or writable disks to form clusters and auto-output overnight; accounts inside auto-deposit into arrays in this rack first."
            );
            bay.flavorText = TokenConfig.Loc("item_token_bay_flavor", "Keep your relay hardware neatly wired in its own rack.");
            bay.unitValue = 420L;

            ContainerHelper.InitContainerItem(bayGrid, bay);
            bay.EnableTag("SYSTEM_TAG");
            bay.EnableTag("SYSTEM_TAG_UTILITY");
            bay.EnableTag("IMPORTANT_TAG");
            bay.EnableTag("CONTAINER_TAG");
            bay.EnableTag("CONFIGURE_TAG");
            bay.EnableTag(TOKEN_MACHINE_BAY_TAG);
            bay.SetGameItemType("STORAGE");

            bayGrid.mayInventoryAddItemFunc = (addedItem, inv) =>
            {
                if (!GeneralHelper.IsItemOwned(addedItem)) return false;
                GameItem parentItem = inv.GetParentItem();
                if (parentItem != null && !GeneralHelper.IsItemOwned(parentItem)) return false;
                if (addedItem.IsTag("BACKPACK_TAG") || addedItem.IsGameItemType("STORAGE")) return false;
                return IsAllowedInTokenBay(addedItem);
            };

            bay.onConfigureSlotItemFunc = (self, _, __) =>
            {
                if (GeneralHelper.IsItemEffectivelyOwned(self))
                {
                    TokenRelayConsoleUI.OpenConsole();
                }
            };

            bay.onLoaded = (Action<GameItem>)Delegate.Combine(bay.onLoaded, (Action<GameItem>)(loaded =>
            {
                loaded.EnableTag("SYSTEM_TAG");
                loaded.EnableTag("SYSTEM_TAG_UTILITY");
                loaded.EnableTag("IMPORTANT_TAG");
                loaded.EnableTag("CONTAINER_TAG");
                loaded.EnableTag("CONFIGURE_TAG");
                loaded.EnableTag(TOKEN_MACHINE_BAY_TAG);
                loaded.SetSpriteAndShapeFromMod(TokenConfig.ModId, SPRITE_KEY);
                Ensure3x3Shape(loaded);
                loaded.Validate();
            }));

            AudioHelper.InitMetalMachine(bay);
            return bay;
        }

        public static void AppendTooltip(RichTextBuilder builder, GameItem item)
        {
            if (!IsTokenMachineBay(item)) return;

            GameGridInventory bayGrid = MachineHelper.GetBodyStorage(item, 0) as GameGridInventory;
            int arrays = 0;
            int arrayStored = 0;
            int arrayCap = 0;
            int rigs = 0;
            int runningRigs = 0;
            int activeAccounts = 0;
            int pausedAccounts = 0;
            int riskyAccounts = 0;
            int projectedYield = 0;

            if (bayGrid != null)
            {
                foreach (GameItem child in bayGrid.childItems)
                {
                    if (TokenStorageArrayHelper.IsStorageArray(child))
                    {
                        arrays++;
                        arrayStored += TokenStorageArrayHelper.GetTotalPool(child).Total;
                        arrayCap += TokenStorageArrayHelper.GetTotalCapacity(child);
                    }
                    else if (TokenComputeRigHelper.IsComputeRig(child))
                    {
                        rigs++;
                        if (TokenComputeRigHelper.CanRunTonight(child))
                        {
                            runningRigs++;
                            projectedYield += TokenComputeRigHelper.ComputeNightlyBundle(child).Total;
                        }
                    }
                    else if (TokenAccountHelper.IsAccount(child) && TokenAccountHelper.IsValid(child))
                    {
                        if (TokenAccountHelper.IsEnabled(child))
                        {
                            activeAccounts++;
                            projectedYield += TokenAccountHelper.GetSpec(child).nightlyYield.Total;
                            if (TokenAccountHelper.GetBanChanceTonight(child) > 0)
                            {
                                riskyAccounts++;
                            }
                        }
                        else
                        {
                            pausedAccounts++;
                        }
                    }
                }
            }

            builder.AddLine(
                TokenConfig.Loc("tooltip_bay_summary_v3", "Rack: {0} Array(s) ({1}/{2}) | {3} Rig(s) ({4} active) | {5} ON / {6} OFF Account(s)", arrays, arrayStored, arrayCap, rigs, runningRigs, activeAccounts, pausedAccounts),
                ignoreEmpty: true,
                RenderHandler.ColorPalette.LightCyan
            );
            if (riskyAccounts > 0)
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_bay_risky", "Warning: {0} enabled account(s) carry ban risk tonight!", riskyAccounts),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightOrange
                );
            }
            if (projectedYield > 0)
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_bay_yield", "Rack Projected Tonight: +{0} Tokens", projectedYield),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightGreen
                );
            }
            if (GeneralHelper.IsItemOwned(item))
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_bay_hint", "Dedicated Token Machine Zone (12x10). Right-click Configure to open Relay Console."),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.Gray
                );
            }
        }

        private static void Ensure3x3Shape(GameItem item)
        {
            if (item.shape == null || item.shape.width != 3 || item.shape.height != 3)
            {
                item.SetShape(new GridShapeBuilder(3, 3).SetDataFill(1).Build());
            }
        }
    }
}

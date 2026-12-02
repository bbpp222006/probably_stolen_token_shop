using System;
using HarmonyLib;
using UnityEngine;

namespace TokenShop
{
    [HarmonyPatch(typeof(TypeHelper), nameof(TypeHelper.GetTypeDisplayName))]
    public static class TypeHelperDisplayNamePatch
    {
        static bool Prefix(string typeConst, ref string __result)
        {
            if (typeConst == TokenConfig.ItemTypeToken)
            {
                __result = TokenConfig.Loc("type_token", "Token");
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(TypeHelper), nameof(TypeHelper.GetTypeColor))]
    public static class TypeHelperColorPatch
    {
        private static readonly Color TokenBadgeColor = new Color(0.83f, 0.63f, 0.22f, 1f);

        static bool Prefix(string typeConst, ref Color __result)
        {
            if (typeConst == TokenConfig.ItemTypeToken)
            {
                __result = TokenBadgeColor;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(ShowcaseHelper), nameof(ShowcaseHelper.CreateClientByStockType))]
    public static class ShowcaseTokenClientPatch
    {
        static bool Prefix(string type, ref string __result)
        {
            if (type == TokenConfig.ItemTypeToken)
            {
                int totalValue = ShowcaseHelper.GetTypeTotalValue(TokenConfig.ItemTypeToken);
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 1;
                __result = (totalValue >= 300 || day >= 10)
                    ? TokenClients.ClientIdBroker
                    : TokenClients.ClientIdBuyer;
                return false;
            }
            return true;
        }
    }

    // === Metal Ingot -> Token Storage Array media grid expansion ===

    [HarmonyPatch(typeof(MaterialDirectory), nameof(MaterialDirectory.CanIngotTarget))]
    public static class IngotCanTargetStorageArrayPatch
    {
        static void Postfix(GameItem source, GameItem target, ref bool __result)
        {
            if (!__result && TokenStorageArrayHelper.CanUpgradeSlotsWithIngot(target))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(MaterialDirectory), nameof(MaterialDirectory.OnIngotTarget))]
    public static class IngotOnTargetStorageArrayPatch
    {
        static void Postfix(GameItem source, GameItem target)
        {
            if (TokenStorageArrayHelper.CanUpgradeSlotsWithIngot(target))
            {
                TokenStorageArrayHelper.UpgradeSlotsWithIngot(target, source);
            }
        }
    }

    // === Common Electronic -> Token Storage Array built-in capacity upgrade ===

    [HarmonyPatch(typeof(ModuleHelper), nameof(ModuleHelper.CanElectronicPartTarget))]
    public static class ElectronicCanTargetStorageArrayPatch
    {
        static void Postfix(GameItem electronicPart, GameItem target, ref bool __result)
        {
            if (!__result
                && electronicPart != null
                && electronicPart.identifier == "common_electronic"
                && TokenStorageArrayHelper.CanUpgradeCapacityWithElectronic(target))
            {
                __result = true;
            }
        }
    }

    // === Vanilla Labeler -> Token Media grade labeling ===

    [HarmonyPatch(typeof(LabelerHelper), nameof(LabelerHelper.GetEditableLabelCount))]
    public static class LabelerCountTokenMediaPatch
    {
        static void Postfix(GameItem item, ref int __result)
        {
            if (__result == 0 && TokenMediaHelper.IsTokenMedia(item) && !TokenMediaHelper.IsEmpty(item))
            {
                __result = 1;
            }
        }
    }

    [HarmonyPatch(typeof(LabelerHelper), nameof(LabelerHelper.OnTargetItem))]
    public static class LabelerOpenTokenMediaPatch
    {
        static bool Prefix(GameItem targetItem)
        {
            if (TokenMediaHelper.IsTokenMedia(targetItem) && !TokenMediaHelper.IsEmpty(targetItem))
            {
                TokenMediaHelper.OpenLabelerWindow(targetItem);
                return false;
            }
            return true;
        }
    }

    // === Customer Acceptance Threshold & Fake-Label Rejection ===

    [HarmonyPatch(typeof(StoreClient), nameof(StoreClient.IsClientBuyingThisItem), new[] { typeof(GameItem), typeof(bool) })]
    public static class StoreClientBuyingTokenPatch
    {
        static void Postfix(StoreClient __instance, GameItem gameItem, ref bool __result)
        {
            if (!__result || __instance == null || gameItem == null) return;

            if (__instance.identifier == TokenClients.ClientIdBroker)
            {
                if (TokenMediaHelper.IsTokenMedia(gameItem) || TokenAccountHelper.IsAccount(gameItem))
                {
                    if (!TokenClients.DoesUpperBrokerAcceptItem(gameItem))
                    {
                        __result = false;
                        return;
                    }
                }
            }

            if (TokenClients.IsItemRejectedByCurrentClient(__instance, gameItem))
            {
                __result = false;
            }
        }
    }

    // === Pricing adjustments during negotiation: Trader 70% exposed penalty & Upper Broker +5% Enterprise Cold Disk trust bonus ===

    [HarmonyPatch(typeof(GameItem), nameof(GameItem.GetCurrentValue))]
    public static class TokenNegotiationValuePatch
    {
        static void Postfix(GameItem __instance, ref long __result)
        {
            if (__instance == null || !TokenMediaHelper.IsTokenMedia(__instance) || TokenMediaHelper.IsEmpty(__instance))
            {
                return;
            }
            if (!PlayerStore.HasInstance || PlayerStore.Instance.currentClientInstance == null)
            {
                return;
            }
            if (!GeneralHelper.IsItemOwned(__instance))
            {
                return;
            }

            StoreClient client = PlayerStore.Instance.currentClientInstance.GetClientBlueprint();
            if (client == null) return;

            // Trader caught fake label or covert Q?: only offers 70% of true content value
            if (client.identifier == TokenClients.ClientIdTrader && TokenClients.IsItemExposedTraderDiscount(client, __instance))
            {
                long trueVal = TokenMediaHelper.GetTrueValue(__instance);
                __result = Math.Max(1L, (long)Math.Round(trueVal * 0.70));
                return;
            }

            // Upper-Level Broker pays an additional +5% trust premium for Enterprise Cold Storage Disks
            if (client.identifier == TokenClients.ClientIdBroker && TokenMediaHelper.IsEnterpriseDisk(__instance))
            {
                __result = (long)Math.Round(__result * 1.05);
            }
        }
    }

    // === Selling Q? Token media triggers Repeat-Customer "Hooked" stacks (max 3 stacks, 3 days) ===

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.SellItem))]
    public static class PlayerStoreSellTokenQxPatch
    {
        static void Postfix(GameItem item)
        {
            if (item == null || !TokenMediaHelper.IsTokenMedia(item)) return;
            TokenBundle b = TokenMediaHelper.GetBundle(item);
            if (b.qx > 0 && b.Total > 0)
            {
                TokenRelayState.OnSoldContrabandQx(b.qx, b.Total);
            }
        }
    }

    // === Vanilla WaterScannerUIManager integration for Token Analyzer ===

    [HarmonyPatch(typeof(WaterScannerUIManager), nameof(WaterScannerUIManager.RefreshUI))]
    public static class WaterScannerRefreshTokenPatch
    {
        static bool Prefix(WaterScannerUIManager __instance)
        {
            if (__instance != null && TokenMediaHelper.IsTokenMedia(__instance.currentWaterContainer))
            {
                TokenAnalyzerHelper.RefreshVanillaScannerUI(__instance);
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(WaterScannerUIManager), nameof(WaterScannerUIManager.OnConfront))]
    public static class WaterScannerConfrontTokenPatch
    {
        static bool Prefix(WaterScannerUIManager __instance)
        {
            if (__instance != null && TokenMediaHelper.IsTokenMedia(__instance.currentWaterContainer))
            {
                TokenAnalyzerHelper.HandleVanillaConfront(__instance);
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(WaterScannerUIManager), nameof(WaterScannerUIManager.OnMatch))]
    public static class WaterScannerMatchTokenPatch
    {
        static bool Prefix(WaterScannerUIManager __instance)
        {
            if (__instance != null && TokenMediaHelper.IsTokenMedia(__instance.currentWaterContainer))
            {
                TokenAnalyzerHelper.HandleVanillaMatch(__instance);
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(WaterScannerUIManager), nameof(WaterScannerUIManager.Close))]
    public static class WaterScannerCloseTokenPatch
    {
        static bool Prefix(WaterScannerUIManager __instance)
        {
            if (__instance != null && TokenMediaHelper.IsTokenMedia(__instance.currentWaterContainer))
            {
                TokenAnalyzerHelper.HandleVanillaClose(__instance);
                return false;
            }
            return true;
        }
    }
}

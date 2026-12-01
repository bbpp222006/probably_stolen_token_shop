using System;
using System.Collections.Generic;
using UnityEngine;

namespace TokenShop
{
    public static class TokenStorageArrayHelper
    {
        public const string TOKEN_STORAGE_ARRAY_TAG = "TOKEN_STORAGE_ARRAY_TAG";
        public const string TOKEN_ARR_CAP_LV_INT = "TOKEN_ARR_CAP_LV_INT";
        public const string TOKEN_ARR_ELEC_PROG_INT = "TOKEN_ARR_ELEC_PROG_INT";
        public const string TOKEN_ARR_SLOT_LV_INT = "TOKEN_ARR_SLOT_LV_INT";
        public const string TOKEN_ARR_INGOT_PROG_INT = "TOKEN_ARR_INGOT_PROG_INT";

        public const string TOKEN_ARR_Q1_INT = "TOKEN_ARR_Q1_INT";
        public const string TOKEN_ARR_Q2_INT = "TOKEN_ARR_Q2_INT";
        public const string TOKEN_ARR_Q3_INT = "TOKEN_ARR_Q3_INT";
        public const string TOKEN_ARR_QX_INT = "TOKEN_ARR_QX_INT";
        public const string TOKEN_ARR_Q4_INT = "TOKEN_ARR_Q4_INT";

        public const string SPRITE_KEY = "token_storage_array";

        // Built-in capacity levels (upgraded via common_electronic)
        public static readonly int[] BuiltInCapacities = new[] { 600, 1200, 2000, 3200, 5000 };
        public static readonly int[] ElectronicCostsForNext = new[] { 1, 2, 3, 4 }; // Lv0->1, 1->2, 2->3, 3->4

        // Media grid expansion levels (upgraded via metal_ingot)
        public static readonly int[] SlotWidths = new[] { 2, 4, 4, 6 };
        public static readonly int[] SlotHeights = new[] { 2, 2, 4, 4 };
        public static readonly int[] IngotCostsForNext = new[] { 1, 2, 3 }; // Lv0->1, 1->2, 2->3

        // Live UI refresh registry keyed by array GameItem
        private static readonly Dictionary<GameItem, Action> UiRefreshCallbacks = new Dictionary<GameItem, Action>();

        public static bool IsStorageArray(GameItem item) => item != null && item.IsTag(TOKEN_STORAGE_ARRAY_TAG);

        public static int GetCapLevel(GameItem array) =>
            IsStorageArray(array) ? Mathf.Clamp(array.GetTagReadonly(TOKEN_ARR_CAP_LV_INT).GetInt(), 0, BuiltInCapacities.Length - 1) : 0;

        public static int GetElecProgress(GameItem array) =>
            IsStorageArray(array) ? Math.Max(0, array.GetTagReadonly(TOKEN_ARR_ELEC_PROG_INT).GetInt()) : 0;

        public static int GetSlotLevel(GameItem array) =>
            IsStorageArray(array) ? Mathf.Clamp(array.GetTagReadonly(TOKEN_ARR_SLOT_LV_INT).GetInt(), 0, SlotWidths.Length - 1) : 0;

        public static int GetIngotProgress(GameItem array) =>
            IsStorageArray(array) ? Math.Max(0, array.GetTagReadonly(TOKEN_ARR_INGOT_PROG_INT).GetInt()) : 0;

        public static int GetBuiltInCapacity(GameItem array) => BuiltInCapacities[GetCapLevel(array)];

        public static GameGridInventory GetMediaGrid(GameItem array) => MachineHelper.GetBodyStorage(array, 0) as GameGridInventory;
        public static GameSlotInventory GetInputSlot(GameItem array) => MachineHelper.GetBodyStorage(array, 1) as GameSlotInventory;
        public static GameSlotInventory GetOutputSlot(GameItem array) => MachineHelper.GetBodyStorage(array, 2) as GameSlotInventory;

        public static TokenBundle GetBuiltInBundle(GameItem array)
        {
            if (!IsStorageArray(array)) return TokenBundle.Empty;
            return new TokenBundle(
                array.GetTagReadonly(TOKEN_ARR_Q1_INT).GetInt(),
                array.GetTagReadonly(TOKEN_ARR_Q2_INT).GetInt(),
                array.GetTagReadonly(TOKEN_ARR_Q3_INT).GetInt(),
                array.GetTagReadonly(TOKEN_ARR_QX_INT).GetInt(),
                array.GetTagReadonly(TOKEN_ARR_Q4_INT).GetInt()
            );
        }

        private static void SetBuiltInBundle(GameItem array, TokenBundle b)
        {
            if (!IsStorageArray(array)) return;
            array.ModifyTag(TOKEN_ARR_Q1_INT, s => s.Enable().SetInt(b.q1));
            array.ModifyTag(TOKEN_ARR_Q2_INT, s => s.Enable().SetInt(b.q2));
            array.ModifyTag(TOKEN_ARR_Q3_INT, s => s.Enable().SetInt(b.q3));
            array.ModifyTag(TOKEN_ARR_QX_INT, s => s.Enable().SetInt(b.qx));
            array.ModifyTag(TOKEN_ARR_Q4_INT, s => s.Enable().SetInt(b.q4));
        }

        public static List<GameItem> GetSlottedDisks(GameItem array)
        {
            List<GameItem> list = new List<GameItem>();
            GameGridInventory grid = GetMediaGrid(array);
            if (grid == null) return list;
            foreach (GameItem child in grid.childItems)
            {
                if (TokenMediaHelper.IsWritableMedia(child))
                {
                    list.Add(child);
                }
            }
            return list;
        }

        /// <summary>
        /// Total capacity of the unified connected pool (built-in + all slotted disks in left media grid).
        /// </summary>
        public static int GetTotalCapacity(GameItem array)
        {
            if (!IsStorageArray(array)) return 0;
            int total = GetBuiltInCapacity(array);
            foreach (GameItem disk in GetSlottedDisks(array))
            {
                total += TokenMediaHelper.GetCapacity(disk);
            }
            return total;
        }

        /// <summary>
        /// Total tokens across the unified connected pool (built-in + all slotted disks in left media grid).
        /// </summary>
        public static TokenBundle GetTotalPool(GameItem array)
        {
            if (!IsStorageArray(array)) return TokenBundle.Empty;
            TokenBundle sum = GetBuiltInBundle(array);
            foreach (GameItem disk in GetSlottedDisks(array))
            {
                sum = sum + TokenMediaHelper.GetBundle(disk);
            }
            return sum;
        }

        public static int GetTotalFreeSpace(GameItem array)
        {
            if (!IsStorageArray(array)) return 0;
            return Math.Max(0, GetTotalCapacity(array) - GetTotalPool(array).Total);
        }

        // === Connected-Vessels Auto-Equalization (100% Integer Conservation) ===

        /// <summary>
        /// Distributes <paramref name="pool"/> proportionally across built-in storage and every slotted disk in mediaGrid.
        /// Integer remainders go to built-in storage first, then spill to the first non-full slotted disk.
        /// </summary>
        public static void EqualizePool(GameItem array, TokenBundle? overrideTotalPool = null)
        {
            if (!IsStorageArray(array)) return;

            List<GameItem> disks = GetSlottedDisks(array);
            int vesselCount = 1 + disks.Count;
            int[] caps = new int[vesselCount];
            caps[0] = GetBuiltInCapacity(array);
            int totalCap = caps[0];
            for (int i = 0; i < disks.Count; i++)
            {
                caps[i + 1] = TokenMediaHelper.GetCapacity(disks[i]);
                totalCap += caps[i + 1];
            }

            TokenBundle pool = overrideTotalPool ?? GetTotalPool(array);
            if (pool.Total > totalCap)
            {
                pool = TokenQuality.ExtractProportional(pool, totalCap);
            }

            TokenBundle[] shares = new TokenBundle[vesselCount];
            int[] used = new int[vesselCount];

            // Floor proportional share for every quality band; accumulate remainders per band
            int[] bandRemainders = new int[5];
            for (int band = 0; band < 5; band++)
            {
                int bandTotal = pool.GetByBand(band);
                if (bandTotal <= 0) continue;

                int assigned = 0;
                for (int v = 0; v < vesselCount; v++)
                {
                    int share = totalCap > 0 ? (int)((long)bandTotal * caps[v] / totalCap) : 0;
                    int room = Math.Max(0, caps[v] - used[v]);
                    if (share > room) share = room;
                    shares[v].AddBand(band, share);
                    used[v] += share;
                    assigned += share;
                }
                bandRemainders[band] = bandTotal - assigned;
            }

            // Assign remainders to built-in storage (index 0) first, then first non-full slotted disk
            for (int band = 0; band < 5; band++)
            {
                int rem = bandRemainders[band];
                if (rem <= 0) continue;

                for (int v = 0; v < vesselCount && rem > 0; v++)
                {
                    int room = Math.Max(0, caps[v] - used[v]);
                    if (room <= 0) continue;
                    int give = Math.Min(rem, room);
                    shares[v].AddBand(band, give);
                    used[v] += give;
                    rem -= give;
                }
            }

            // Commit to built-in storage and every slotted disk
            SetBuiltInBundle(array, shares[0]);
            for (int i = 0; i < disks.Count; i++)
            {
                TokenMediaHelper.SetBundle(disks[i], shares[i + 1], preserveCustomLabel: false, clearAnalyzed: true);
            }

            NotifyUiRefresh(array);
            array.Validate();
        }

        /// <summary>
        /// Deposits incoming tokens into the Storage Array up to total free capacity and auto-equalizes.
        /// Returns the exact TokenBundle accepted.
        /// </summary>
        public static TokenBundle DepositTokens(GameItem array, TokenBundle incoming)
        {
            if (!IsStorageArray(array) || incoming.IsEmpty) return TokenBundle.Empty;
            int free = GetTotalFreeSpace(array);
            if (free <= 0) return TokenBundle.Empty;

            TokenBundle accepted = incoming.Total <= free
                ? incoming
                : TokenQuality.ExtractProportional(incoming, free);

            TokenBundle newPool = GetTotalPool(array) + accepted;
            EqualizePool(array, newPool);
            return accepted;
        }

        /// <summary>
        /// Routes nightly account production to player's owned Token Storage Arrays.
        /// Priority: arrays inside the SAME parent inventory/rack first, then all other owned arrays globally.
        /// </summary>
        public static TokenBundle DepositFromAccount(GameItem account, TokenBundle incoming)
        {
            if (PlayerStore.Instance == null || incoming.IsEmpty) return TokenBundle.Empty;

            List<GameItem> sameRack = new List<GameItem>();
            List<GameItem> otherArrays = new List<GameItem>();
            HashSet<GameItem> seen = new HashSet<GameItem>();

            foreach (GameItem item in PlayerStore.Instance.FindAllItem())
            {
                if (item == null || !seen.Add(item) || !GeneralHelper.IsItemOwned(item)) continue;
                if (!IsStorageArray(item)) continue;
                if (GetTotalFreeSpace(item) <= 0) continue;

                if (account != null && account.parentInventory != null && item.parentInventory == account.parentInventory)
                {
                    sameRack.Add(item);
                }
                else
                {
                    otherArrays.Add(item);
                }
            }

            TokenBundle remaining = incoming;
            TokenBundle totalStored = TokenBundle.Empty;

            void RouteList(List<GameItem> arrays)
            {
                foreach (GameItem arr in arrays)
                {
                    if (remaining.IsEmpty) break;
                    TokenBundle acc = DepositTokens(arr, remaining);
                    if (!acc.IsEmpty)
                    {
                        remaining = remaining - acc;
                        totalStored = totalStored + acc;
                    }
                }
            }

            RouteList(sameRack);
            RouteList(otherArrays);
            return totalStored;
        }

        // === Pouring Flash Chips / Media directly onto Storage Array ===

        public static bool CanPourMediaIntoArray(GameItem media, GameItem array)
        {
            if (!TokenMediaHelper.IsTokenMedia(media) || !IsStorageArray(array)) return false;
            if (!GeneralHelper.IsItemOwned(media) || !GeneralHelper.IsItemOwned(array)) return false;
            return !TokenMediaHelper.IsEmpty(media) && GetTotalFreeSpace(array) > 0;
        }

        public static void PourMediaIntoArray(GameItem media, GameItem array)
        {
            if (!CanPourMediaIntoArray(media, array)) return;
            TokenBundle src = TokenMediaHelper.GetBundle(media);
            TokenBundle accepted = DepositTokens(array, src);
            if (!accepted.IsEmpty)
            {
                TokenBundle remain = src - accepted;
                TokenMediaHelper.SetBundle(media, remain, preserveCustomLabel: false, clearAnalyzed: true);
                TokenConfig.PlaySuccessSound();
            }
        }

        // === Upgrades (Electronic Component -> Built-In Capacity; Metal Ingot -> Slot Grid) ===

        public static bool CanUpgradeCapacityWithElectronic(GameItem array)
        {
            return IsStorageArray(array)
                && GeneralHelper.IsItemOwned(array)
                && GetCapLevel(array) < BuiltInCapacities.Length - 1;
        }

        public static void UpgradeCapacityWithElectronic(GameItem array, GameItem electronicPart)
        {
            if (!CanUpgradeCapacityWithElectronic(array) || electronicPart == null || !GeneralHelper.IsItemOwned(electronicPart))
            {
                return;
            }
            int lv = GetCapLevel(array);
            int needed = ElectronicCostsForNext[lv];
            int prog = GetElecProgress(array) + 1;

            if (prog >= needed)
            {
                int nextLv = lv + 1;
                array.ModifyTag(TOKEN_ARR_CAP_LV_INT, s => s.Enable().SetInt(nextLv));
                array.ModifyTag(TOKEN_ARR_ELEC_PROG_INT, s => s.Enable().SetInt(0));
            }
            else
            {
                array.ModifyTag(TOKEN_ARR_ELEC_PROG_INT, s => s.Enable().SetInt(prog));
            }

            array.unitValue += electronicPart.unitValue;
            StartingPerkContent.ConsumeUpgradeMaterial(electronicPart);
            if (EmporiumAudioPlayer.Instance != null && EmporiumAudioPlayer.Instance.ratchet != null)
            {
                EmporiumAudioPlayer.Instance.ratchet.Play();
            }
            EqualizePool(array);
        }

        public static bool CanUpgradeSlotsWithIngot(GameItem array)
        {
            return IsStorageArray(array)
                && GeneralHelper.IsItemOwned(array)
                && GetSlotLevel(array) < SlotWidths.Length - 1;
        }

        public static void UpgradeSlotsWithIngot(GameItem array, GameItem ingot)
        {
            if (!CanUpgradeSlotsWithIngot(array) || ingot == null || !GeneralHelper.IsItemOwned(ingot))
            {
                return;
            }
            int lv = GetSlotLevel(array);
            int needed = IngotCostsForNext[lv];
            int prog = GetIngotProgress(array) + 1;

            if (prog >= needed)
            {
                int nextLv = lv + 1;
                array.ModifyTag(TOKEN_ARR_SLOT_LV_INT, s => s.Enable().SetInt(nextLv));
                array.ModifyTag(TOKEN_ARR_INGOT_PROG_INT, s => s.Enable().SetInt(0));
                ApplySlotGridSize(array);
            }
            else
            {
                array.ModifyTag(TOKEN_ARR_INGOT_PROG_INT, s => s.Enable().SetInt(prog));
            }

            array.unitValue += ingot.unitValue;
            StartingPerkContent.ConsumeUpgradeMaterial(ingot);
            if (EmporiumAudioPlayer.Instance != null && EmporiumAudioPlayer.Instance.ratchet != null)
            {
                EmporiumAudioPlayer.Instance.ratchet.Play();
            }
            NotifyUiRefresh(array);
            array.Validate();
        }

        private static void ApplySlotGridSize(GameItem array)
        {
            GameGridInventory grid = GetMediaGrid(array);
            if (grid == null) return;
            int lv = GetSlotLevel(array);
            grid.SetShape(SlotWidths[lv], SlotHeights[lv]);
            grid.Validate();
            array.contentWindow?.Validate();
        }

        // === Factory & 3-Column Machinery Window ===

        public static GameItem CreateStorageArray()
        {
            // Left: Media expansion grid (2x2 -> 4x2 -> 4x4 -> 6x4)
            GameGridInventory mediaGrid = new GameGridInventory(SlotWidths[0], SlotHeights[0]);
            MachineryText leftHint = new MachineryText(TokenConfig.Loc("ui_arr_equalize_hint", "Auto-Equalized"), size: 5);

            // Middle: Status header + Input slot + 5 quality sliders (Q4, Q3, Q?, Q2, Q1) + Write button
            GameSlotInventory inputSlot = new GameSlotInventory();
            MachineryText poolHeaderText = new MachineryText("", size: 5);
            MachineryText targetSummaryText = new MachineryText("", size: 5);

            // Slider rows in exact README order: Q4, Q3, Q?, Q2, Q1
            int[] bandOrder = new[] { TokenQuality.BAND_Q4, TokenQuality.BAND_Q3, TokenQuality.BAND_QX, TokenQuality.BAND_Q2, TokenQuality.BAND_Q1 };
            string[] bandNames = new[] { "Q4", "Q3", "Q?", "Q2", "Q1" };
            MachinerySlider[] sliders = new MachinerySlider[5];
            MachineryText[] sliderTexts = new MachineryText[5];
            PixelElement[] sliderRows = new PixelElement[5];

            for (int r = 0; r < 5; r++)
            {
                sliderTexts[r] = new MachineryText($"{bandNames[r]}: 0", size: 6);
                sliderTexts[r].fillWidth = false;
                sliders[r] = new MachinerySlider(0f, width: 96);
                sliders[r].fillWidth = true;
                sliderRows[r] = MachineryStack.Horizontal(sliderTexts[r], sliders[r]);
            }

            MachineryButton writeBtn = new MachineryButton(TokenConfig.Loc("ui_arr_btn_write", "Write"));
            MachineryButton consoleBtn = new MachineryButton(TokenConfig.Loc("ui_rig_btn_console", "Relay Console"), () => TokenRelayConsoleUI.OpenConsole());

            // Right: Output slot (where written media moves automatically after clicking Write)
            GameSlotInventory outputSlot = new GameSlotInventory();
            MachineryText rightHint = new MachineryText(TokenConfig.Loc("ui_arr_out_hint", "Finished Disk"), size: 5);

            // Panel order MUST remain stable for SaveManager:
            // Storage 0 = mediaGrid, Storage 1 = inputSlot, Storage 2 = outputSlot
            PixelWindow contentWindow = MachineHelper.CreateMachineryWindow(
                canMove: true,
                MachineHelper.Panel(
                    TokenConfig.Loc("ui_arr_panel_media", "Media Slots"),
                    MachineryStack.Vertical(mediaGrid, leftHint),
                    "media_slots"
                ),
                MachineHelper.Panel(
                    TokenConfig.Loc("ui_arr_panel_alloc", "Allocator"),
                    MachineryStack.Vertical(
                        poolHeaderText,
                        inputSlot,
                        targetSummaryText,
                        sliderRows[0],
                        sliderRows[1],
                        sliderRows[2],
                        sliderRows[3],
                        sliderRows[4],
                        MachineryStack.Horizontal(writeBtn, consoleBtn)
                    ),
                    "allocator"
                ),
                MachineHelper.Panel(
                    TokenConfig.Loc("ui_arr_panel_output", "Output"),
                    MachineryStack.Vertical(outputSlot, rightHint),
                    "output_slot"
                )
            );

            mediaGrid.mayInventoryAddItemFunc = (added, _) =>
                GeneralHelper.IsItemOwned(added) && TokenMediaHelper.IsWritableMedia(added);
            inputSlot.mayInventoryAddItemFunc = (added, _) =>
                GeneralHelper.IsItemOwned(added) && TokenMediaHelper.IsWritableMedia(added);
            outputSlot.mayInventoryAddItemFunc = (added, _) =>
                GeneralHelper.IsItemOwned(added) && TokenMediaHelper.IsWritableMedia(added);

            GameItem array = ItemDirectory.CreateEmptyItem(TokenConfig.ItemIdTokenStorageArray)
                .SetContentWindow(contentWindow)
                .SetSpriteAndShapeFromMod(TokenConfig.ModId, SPRITE_KEY);
            Ensure3x3Shape(array);

            array.name = TokenConfig.Loc("item_token_array_name", "Token Storage Array");
            array.shortDescription = TokenConfig.Loc(
                "item_token_array_desc",
                "3x3 core Token storage & blending unit. Built-in capacity upgrades with Electronic Parts (up to 5,000); media slot grid expands with Metal Ingots (up to 6x4). Slotted disks auto-equalize; use the 5 sliders to precisely write custom Q4/Q3/Q?/Q2/Q1 mixes into disks."
            );
            array.flavorText = TokenConfig.Loc("item_token_array_flavor", "The beating heart of a Token relay: connected vessels, exact proportions.");
            array.unitValue = 520L;

            array.SetGameItemType("MACHINE");
            array.EnableTag("CONTAINER_TAG");
            array.EnableTag("IMPORTANT_TAG");
            array.EnableTag("manufacture");
            array.EnableTag("CONFIGURE_TAG");
            array.EnableTag(TOKEN_STORAGE_ARRAY_TAG);

            array.ModifyTag(TOKEN_ARR_CAP_LV_INT, s => s.Enable().SetInt(0));
            array.ModifyTag(TOKEN_ARR_ELEC_PROG_INT, s => s.Enable().SetInt(0));
            array.ModifyTag(TOKEN_ARR_SLOT_LV_INT, s => s.Enable().SetInt(0));
            array.ModifyTag(TOKEN_ARR_INGOT_PROG_INT, s => s.Enable().SetInt(0));
            SetBuiltInBundle(array, TokenBundle.Empty);

            bool syncingSliders = false;
            int[] desiredByRow = new int[5];

            TokenBundle GetAvailableForWrite()
            {
                TokenBundle pool = GetTotalPool(array);
                if (inputSlot.childItem != null && TokenMediaHelper.IsWritableMedia(inputSlot.childItem))
                {
                    pool = pool + TokenMediaHelper.GetBundle(inputSlot.childItem);
                }
                return pool;
            }

            void UpdateSliderLabelsAndButton()
            {
                GameItem inDisk = inputSlot.childItem;
                bool hasInput = inDisk != null && TokenMediaHelper.IsWritableMedia(inDisk);
                bool outFree = outputSlot.childItem == null;
                int diskCap = hasInput ? TokenMediaHelper.GetCapacity(inDisk) : 0;

                int sumDesired = 0;
                for (int r = 0; r < 5; r++)
                {
                    sumDesired += desiredByRow[r];
                    sliderTexts[r].SetText($"{bandNames[r]}:{desiredByRow[r]}");
                }

                TokenBundle pool = GetTotalPool(array);
                int totalCap = GetTotalCapacity(array);
                poolHeaderText.SetText($"{pool.Total}/{totalCap} | {TokenQuality.FormatCompactBreakdown(pool)}");

                if (!hasInput)
                {
                    targetSummaryText.SetText(TokenConfig.Loc("ui_arr_insert_disk", "Drop writable disk into Input slot"));
                    writeBtn.Disable();
                }
                else if (!outFree)
                {
                    targetSummaryText.SetText(TokenConfig.Loc("ui_arr_output_full", "Clear Output slot first!"));
                    writeBtn.Disable();
                }
                else
                {
                    TokenBundle preview = new TokenBundle(
                        q1: desiredByRow[4],
                        q2: desiredByRow[3],
                        q3: desiredByRow[1],
                        qx: desiredByRow[2],
                        q4: desiredByRow[0]
                    );
                    TokenGrade g = TokenQuality.ComputeTrueGrade(preview);
                    string qxNote = preview.qx > 0 ? $" (Q? {(preview.QxRatio * 100.0):0.#}%)" : "";
                    targetSummaryText.SetText($"{sumDesired}/{diskCap} -> {TokenQuality.GetGradeShortName(g)}{qxNote}");
                    if (sumDesired >= 0) writeBtn.Enable();
                }
            }

            void RefreshAllocatorUi()
            {
                syncingSliders = true;
                try
                {
                    GameItem inDisk = inputSlot.childItem;
                    bool hasInput = inDisk != null && TokenMediaHelper.IsWritableMedia(inDisk);
                    int diskCap = hasInput ? TokenMediaHelper.GetCapacity(inDisk) : 0;
                    TokenBundle avail = GetAvailableForWrite();

                    int runningSum = 0;
                    for (int r = 0; r < 5; r++)
                    {
                        int band = bandOrder[r];
                        int maxForBand = hasInput ? Math.Min(diskCap, avail.GetByBand(band)) : 0;
                        sliders[r].SetRange(0f, Math.Max(0, maxForBand), 1f);

                        int clamped = Mathf.Clamp(desiredByRow[r], 0, maxForBand);
                        if (runningSum + clamped > diskCap)
                        {
                            clamped = Math.Max(0, diskCap - runningSum);
                        }
                        desiredByRow[r] = clamped;
                        runningSum += clamped;
                        sliders[r].SetValue(clamped, notify: false);
                        sliders[r].SetDisabled(!(hasInput && maxForBand > 0));
                    }

                    UpdateSliderLabelsAndButton();
                }
                finally
                {
                    syncingSliders = false;
                }
            }

            for (int r = 0; r < 5; r++)
            {
                int rowIdx = r;
                sliders[rowIdx].onChanged = val =>
                {
                    if (syncingSliders) return;
                    GameItem inDisk = inputSlot.childItem;
                    if (inDisk == null || !TokenMediaHelper.IsWritableMedia(inDisk)) return;

                    int diskCap = TokenMediaHelper.GetCapacity(inDisk);
                    TokenBundle avail = GetAvailableForWrite();
                    int band = bandOrder[rowIdx];

                    int otherSum = 0;
                    for (int j = 0; j < 5; j++)
                    {
                        if (j != rowIdx) otherSum += desiredByRow[j];
                    }

                    int maxAllowed = Math.Min(avail.GetByBand(band), Math.Max(0, diskCap - otherSum));
                    int next = Mathf.Clamp(Mathf.RoundToInt(val), 0, maxAllowed);
                    desiredByRow[rowIdx] = next;

                    if (Mathf.RoundToInt(val) != next)
                    {
                        syncingSliders = true;
                        sliders[rowIdx].SetValue(next, notify: false);
                        syncingSliders = false;
                    }

                    UpdateSliderLabelsAndButton();
                };
            }

            writeBtn.SetCallback(() =>
            {
                GameItem inDisk = inputSlot.childItem;
                if (inDisk == null || !TokenMediaHelper.IsWritableMedia(inDisk)) return;
                if (outputSlot.childItem != null) return;

                // 1. Merge input disk's existing tokens back into the array pool
                TokenBundle mergedPool = GetTotalPool(array) + TokenMediaHelper.GetBundle(inDisk);

                // 2. Clamp requested write bundle against mergedPool and disk capacity
                int diskCap = TokenMediaHelper.GetCapacity(inDisk);
                TokenBundle writeBundle = new TokenBundle(
                    q1: Math.Min(desiredByRow[4], mergedPool.q1),
                    q2: Math.Min(desiredByRow[3], mergedPool.q2),
                    q3: Math.Min(desiredByRow[1], mergedPool.q3),
                    qx: Math.Min(desiredByRow[2], mergedPool.qx),
                    q4: Math.Min(desiredByRow[0], mergedPool.q4)
                );
                if (writeBundle.Total > diskCap)
                {
                    writeBundle = TokenQuality.ExtractProportional(writeBundle, diskCap);
                }

                // 3. Ensure remaining pool fits inside the remaining array capacity (if user wrote less than merged overflow)
                int arrayTotalCap = GetTotalCapacity(array);
                TokenBundle remainPool = mergedPool - writeBundle;
                if (remainPool.Total > arrayTotalCap)
                {
                    // Return the un-storable excess back onto the disk so zero Tokens are ever lost
                    int excessCount = remainPool.Total - arrayTotalCap;
                    int extraRoom = Math.Max(0, diskCap - writeBundle.Total);
                    int bounceBack = Math.Min(excessCount, extraRoom);
                    if (bounceBack > 0)
                    {
                        TokenBundle bounced = TokenQuality.ExtractProportional(remainPool, bounceBack);
                        writeBundle = writeBundle + bounced;
                        remainPool = remainPool - bounced;
                    }
                }

                // 4. Write onto disk, move disk to outputSlot, and equalize remaining array pool
                TokenMediaHelper.SetBundle(inDisk, writeBundle, preserveCustomLabel: false, clearAnalyzed: true);
                inputSlot.Expel(inDisk);
                GraphUtils.TryAcceptAll(outputSlot, inDisk);

                for (int r = 0; r < 5; r++) desiredByRow[r] = 0;
                EqualizePool(array, remainPool);
                TokenConfig.PlaySuccessSound();
                RefreshAllocatorUi();
            });

            UiRefreshCallbacks[array] = RefreshAllocatorUi;

            // Auto-equalize whenever a disk is inserted into or removed from the left mediaGrid
            mediaGrid.onSlotAddItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(
                mediaGrid.onSlotAddItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)((_, __, ___) =>
                {
                    if (!SaveManager.IsDecoding)
                    {
                        EqualizePool(array);
                    }
                })
            );
            mediaGrid.onSlotRemoveItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(
                mediaGrid.onSlotRemoveItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)((_, __, ___) =>
                {
                    if (!SaveManager.IsDecoding)
                    {
                        EqualizePool(array);
                    }
                })
            );

            inputSlot.onSlotAddItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(
                inputSlot.onSlotAddItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)((added, _, __) =>
                {
                    if (!SaveManager.IsDecoding)
                    {
                        // Pre-fill sliders with the disk's current contents (convenient default)
                        TokenBundle b = TokenMediaHelper.GetBundle(added);
                        desiredByRow[0] = b.q4;
                        desiredByRow[1] = b.q3;
                        desiredByRow[2] = b.qx;
                        desiredByRow[3] = b.q2;
                        desiredByRow[4] = b.q1;
                        RefreshAllocatorUi();
                    }
                })
            );
            inputSlot.onSlotRemoveItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(
                inputSlot.onSlotRemoveItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)((_, __, ___) =>
                {
                    if (!SaveManager.IsDecoding)
                    {
                        for (int r = 0; r < 5; r++) desiredByRow[r] = 0;
                        RefreshAllocatorUi();
                    }
                })
            );
            outputSlot.onSlotAddItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(
                outputSlot.onSlotAddItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)((_, __, ___) => { if (!SaveManager.IsDecoding) RefreshAllocatorUi(); })
            );
            outputSlot.onSlotRemoveItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(
                outputSlot.onSlotRemoveItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)((_, __, ___) => { if (!SaveManager.IsDecoding) RefreshAllocatorUi(); })
            );

            // Handle common_electronic targeting this array (paired with Harmony patch on ModuleHelper.CanElectronicPartTarget)
            array.onItemTargetThisFunc = (Action<GameItem, GameItem>)Delegate.Combine(
                array.onItemTargetThisFunc,
                (Action<GameItem, GameItem>)((source, target) =>
                {
                    if (source != null && source.identifier == "common_electronic" && CanUpgradeCapacityWithElectronic(target))
                    {
                        UpgradeCapacityWithElectronic(target, source);
                    }
                })
            );

            array.onConfigureSlotItemFunc = (self, _, __) =>
            {
                if (GeneralHelper.IsItemEffectivelyOwned(self))
                {
                    TokenRelayConsoleUI.OpenConsole();
                }
            };

            array.onLoaded = (Action<GameItem>)Delegate.Combine(array.onLoaded, (Action<GameItem>)(loaded =>
            {
                loaded.EnableTag("CONTAINER_TAG");
                loaded.EnableTag("IMPORTANT_TAG");
                loaded.EnableTag("CONFIGURE_TAG");
                loaded.EnableTag(TOKEN_STORAGE_ARRAY_TAG);
                loaded.SetSpriteAndShapeFromMod(TokenConfig.ModId, SPRITE_KEY);
                Ensure3x3Shape(loaded);
                ApplySlotGridSize(loaded);
                RefreshAllocatorUi();
                loaded.Validate();
            }));

            AudioHelper.InitMetalMachine(array);
            RefreshAllocatorUi();
            return array;
        }

        private static void NotifyUiRefresh(GameItem array)
        {
            if (array != null && UiRefreshCallbacks.TryGetValue(array, out Action cb))
            {
                cb?.Invoke();
            }
        }

        public static void AppendTooltip(RichTextBuilder builder, GameItem item)
        {
            if (!IsStorageArray(item)) return;

            TokenBundle pool = GetTotalPool(item);
            int totalCap = GetTotalCapacity(item);
            int capLv = GetCapLevel(item);
            int slotLv = GetSlotLevel(item);
            int builtInCap = GetBuiltInCapacity(item);

            builder.AddLine(
                TokenConfig.Loc("tooltip_arr_storage", "Unified Pool: {0} / {1} Tokens (Built-in: {2}, Slotted Disks: {3})", pool.Total, totalCap, builtInCap, GetSlottedDisks(item).Count),
                ignoreEmpty: true,
                RenderHandler.ColorPalette.LightGreen
            );

            if (!pool.IsEmpty)
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_arr_bands", "Stock: {0}", TokenQuality.FormatCompactBreakdown(pool)),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightTurquoise
                );
            }

            if (capLv < BuiltInCapacities.Length - 1)
            {
                int need = ElectronicCostsForNext[capLv];
                int prog = GetElecProgress(item);
                builder.AddLine(
                    TokenConfig.Loc("tooltip_arr_upg_elec", "Built-in Cap Lv.{0} -> Lv.{1} ({2}): Use Electronic Part ({3}/{4})", capLv, capLv + 1, BuiltInCapacities[capLv + 1], prog, need),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightOrange
                );
            }
            else
            {
                builder.AddLine(TokenConfig.Loc("tooltip_arr_upg_elec_max", "Built-in Capacity: MAX (Lv.4 / 5,000)"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
            }

            if (slotLv < SlotWidths.Length - 1)
            {
                int need = IngotCostsForNext[slotLv];
                int prog = GetIngotProgress(item);
                builder.AddLine(
                    TokenConfig.Loc("tooltip_arr_upg_ingot", "Media Grid Lv.{0} -> Lv.{1} ({2}x{3}): Use Metal Ingot ({4}/{5})", slotLv, slotLv + 1, SlotWidths[slotLv + 1], SlotHeights[slotLv + 1], prog, need),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightOrange
                );
            }
            else
            {
                builder.AddLine(TokenConfig.Loc("tooltip_arr_upg_ingot_max", "Media Grid: MAX (Lv.3 / 6x4)"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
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

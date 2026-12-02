using System;
using System.Collections.Generic;
using UnityEngine;

namespace TokenShop
{
    public static class TokenComputeRigHelper
    {
        public const string TOKEN_COMPUTE_RIG_TAG = "TOKEN_COMPUTE_RIG_TAG";
        public const string TOKEN_RIG_TOTAL_PRODUCED_INT = "TOKEN_RIG_TOTAL_PRODUCED_INT";
        public const string TOKEN_RIG_PENDING_CLUSTER_INT = "TOKEN_RIG_PENDING_CLUSTER_INT";

        public const string SPRITE_IDLE = "token_compute_rig_idle";
        public const string SPRITE_ON = "token_compute_rig_on";

        public const int RIG_WIDTH = 2;
        public const int RIG_HEIGHT = 4;

        public const int MAX_CLUSTER_NEIGHBORS = 4;
        public const int CLUSTER_PERF_PER_NEIGHBOR = 15;
        public const int CLUSTER_QUAL_PER_NEIGHBOR = 12;

        // Snapshot of operational rigs taken at bedtime before any rig drains its battery during cycle end
        private static readonly HashSet<GameItem> BedtimeOperationalRigs = new HashSet<GameItem>();

        public static void BeginNightSnapshot()
        {
            BedtimeOperationalRigs.Clear();
        }

        public static void EndNightSnapshot()
        {
            BedtimeOperationalRigs.Clear();
        }

        public static bool IsComputeRig(GameItem item) => item != null && item.IsTag(TOKEN_COMPUTE_RIG_TAG);

        public static bool IsPoweredAndOperational(GameItem machine)
        {
            if (!IsComputeRig(machine)) return false;
            if (machine.IsTag("BROKEN_MACHINE_TAG")) return false;
            if (!GeneralHelper.IsItemOwned(machine) || machine.contentWindow == null) return false;
            return MachineHelper.CanPower(machine);
        }

        /// <summary>
        /// Counts orthogonally adjacent Compute Rigs in the same grid that are also powered & operational (capped at 4).
        /// </summary>
        public static int GetClusterNeighborCount(GameItem machine)
        {
            if (!IsComputeRig(machine) || machine.parentInventory == null) return 0;
            int count = 0;
            List<GameItem> neighbors = machine.FindAdjacentType<GameItem>();
            if (neighbors == null) return 0;
            foreach (GameItem adj in neighbors)
            {
                if (adj != null && adj != machine && IsComputeRig(adj) && IsPoweredAndOperational(adj))
                {
                    count++;
                    if (count >= MAX_CLUSTER_NEIGHBORS) break;
                }
            }
            return count;
        }

        private static bool IsWritableStorageTarget(GameItem adj)
        {
            if (adj == null || !GeneralHelper.IsItemOwned(adj)) return false;
            if (TokenStorageArrayHelper.IsStorageArray(adj) && TokenStorageArrayHelper.GetTotalFreeSpace(adj) > 0)
            {
                return true;
            }
            if (TokenMediaHelper.IsWritableMedia(adj) && TokenMediaHelper.GetFreeSpace(adj) > 0)
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// Pure BFS traversal over orthogonally connected Compute Rigs and all unique writable storage targets adjacent to the cluster.
        /// </summary>
        public static void CollectConnectedClusterAndTargets(
            GameItem start,
            Func<GameItem, IEnumerable<GameItem>> getNeighbors,
            Func<GameItem, bool> isRigOperational,
            Func<GameItem, bool> isValidStorageTarget,
            out List<GameItem> clusterRigs,
            out List<GameItem> outputTargets)
        {
            clusterRigs = new List<GameItem>();
            outputTargets = new List<GameItem>();
            if (start == null || !IsComputeRig(start) || getNeighbors == null) return;

            HashSet<GameItem> visitedRigs = new HashSet<GameItem>();
            HashSet<GameItem> visitedTargets = new HashSet<GameItem>();
            Queue<GameItem> queue = new Queue<GameItem>();

            visitedRigs.Add(start);
            clusterRigs.Add(start);
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                GameItem cur = queue.Dequeue();
                IEnumerable<GameItem> neighbors = getNeighbors(cur);
                if (neighbors == null) continue;

                foreach (GameItem adj in neighbors)
                {
                    if (adj == null || adj == cur) continue;

                    if (IsComputeRig(adj))
                    {
                        if (!visitedRigs.Contains(adj) && isRigOperational != null && isRigOperational(adj))
                        {
                            visitedRigs.Add(adj);
                            clusterRigs.Add(adj);
                            queue.Enqueue(adj);
                        }
                    }
                    else if (isValidStorageTarget != null && isValidStorageTarget(adj))
                    {
                        if (visitedTargets.Add(adj))
                        {
                            outputTargets.Add(adj);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Finds all writable storage targets (Storage Arrays or writable Disks) orthogonally adjacent
        /// to ANY operational Compute Rig in the connected cluster containing <paramref name="machine"/>.
        /// </summary>
        public static List<GameItem> FindAdjacentOutputTargets(GameItem machine, bool useBedtimeSnapshot = false)
        {
            return FindConnectedClusterAndTargets(machine, useBedtimeSnapshot, out _);
        }

        public static List<GameItem> FindConnectedClusterAndTargets(GameItem machine, bool useBedtimeSnapshot, out int connectedRigCount)
        {
            connectedRigCount = 0;
            if (!IsComputeRig(machine) || machine.parentInventory == null)
            {
                return new List<GameItem>();
            }

            Func<GameItem, bool> isOperational = useBedtimeSnapshot
                ? (Func<GameItem, bool>)(r => BedtimeOperationalRigs.Contains(r) || IsPoweredAndOperational(r))
                : IsPoweredAndOperational;

            CollectConnectedClusterAndTargets(
                machine,
                r => r.FindAdjacentType<GameItem>(),
                isOperational,
                IsWritableStorageTarget,
                out List<GameItem> rigs,
                out List<GameItem> targets
            );
            connectedRigCount = rigs.Count;
            return targets;
        }

        public static bool CanRunTonight(GameItem machine)
        {
            if (!IsPoweredAndOperational(machine)) return false;
            return FindAdjacentOutputTargets(machine, useBedtimeSnapshot: false).Count > 0;
        }

        public static void GetEffectiveStats(GameItem machine, int? forcedClusterCount, out int totalPerf, out int totalQual, out int clusterCount)
        {
            clusterCount = forcedClusterCount.HasValue
                ? Mathf.Clamp(forcedClusterCount.Value, 0, MAX_CLUSTER_NEIGHBORS)
                : GetClusterNeighborCount(machine);

            int modPerf = MachineryHelper.GetCurrentPerformanceBonus(machine);
            int modQual = MachineryHelper.GetCurrentQualityBonus(machine);

            totalPerf = modPerf + clusterCount * CLUSTER_PERF_PER_NEIGHBOR;
            totalQual = modQual + clusterCount * CLUSTER_QUAL_PER_NEIGHBOR;
        }

        /// <summary>
        /// Computes nightly TokenBundle using README v0.3 smooth two-segment Quality interpolation.
        /// Caps at Q3 (never produces Q4 or Q?).
        /// </summary>
        public static TokenBundle ComputeNightlyBundle(GameItem machine, int? forcedClusterCount = null)
        {
            if (!IsComputeRig(machine)) return TokenBundle.Empty;

            GetEffectiveStats(machine, forcedClusterCount, out int perf, out int qual, out _);

            int baseOut = Math.Max(10, TokenConfig.ComputeBaseOutput);
            int total = Math.Max(10, (int)Math.Round(baseOut * Math.Max(0.2, 1.0 + perf / 100.0)));

            double p1, p2, p3;
            if (qual < 0)
            {
                double negU = Math.Min(1.0, Math.Abs(qual) / 50.0);
                p1 = 0.70 + 0.25 * negU; // up to 95%
                p2 = 1.0 - p1;           // down to 5%
                p3 = 0.0;
            }
            else
            {
                double t = Math.Min(120.0, qual);
                if (t <= 50.0)
                {
                    double u = t / 50.0;
                    p1 = 0.70 - 0.60 * u;
                    p2 = 0.30 + 0.40 * u;
                    p3 = 0.20 * u;
                }
                else
                {
                    double v = (t - 50.0) / 70.0;
                    p1 = 0.10 * (1.0 - v);
                    p2 = 0.70 - 0.50 * v;
                    p3 = 0.20 + 0.60 * v;
                }
            }

            int q3 = (int)Math.Round(total * p3);
            int q1 = (int)Math.Round(total * p1);
            int q2 = total - q1 - q3;
            if (q2 < 0)
            {
                q1 = Math.Max(0, q1 + q2);
                q2 = 0;
            }
            return new TokenBundle(q1, q2, q3, 0, 0);
        }

        public static int GetTotalProduced(GameItem machine) =>
            IsComputeRig(machine) ? Math.Max(0, machine.GetTagReadonly(TOKEN_RIG_TOTAL_PRODUCED_INT).GetInt()) : 0;

        public static GameItem CreateComputeRig()
        {
            GameSlotInventory powerInv = new GameSlotInventory();
            GameGridInventory moduleGrid = new GameGridInventory(MachineHelper.DEFAULT_MODULE_BAY_CONFIG, MachineHelper.DEFAULT_MODULE_BAY_WIDTH);

            MachineryText statusText = MachineryText.Status(
                TokenConfig.Loc("ui_rig_label_power", "Power"),
                TokenConfig.Loc("ui_rig_status_no_power", "OFF")
            );
            MachineryText outputText = MachineryText.Status(
                TokenConfig.Loc("ui_rig_label_yield", "Yield"),
                TokenConfig.ComputeBaseOutput + "/night"
            );
            MachineryText clusterText = MachineryText.Status(
                TokenConfig.Loc("ui_rig_label_cluster", "Cluster"),
                "0/4"
            );

            // Panel order: 0 = power, 1 = modules (vanilla universal only), 2 = control
            PixelWindow contentWindow = MachineHelper.CreateMachineryWindow(
                canMove: true,
                MachineHelper.PowerPanel(powerInv),
                MachineHelper.Panel(TokenConfig.Loc("ui_rig_panel_modules", "Modules"), moduleGrid, "module"),
                MachineHelper.Panel(
                    TokenConfig.Loc("ui_rig_panel_control", "Compute"),
                    MachineryStack.Vertical(statusText, outputText, clusterText),
                    "control"
                )
            );

            GameItem machine = ItemDirectory.CreateEmptyItem(TokenConfig.ItemIdTokenComputeRig)
                .SetContentWindow(contentWindow);
            TokenConfig.ApplyModSprite(machine, SPRITE_IDLE);
            TokenConfig.EnsureShape(machine, RIG_WIDTH, RIG_HEIGHT);

            machine.name = TokenConfig.Loc("item_token_rig_name", "Token Compute Rig");
            machine.shortDescription = TokenConfig.Loc(
                "item_token_rig_desc_v3",
                "2x4 modular inference rig. Accepts vanilla Universal modules only; Quality smoothly raises Q1/Q2/Q3 ratio (caps at Q3). Adjacent powered rigs form a connected cluster (+15% Perf, +12% Qual per neighbor, max 4) and route overnight output to any storage array or writable disk touching the cluster."
            );
            machine.flavorText = TokenConfig.Loc("item_token_rig_flavor", "Hums all night turning station electricity into Tokens.");
            machine.unitValue = 680L;

            machine.EnableTag("CONTAINER_TAG");
            machine.EnableTag("manufacture");
            machine.EnableTag("STANDARD_MACHINE_TAG");
            machine.EnableTag(TOKEN_COMPUTE_RIG_TAG);

            MachineryHelper.InitMachinery(machine, TokenConfig.ComputeBasePower);
            MachineHelper.SetupBatterySlot(powerInv, machine);

            void RefreshStatus()
            {
                bool powered = MachineHelper.CanPower(machine, powerInv);
                GetEffectiveStats(machine, null, out _, out _, out int cluster);
                TokenBundle bundle = ComputeNightlyBundle(machine, cluster);
                int draw = MachineryHelper.GetMachinePowerUsage(machine);

                statusText.SetStatus(
                    TokenConfig.Loc("ui_rig_label_power", "Power"),
                    powered
                        ? TokenConfig.Loc("ui_rig_status_online", "ON ({0}kJ)", draw)
                        : TokenConfig.Loc("ui_rig_status_no_power", "NO PWR ({0}kJ)", draw)
                );
                outputText.SetStatus(
                    TokenConfig.Loc("ui_rig_label_yield", "Yield"),
                    $"+{bundle.Total} ({TokenQuality.GetGradeShortName(TokenQuality.ComputeTrueGrade(bundle))})"
                );
                clusterText.SetStatus(
                    TokenConfig.Loc("ui_rig_label_cluster", "Cluster"),
                    $"{cluster}/{MAX_CLUSTER_NEIGHBORS}"
                );

                TokenConfig.ApplyModSprite(machine, powered ? SPRITE_ON : SPRITE_IDLE);
                TokenConfig.EnsureShape(machine, RIG_WIDTH, RIG_HEIGHT);
                machine.Validate();
            }

            // Vanilla Universal modules ONLY
            MachineHelper.SetupModuleBay(moduleGrid, machine, onChanged: RefreshStatus, allowedModuleTypes: new[] { ModuleHelper.MODULE_TYPE_UNIVERSAL });

            powerInv.onSlotAddItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(
                powerInv.onSlotAddItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)((_, __, ___) => RefreshStatus())
            );
            powerInv.onSlotRemoveItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(
                powerInv.onSlotRemoveItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)((_, __, ___) => RefreshStatus())
            );

            // Snapshot cluster count & operational membership BEFORE any rig draws power in onCycleEndSlotItemFunc
            machine.onCycleEndEarlySlotItemFunc = (curItem, _, __) =>
            {
                if (!IsPoweredAndOperational(curItem))
                {
                    curItem.ModifyTag(TOKEN_RIG_PENDING_CLUSTER_INT, s => s.Enable().SetInt(-1));
                    return;
                }
                BedtimeOperationalRigs.Add(curItem);
                int cluster = GetClusterNeighborCount(curItem);
                curItem.ModifyTag(TOKEN_RIG_PENDING_CLUSTER_INT, s => s.Enable().SetInt(cluster));
            };

            machine.onCycleEndSlotItemFunc = (curItem, _, __) =>
            {
                if (!GeneralHelper.IsItemOwned(curItem) || curItem.IsTag("BROKEN_MACHINE_TAG"))
                {
                    return;
                }

                int snapshotCluster = curItem.GetTagReadonly(TOKEN_RIG_PENDING_CLUSTER_INT).GetInt();
                curItem.ModifyTag(TOKEN_RIG_PENDING_CLUSTER_INT, s => s.Enable().SetInt(-1));

                List<GameItem> targets = FindAdjacentOutputTargets(curItem, useBedtimeSnapshot: true);
                if (targets.Count == 0)
                {
                    RefreshStatus();
                    return;
                }

                if (MachineHelper.TryDrawCyclePower(curItem, powerInv))
                {
                    int effectiveCluster = snapshotCluster >= 0 ? snapshotCluster : 0;
                    TokenBundle produced = ComputeNightlyBundle(curItem, effectiveCluster);
                    TokenBundle stored = DistributeWaterFill(produced, targets);
                    int lost = produced.Total - stored.Total;

                    TokenRelayState.RecordRigProduction(stored.Total, lost);

                    int nextTotal = GetTotalProduced(curItem) + stored.Total;
                    curItem.ModifyTag(TOKEN_RIG_TOTAL_PRODUCED_INT, s => s.Enable().SetInt(nextTotal));

                    MachineHelper.OnMachineActioned(curItem, moduleGrid);
                }

                RefreshStatus();
            };

            machine.onLoaded = (Action<GameItem>)Delegate.Combine(machine.onLoaded, (Action<GameItem>)(loaded =>
            {
                loaded.EnableTag("CONTAINER_TAG");
                loaded.EnableTag("STANDARD_MACHINE_TAG");
                loaded.EnableTag(TOKEN_COMPUTE_RIG_TAG);
                MachineHelper.LoadUpgrade(loaded);
                ModuleEffectHelper.ComputeAllModuleTempStat(moduleGrid.childItems);
                ModuleHelper.ComputeModuleEffect(moduleGrid, null, loaded);
                ModuleHelper.ApplyBasicModuleEffect(moduleGrid, null, loaded);
                MachineryHelper.UpdatePowerUsageProcessTypeMachine(loaded);
                RefreshStatus();
            }));

            AudioHelper.InitMetalMachine(machine);
            RefreshStatus();
            return machine;
        }

        /// <summary>
        /// Water-filling distribution across orthogonally adjacent writable targets (Arrays or writable Disks).
        /// Splits evenly across active targets; any overflow from full targets cascades into remaining non-full targets.
        /// </summary>
        public static TokenBundle DistributeWaterFill(TokenBundle incoming, List<GameItem> targets)
        {
            if (incoming.IsEmpty || targets == null || targets.Count == 0) return TokenBundle.Empty;

            TokenBundle remaining = incoming;
            TokenBundle totalStored = TokenBundle.Empty;
            List<GameItem> active = new List<GameItem>(targets);

            int safety = 16;
            while (!remaining.IsEmpty && active.Count > 0 && safety-- > 0)
            {
                int n = active.Count;
                int baseShare = remaining.Total / n;
                int extra = remaining.Total % n;
                List<GameItem> nextActive = new List<GameItem>();
                bool anyProgress = false;

                for (int i = 0; i < n; i++)
                {
                    if (remaining.IsEmpty) break;
                    GameItem target = active[i];
                    int free = GetTargetFreeSpace(target);
                    if (free <= 0) continue;

                    int want = baseShare + (i < extra ? 1 : 0);
                    if (want <= 0) want = 1;
                    int toSend = Math.Min(want, Math.Min(free, remaining.Total));
                    if (toSend <= 0) continue;

                    TokenBundle slice = TokenQuality.ExtractProportional(remaining, toSend);
                    TokenBundle accepted = DepositIntoTarget(target, slice);
                    if (!accepted.IsEmpty)
                    {
                        remaining = remaining - accepted;
                        totalStored = totalStored + accepted;
                        anyProgress = true;
                    }

                    if (GetTargetFreeSpace(target) > 0)
                    {
                        nextActive.Add(target);
                    }
                }

                if (!anyProgress) break;
                active = nextActive;
            }

            return totalStored;
        }

        private static int GetTargetFreeSpace(GameItem target)
        {
            if (TokenStorageArrayHelper.IsStorageArray(target))
            {
                return TokenStorageArrayHelper.GetTotalFreeSpace(target);
            }
            if (TokenMediaHelper.IsWritableMedia(target))
            {
                return TokenMediaHelper.GetFreeSpace(target);
            }
            return 0;
        }

        private static TokenBundle DepositIntoTarget(GameItem target, TokenBundle slice)
        {
            if (TokenStorageArrayHelper.IsStorageArray(target))
            {
                return TokenStorageArrayHelper.DepositTokens(target, slice);
            }
            if (TokenMediaHelper.IsWritableMedia(target))
            {
                return TokenMediaHelper.AddTokens(target, slice);
            }
            return TokenBundle.Empty;
        }

        public static void AppendTooltip(RichTextBuilder builder, GameItem item)
        {
            if (!IsComputeRig(item)) return;

            GetEffectiveStats(item, null, out int perf, out int qual, out int cluster);
            TokenBundle projected = ComputeNightlyBundle(item, cluster);
            TokenGrade naturalGrade = TokenQuality.ComputeTrueGrade(projected);
            double purity = TokenQuality.ComputePurityScore(projected);
            bool powered = IsPoweredAndOperational(item);
            List<GameItem> adjTargets = FindConnectedClusterAndTargets(item, useBedtimeSnapshot: false, out int clusterSize);

            builder.AddLine(
                TokenConfig.Loc(
                    "tooltip_rig_yield_v3",
                    "Projected Nightly Output: +{0} Tokens ({1}, S={2})",
                    projected.Total,
                    TokenQuality.GetGradeName(naturalGrade),
                    purity.ToString("0.00")
                ),
                ignoreEmpty: true,
                RenderHandler.ColorPalette.LightGreen
            );
            builder.AddLine(
                TokenConfig.Loc("tooltip_rig_ratio_v3", "Breakdown: Q3:{0} | Q2:{1} | Q1:{2} (Perf {3}%, Qual {4}%)", projected.q3, projected.q2, projected.q1, perf, qual),
                ignoreEmpty: true,
                RenderHandler.ColorPalette.LightTurquoise
            );
            builder.AddLine(
                TokenConfig.Loc("tooltip_rig_cluster_v3", "Cluster Neighbors: {0}/{1} powered rig(s) (+{2}% Perf, +{3}% Qual)", cluster, MAX_CLUSTER_NEIGHBORS, cluster * CLUSTER_PERF_PER_NEIGHBOR, cluster * CLUSTER_QUAL_PER_NEIGHBOR),
                ignoreEmpty: true,
                cluster > 0 ? RenderHandler.ColorPalette.LightCyan : RenderHandler.ColorPalette.Gray
            );

            if (GeneralHelper.IsItemOwned(item))
            {
                if (!powered)
                {
                    builder.AddLine(
                        TokenConfig.Loc("tooltip_rig_power_off", "Power Missing: Insert a charged battery or converter to run tonight."),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightOrange
                    );
                }
                else if (adjTargets.Count == 0)
                {
                    builder.AddLine(
                        TokenConfig.Loc("tooltip_rig_no_target", "NO OUTPUT TARGET: Place orthogonally adjacent to a Token Storage Array or writable disk!"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightRed
                    );
                }
                else
                {
                    builder.AddLine(
                        TokenConfig.Loc("tooltip_rig_targets_ok", "Output Ready: Cluster ({0} rig(s)) linked to {1} storage target(s).", Math.Max(1, clusterSize), adjTargets.Count),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightBlue
                    );
                }
            }

            int total = GetTotalProduced(item);
            if (total > 0)
            {
                builder.AddLine(
                    TokenConfig.Loc("tooltip_rig_total", "Lifetime Produced: {0} Tokens", total),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightTurquoise
                );
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using HarmonyLib;
using TokenShop;
using IoDirectory = System.IO.Directory;

namespace TokenShop.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;
        private static readonly List<string> _failures = new List<string>();
        private static string _repoRoot;
        private static string _gameDir;

        private static int Main(string[] args)
        {
            _repoRoot = args.Length > 0 && IoDirectory.Exists(args[0])
                ? Path.GetFullPath(args[0])
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
            _gameDir = args.Length > 1 && IoDirectory.Exists(args[1])
                ? Path.GetFullPath(args[1])
                : @"D:\Steam\steamapps\common\Probably Stolen";

            Console.WriteLine($"[TokenShop.Tests] RepoRoot: {_repoRoot}");
            Console.WriteLine($"[TokenShop.Tests] GameDir : {_gameDir}");
            InstallUnityTestShims();
            Console.WriteLine();

            RunSuite("1. Manifest & Asset Integrity (XML + 26 PNG Dimensions + Deployment)", RunManifestAndAssetTests);
            RunSuite("2. Localization Key & Placeholder Audit (zh.csv / en.csv)", RunLocalizationAuditTests);
            RunSuite("3. Harmony Patch & Game API Contract Verification", RunHarmonyContractTests);
            RunSuite("4. TokenQuality & TokenBundle Core Math", RunTokenQualityTests);
            RunSuite("5. TokenMediaHelper (Flash Chip / Std Disk / Ent Disk / Mixing / Fake Labels)", RunTokenMediaTests);
            RunSuite("6. TokenAccountHelper (6 Account Types / Valuation / Toggle / Ban / Heat)", RunTokenAccountTests);
            RunSuite("7. TokenComputeRigHelper (Quality Curve / Perf Scaling / Water-Filling)", RunTokenComputeRigTests);
            RunSuite("8. TokenStorageArrayHelper (Upgrades / Connected-Vessels Auto-Equalization)", RunTokenStorageArrayTests);
            RunSuite("9. TokenClients & TokenRelayState Rules", RunBayClientRelayTests);

            Console.WriteLine("============================================================");
            Console.WriteLine($"TOTAL: {_passed + _failed} | PASSED: {_passed} | FAILED: {_failed}");
            if (_failures.Count > 0)
            {
                Console.WriteLine("\nFAILURES:");
                foreach (string f in _failures)
                {
                    Console.WriteLine("  - " + f);
                }
            }
            Console.WriteLine("============================================================");
            return _failed == 0 ? 0 : 1;
        }

        private static void RunSuite(string name, Action suite)
        {
            Console.WriteLine($"=== {name} ===");
            int beforePass = _passed;
            int beforeFail = _failed;
            try
            {
                suite();
            }
            catch (Exception ex)
            {
                Fail(name + " (unhandled exception)", ex.ToString());
            }
            Console.WriteLine($"--- Suite result: +{_passed - beforePass} passed, +{_failed - beforeFail} failed ---\n");
        }

        private static void Test(string name, Action body)
        {
            try
            {
                body();
                _passed++;
                Console.WriteLine($"  [PASS] {name}");
            }
            catch (Exception ex)
            {
                string topFrame = ex.StackTrace?.Split('\n').FirstOrDefault()?.Trim() ?? "";
                Fail(name, $"{ex.Message} @ {topFrame}");
            }
        }

        private static void Fail(string name, string reason)
        {
            _failed++;
            string msg = $"{name}: {reason}";
            _failures.Add(msg);
            Console.WriteLine($"  [FAIL] {msg}");
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void AssertEqual<T>(T expected, T actual, string message = "")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception($"{message} Expected <{expected}>, got <{actual}>.");
            }
        }

        private static void AssertApprox(double expected, double actual, double eps, string message = "")
        {
            if (Math.Abs(expected - actual) > eps)
            {
                throw new Exception($"{message} Expected <{expected:F6}> +/- {eps}, got <{actual:F6}>.");
            }
        }

        private static void InstallUnityTestShims()
        {
            // Disable Unity native DebugLogHandler so missing sprites/logs in offline test mode don't trigger Unity native ECalls
            try
            {
                UnityEngine.Debug.unityLogger.logEnabled = false;
            }
            catch
            {
                // Ignore if UnityEngine.Debug static ctor touches native engine
            }
        }

        private sealed class TestGameItem : GameItem
        {
            public TestGameItem(string id) : base(id, null)
            {
            }
            public override void Destroy() { }
            public override void Validate() { }
        }

        private static GameItem CreateBareMedia(TokenMediaKind kind, int cap, int basePrice, TokenBundle bundle)
        {
            string id = kind == TokenMediaKind.FlashChip ? TokenConfig.ItemIdFlashChip
                : kind == TokenMediaKind.EnterpriseDisk ? TokenConfig.ItemIdDiskEnterprise
                : TokenConfig.ItemIdDiskStandard;
            GameItem item = new TestGameItem(id);
            item.EnableTag(TokenMediaHelper.TOKEN_MEDIA_TAG);
            item.ModifyTag(TokenMediaHelper.TOKEN_MEDIA_KIND_INT, s => s.Enable().SetInt((int)kind));
            item.ModifyTag(TokenMediaHelper.TOKEN_MEDIA_CAP_INT, s => s.Enable().SetInt(cap));
            item.ModifyTag(TokenMediaHelper.TOKEN_MEDIA_BASE_PRICE_INT, s => s.Enable().SetInt(basePrice));
            TokenMediaHelper.SetBundle(item, bundle, preserveCustomLabel: false, clearAnalyzed: true);
            return item;
        }

        private static GameItem CreateBareAccount(string typeId, int days, int heat = 0, bool enabled = true)
        {
            TokenAccountSpec spec = TokenAccountHelper.GetSpec(typeId);
            GameItem item = new TestGameItem(TokenConfig.ItemIdTokenAccount);
            item.EnableTag(TokenAccountHelper.TOKEN_ACCOUNT_TAG);
            item.EnableTag("CONFIGURE_TAG");
            item.ModifyTag(TokenAccountHelper.TOKEN_ACC_TYPE_STRING, s => s.Enable().SetString(spec.typeId));
            item.ModifyTag(TokenAccountHelper.TOKEN_ACC_DAYS_LEFT_INT, s => s.Enable().SetInt(days));
            item.ModifyTag(TokenAccountHelper.TOKEN_ACC_DAYS_MAX_INT, s => s.Enable().SetInt(Math.Max(1, days)));
            item.ModifyTag(TokenAccountHelper.TOKEN_ACC_TOTAL_PRODUCED_INT, s => s.Enable().SetInt(0));
            item.ModifyTag(TokenAccountHelper.TOKEN_ACC_BANNED_BOOL, s => s.Enable().SetBool(false));
            item.ModifyTag(TokenAccountHelper.TOKEN_ACC_ENABLED_BOOL, s => s.Enable().SetBool(enabled));
            item.ModifyTag(TokenAccountHelper.TOKEN_ACC_PENDING_HEAT_INT, s => s.Enable().SetInt(-1));
            if (heat > 0) StolenHelper.SetHeat(item, heat);
            TokenAccountHelper.RefreshAccountState(item);
            return item;
        }

        // =========================================================================
        // 1. Manifest & Asset Integrity
        // =========================================================================
        private static void RunManifestAndAssetTests()
        {
            Test("manifest.xml valid structure, version 0.3.0, and empty Capabilities", () =>
            {
                string path = Path.Combine(_repoRoot, "manifest.xml");
                AssertTrue(File.Exists(path), "manifest.xml not found");
                XDocument doc = XDocument.Load(path);
                XElement root = doc.Root;
                AssertEqual("Manifest", root?.Name.LocalName, "Root element");
                AssertEqual(TokenConfig.ModId, root.Element("ID")?.Value, "Mod ID");
                AssertEqual("0.3.0", root.Element("ModVersion")?.Value, "ModVersion");
                AssertEqual("TokenShop.dll", root.Element("Assemblies")?.Element("Assembly")?.Value, "Assembly entry");
                XElement caps = root.Element("Capabilities");
                AssertTrue(caps != null && !caps.HasElements && string.IsNullOrWhiteSpace(caps.Value), "Capabilities must be empty");
            });

            Test("All 26 sprites exist, have valid PNG headers, and exact 16px/cell dimensions", () =>
            {
                string texDir = Path.Combine(_repoRoot, "Textures", "Items");
                AssertTrue(IoDirectory.Exists(texDir), "Textures/Items dir missing");

                var expectedSprites = new Dictionary<string, (int w, int h)>(StringComparer.OrdinalIgnoreCase)
                {
                    ["token_acc_black"] = (32, 32),
                    ["token_acc_blue"] = (32, 32),
                    ["token_acc_blackpink"] = (32, 32),
                    ["token_acc_rainbow"] = (32, 32),
                    ["token_acc_white"] = (32, 32),
                    ["token_acc_orange"] = (32, 32),
                    ["token_account_expired"] = (32, 32),
                    ["token_account_banned"] = (32, 32),
                    ["token_paused_overlay"] = (32, 32),
                    ["token_compute_rig_idle"] = (32, 64),
                    ["token_compute_rig_on"] = (32, 64),
                    ["token_storage_array"] = (48, 48),
                    ["token_flash_chip"] = (16, 16),
                    ["token_flash_chip_empty"] = (16, 16),
                    ["token_disk_std_empty"] = (16, 32),
                    ["token_disk_std_q1"] = (16, 32),
                    ["token_disk_std_q2"] = (16, 32),
                    ["token_disk_std_q3"] = (16, 32),
                    ["token_disk_std_q4"] = (16, 32),
                    ["token_disk_std_qx"] = (16, 32),
                    ["token_disk_ent_empty"] = (32, 32),
                    ["token_disk_ent_q1"] = (32, 32),
                    ["token_disk_ent_q2"] = (32, 32),
                    ["token_disk_ent_q3"] = (32, 32),
                    ["token_disk_ent_q4"] = (32, 32),
                    ["token_disk_ent_qx"] = (32, 32)
                };

                byte[] pngSig = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
                var issues = new List<string>();
                foreach (var kv in expectedSprites)
                {
                    string file = Path.Combine(texDir, kv.Key + ".png");
                    if (!File.Exists(file))
                    {
                        issues.Add($"Missing {kv.Key}.png");
                        continue;
                    }
                    byte[] header = new byte[24];
                    using (var fs = File.OpenRead(file))
                    {
                        if (fs.Read(header, 0, 24) != 24 || !header.Take(8).SequenceEqual(pngSig))
                        {
                            issues.Add($"Invalid PNG {kv.Key}.png");
                            continue;
                        }
                    }
                    int w = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                    int h = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
                    if (w != kv.Value.w || h != kv.Value.h)
                    {
                        issues.Add($"{kv.Key}.png is {w}x{h}, expected {kv.Value.w}x{kv.Value.h}");
                    }
                }
                AssertTrue(issues.Count == 0, string.Join("; ", issues));
            });

            Test("Deployed Mod folder exists in GameDir\\Mods\\TokenShop with DLL, manifest, loc, 26 textures", () =>
            {
                string deployDir = Path.Combine(_gameDir, "Mods", "TokenShop");
                AssertTrue(IoDirectory.Exists(deployDir), $"Deploy dir not found: {deployDir}");
                AssertTrue(File.Exists(Path.Combine(deployDir, "TokenShop.dll")), "Deployed TokenShop.dll missing");
                AssertTrue(File.Exists(Path.Combine(deployDir, "manifest.xml")), "Deployed manifest.xml missing");
                AssertTrue(File.Exists(Path.Combine(deployDir, "Localization", "zh.csv")), "Deployed zh.csv missing");
                AssertTrue(File.Exists(Path.Combine(deployDir, "Localization", "en.csv")), "Deployed en.csv missing");
                int pngCount = IoDirectory.GetFiles(Path.Combine(deployDir, "Textures", "Items"), "*.png").Length;
                AssertTrue(pngCount >= 26, $"Expected >=26 deployed PNGs, got {pngCount}");
            });
        }

        // =========================================================================
        // 2. Localization Key & Placeholder Audit
        // =========================================================================
        private static Dictionary<string, string> ParseLocCsv(string path, out List<string> duplicates)
        {
            duplicates = new List<string>();
            var dict = new Dictionary<string, string>(StringComparer.Ordinal);
            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                if (i == 0 && (line.StartsWith("Key,", StringComparison.OrdinalIgnoreCase) || line.StartsWith("key,", StringComparison.OrdinalIgnoreCase)))
                    continue;

                int comma = line.IndexOf(',');
                if (comma <= 0) continue;
                string key = line.Substring(0, comma).Trim().Trim('"');
                string val = line.Substring(comma + 1).Trim();
                if (val.Length >= 2 && val[0] == '"' && val[val.Length - 1] == '"')
                {
                    val = val.Substring(1, val.Length - 2).Replace("\"\"", "\"");
                }
                if (dict.ContainsKey(key)) duplicates.Add(key);
                dict[key] = val;
            }
            return dict;
        }

        private static HashSet<int> ExtractPlaceholders(string text)
        {
            var set = new HashSet<int>();
            foreach (Match m in Regex.Matches(text ?? "", @"\{(\d+)(?:[:][^}]*)?\}"))
            {
                if (int.TryParse(m.Groups[1].Value, out int idx)) set.Add(idx);
            }
            return set;
        }

        private static void RunLocalizationAuditTests()
        {
            string enPath = Path.Combine(_repoRoot, "Localization", "en.csv");
            string zhPath = Path.Combine(_repoRoot, "Localization", "zh.csv");
            var en = ParseLocCsv(enPath, out var enDupes);
            var zh = ParseLocCsv(zhPath, out var zhDupes);

            Test("No duplicate keys in en.csv and zh.csv", () =>
            {
                AssertTrue(enDupes.Count == 0, "Duplicate keys in en.csv: " + string.Join(", ", enDupes));
                AssertTrue(zhDupes.Count == 0, "Duplicate keys in zh.csv: " + string.Join(", ", zhDupes));
            });

            Test("en.csv and zh.csv have matching key sets and placeholder indices", () =>
            {
                var missingInZh = en.Keys.Except(zh.Keys).ToList();
                var missingInEn = zh.Keys.Except(en.Keys).ToList();
                AssertTrue(missingInZh.Count == 0, "Keys in en.csv missing from zh.csv: " + string.Join(", ", missingInZh));
                AssertTrue(missingInEn.Count == 0, "Keys in zh.csv missing from en.csv: " + string.Join(", ", missingInEn));

                var mismatches = new List<string>();
                foreach (string key in en.Keys)
                {
                    var pEn = ExtractPlaceholders(en[key]);
                    var pZh = ExtractPlaceholders(zh[key]);
                    if (!pEn.SetEquals(pZh))
                    {
                        mismatches.Add($"{key} (en:{{{string.Join(",", pEn)}}} vs zh:{{{string.Join(",", pZh)}}})");
                    }
                }
                AssertTrue(mismatches.Count == 0, "Placeholder mismatches: " + string.Join("; ", mismatches));
            });

            Test("Every TokenConfig.Loc(\"key\", ...) in src/*.cs exists in both en.csv and zh.csv", () =>
            {
                string srcDir = Path.Combine(_repoRoot, "src");
                var locRegex = new Regex(@"TokenConfig\.Loc\(\s*""([^""]+)""", RegexOptions.Compiled);
                var missingEn = new SortedSet<string>();
                var missingZh = new SortedSet<string>();
                int totalKeysChecked = 0;

                foreach (string cs in IoDirectory.GetFiles(srcDir, "*.cs"))
                {
                    string text = File.ReadAllText(cs);
                    foreach (Match m in locRegex.Matches(text))
                    {
                        string key = m.Groups[1].Value;
                        totalKeysChecked++;
                        if (!en.ContainsKey(key)) missingEn.Add($"{key} ({Path.GetFileName(cs)})");
                        if (!zh.ContainsKey(key)) missingZh.Add($"{key} ({Path.GetFileName(cs)})");
                    }
                }

                foreach (string typeId in TokenAccountHelper.AllTypeIds)
                {
                    var spec = TokenAccountHelper.GetSpec(typeId);
                    if (!en.ContainsKey(spec.locNameKey)) missingEn.Add(spec.locNameKey);
                    if (!zh.ContainsKey(spec.locNameKey)) missingZh.Add(spec.locNameKey);
                    if (!en.ContainsKey(spec.locLogoHintKey)) missingEn.Add(spec.locLogoHintKey);
                    if (!zh.ContainsKey(spec.locLogoHintKey)) missingZh.Add(spec.locLogoHintKey);
                }

                AssertTrue(totalKeysChecked > 0, "No TokenConfig.Loc calls found");
                AssertTrue(missingEn.Count == 0, "Keys missing in en.csv: " + string.Join(", ", missingEn));
                AssertTrue(missingZh.Count == 0, "Keys missing in zh.csv: " + string.Join(", ", missingZh));
            });
        }

        // =========================================================================
        // 3. Harmony Patch & Game API Contract Verification
        // =========================================================================
        private static void RunHarmonyContractTests()
        {
            Assembly modAsm = typeof(TokenModEntry).Assembly;

            Test("TokenModEntry implements IMod and has Init/OnEnable/OnDisable", () =>
            {
                AssertTrue(typeof(IMod).IsAssignableFrom(typeof(TokenModEntry)), "TokenModEntry does not implement IMod");
                AssertTrue(typeof(TokenModEntry).GetMethod("Init") != null, "Missing Init");
                AssertTrue(typeof(TokenModEntry).GetMethod("OnEnable") != null, "Missing OnEnable");
                AssertTrue(typeof(TokenModEntry).GetMethod("OnDisable") != null, "Missing OnDisable");
            });

            var patchTypes = modAsm.GetTypes()
                .Where(t => t.GetCustomAttributes<HarmonyPatch>(false).Any())
                .ToList();

            Test($"Discovered all HarmonyPatch classes ({patchTypes.Count} found)", () =>
            {
                AssertEqual(15, patchTypes.Count, "Expected 15 HarmonyPatch classes");
            });

            foreach (Type pt in patchTypes)
            {
                Test($"HarmonyPatch contract: {pt.Name}", () =>
                {
                    var attrs = pt.GetCustomAttributes<HarmonyPatch>(false).ToList();
                    Type targetType = attrs.Select(a => a.info.declaringType).FirstOrDefault(t => t != null);
                    string methodName = attrs.Select(a => a.info.methodName).FirstOrDefault(n => !string.IsNullOrEmpty(n));
                    Type[] argTypes = attrs.Select(a => a.info.argumentTypes).FirstOrDefault(a => a != null);

                    AssertTrue(targetType != null, $"Could not resolve declaringType on {pt.Name}");
                    AssertTrue(!string.IsNullOrEmpty(methodName), $"Could not resolve methodName on {pt.Name}");

                    BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
                    MethodInfo targetMethod;
                    if (argTypes != null)
                    {
                        targetMethod = targetType.GetMethod(methodName, flags, null, argTypes, null);
                    }
                    else
                    {
                        var matches = targetType.GetMethods(flags).Where(m => m.Name == methodName).ToList();
                        AssertTrue(matches.Count == 1, $"Expected 1 method {targetType.Name}.{methodName}, found {matches.Count}");
                        targetMethod = matches[0];
                    }
                    AssertTrue(targetMethod != null, $"Target method {targetType.Name}.{methodName} not found in Assembly-CSharp!");

                    var targetParams = targetMethod.GetParameters().ToDictionary(p => p.Name, p => p.ParameterType);

                    foreach (string hookName in new[] { "Prefix", "Postfix" })
                    {
                        MethodInfo hook = pt.GetMethod(hookName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                        if (hook == null) continue;

                        if (hookName == "Prefix")
                        {
                            AssertTrue(hook.ReturnType == typeof(void) || hook.ReturnType == typeof(bool),
                                $"Prefix {pt.Name}.{hookName} invalid return type {hook.ReturnType}");
                        }

                        foreach (ParameterInfo hp in hook.GetParameters())
                        {
                            Type hpType = hp.ParameterType.IsByRef ? hp.ParameterType.GetElementType() : hp.ParameterType;
                            if (hp.Name == "__instance")
                            {
                                AssertTrue(!targetMethod.IsStatic, $"{pt.Name}.{hookName} uses __instance on static method");
                                AssertTrue(hpType.IsAssignableFrom(targetType), $"__instance type mismatch: {hpType} vs {targetType}");
                            }
                            else if (hp.Name == "__result")
                            {
                                AssertTrue(targetMethod.ReturnType != typeof(void), $"{pt.Name}.{hookName} uses __result on void method");
                                AssertTrue(hpType.IsAssignableFrom(targetMethod.ReturnType), $"__result type mismatch: {hpType} vs {targetMethod.ReturnType}");
                            }
                            else if (!hp.Name.StartsWith("__"))
                            {
                                AssertTrue(targetParams.ContainsKey(hp.Name),
                                    $"{pt.Name}.{hookName} param '{hp.Name}' does NOT exist on {targetType.Name}.{methodName}({string.Join(", ", targetParams.Keys)})!");
                                Type expectedParamType = targetParams[hp.Name];
                                if (expectedParamType.IsByRef) expectedParamType = expectedParamType.GetElementType();
                                AssertTrue(hpType.IsAssignableFrom(expectedParamType),
                                    $"{pt.Name}.{hookName} param '{hp.Name}' type mismatch: hook has {hpType.Name}, target has {expectedParamType.Name}");
                            }
                        }
                    }
                });
            }
        }

        // =========================================================================
        // 4. TokenQuality & TokenBundle Core Math
        // =========================================================================
        private static void RunTokenQualityTests()
        {
            Test("TokenBundle clamps negatives, computes Total, QxRatio, Overt/Covert contraband", () =>
            {
                var b = new TokenBundle(-5, 10, 20, 0, 30);
                AssertEqual(0, b.q1, "Negative q1 clamped");
                AssertEqual(60, b.Total, "Total");
                AssertTrue(!b.IsEmpty, "Not empty");
                AssertTrue(b.qx == 0, "No Q?");

                var overtExact = new TokenBundle(0, 75, 0, 25, 0);
                AssertApprox(0.25, overtExact.QxRatio, 1e-9, "25% ratio");
                AssertTrue(overtExact.IsOvertContraband, "25% must be overt");
                AssertTrue(!overtExact.IsCovertContraband, "25% must not be covert");

                var covert = new TokenBundle(0, 76, 0, 24, 0);
                AssertTrue(!covert.IsOvertContraband, "24% must not be overt");
                AssertTrue(covert.IsCovertContraband, "24% must be covert");

                var sum = overtExact + covert;
                AssertEqual(151, sum.q2, "Sum q2");
                AssertEqual(49, sum.qx, "Sum qx");
                var diff = covert - overtExact;
                AssertEqual(1, diff.q2, "Diff q2");
                AssertEqual(0, diff.qx, "Diff qx floored at 0");
            });

            Test("ComputePurityScore & ComputeTrueGrade exact thresholds + Q4 requirement", () =>
            {
                AssertEqual(TokenGrade.None, TokenQuality.ComputeTrueGrade(TokenBundle.Empty), "Empty grade");
                AssertEqual(TokenGrade.Q1_Low, TokenQuality.ComputeTrueGrade(new TokenBundle(100, 0, 0, 0, 0)), "Pure Q1");
                AssertEqual(TokenGrade.Q2_Standard, TokenQuality.ComputeTrueGrade(new TokenBundle(50, 50, 0, 0, 0)), "1.50 -> Q2");
                AssertEqual(TokenGrade.Q1_Low, TokenQuality.ComputeTrueGrade(new TokenBundle(51, 49, 0, 0, 0)), "1.49 -> Q1");
                AssertEqual(TokenGrade.Q3_Full, TokenQuality.ComputeTrueGrade(new TokenBundle(0, 50, 50, 0, 0)), "2.50 -> Q3");
                AssertEqual(TokenGrade.Q3_Full, TokenQuality.ComputeTrueGrade(new TokenBundle(0, 0, 0, 100, 0)), "Pure Q? weighted as 3.0 -> Q3");
                AssertEqual(TokenGrade.Q4_Flagship, TokenQuality.ComputeTrueGrade(new TokenBundle(0, 0, 50, 0, 50)), "3.50 with q4>0 -> Q4");
                AssertEqual(TokenGrade.Q3_Full, TokenQuality.ComputeTrueGrade(new TokenBundle(0, 0, 51, 0, 49)), "3.49 -> Q3");
            });

            Test("ComputeTrueTokenValue & ComputeDisplayTokenValue pricing & legal blending arbitrage", () =>
            {
                AssertEqual(0L, TokenQuality.ComputeTrueTokenValue(TokenBundle.Empty), "Empty value");
                AssertEqual(60L, TokenQuality.ComputeTrueTokenValue(new TokenBundle(100, 0, 0, 0, 0)), "100 Q1 = 60");
                AssertEqual(100L, TokenQuality.ComputeTrueTokenValue(new TokenBundle(0, 100, 0, 0, 0)), "100 Q2 = 100");
                AssertEqual(155L, TokenQuality.ComputeTrueTokenValue(new TokenBundle(0, 0, 100, 0, 0)), "100 Q3 = 155");
                AssertEqual(155L, TokenQuality.ComputeTrueTokenValue(new TokenBundle(0, 0, 0, 100, 0)), "100 Q? = 155");
                AssertEqual(240L, TokenQuality.ComputeTrueTokenValue(new TokenBundle(0, 0, 0, 0, 100)), "100 Q4 = 240");

                // 50% Q4 + 50% Q3 legal flagship blend: true 197.5->198, display 240
                var blend = new TokenBundle(0, 0, 50, 0, 50);
                AssertEqual(TokenGrade.Q4_Flagship, TokenQuality.ComputeTrueGrade(blend), "50/50 Q4+Q3 is legal Q4");
                AssertEqual(198L, TokenQuality.ComputeTrueTokenValue(blend), "50/50 true value");
                AssertEqual(240L, TokenQuality.ComputeDisplayTokenValue(blend, TokenGrade.Q4_Flagship), "50/50 display value");
            });

            Test("ExtractProportional strict integer conservation (edge cases + 200 randomized tests)", () =>
            {
                var src = new TokenBundle(33, 33, 33, 0, 1);
                AssertEqual(0, TokenQuality.ExtractProportional(src, 0).Total, "Extract 0");
                AssertEqual(src.Total, TokenQuality.ExtractProportional(src, 999).Total, "Extract >= total");

                var rng = new Random(42);
                for (int i = 0; i < 200; i++)
                {
                    var bundle = new TokenBundle(rng.Next(0, 500), rng.Next(0, 500), rng.Next(0, 500), rng.Next(0, 500), rng.Next(0, 500));
                    if (bundle.Total == 0) continue;
                    int req = rng.Next(1, bundle.Total + 1);
                    TokenBundle extracted = TokenQuality.ExtractProportional(bundle, req);
                    AssertEqual(req, extracted.Total, $"Iter {i}: total conservation");
                    for (int b = 0; b < 5; b++)
                    {
                        AssertTrue(extracted.GetByBand(b) <= bundle.GetByBand(b), $"Iter {i} band {b} exceeded source");
                        AssertTrue(extracted.GetByBand(b) >= 0, $"Iter {i} band {b} negative");
                    }
                    TokenBundle remainder = bundle - extracted;
                    AssertEqual(bundle.Total, extracted.Total + remainder.Total, $"Iter {i}: split+remainder == original");
                }
            });
        }

        // =========================================================================
        // 5. TokenMediaHelper (Media Creation, Mixing, Contraband, Fake Labels)
        // =========================================================================
        private static void RunTokenMediaTests()
        {
            Test("Media specs match v0.3 design (Std 800/25, Ent 3200/120, Flash empty 5)", () =>
            {
                AssertEqual(800, TokenMediaHelper.STD_CAPACITY, "Standard disk capacity");
                AssertEqual(25, TokenMediaHelper.STD_BASE_PRICE, "Standard disk base price");
                AssertEqual(3200, TokenMediaHelper.ENT_CAPACITY, "Enterprise disk capacity");
                AssertEqual(120, TokenMediaHelper.ENT_BASE_PRICE, "Enterprise disk base price");
                AssertEqual(5, TokenMediaHelper.FLASH_EMPTY_VALUE, "Flash empty value");
            });

            Test("Standard/Enterprise disk AddTokens, capacity clamping, and valuation", () =>
            {
                GameItem std = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, TokenBundle.Empty);
                AssertTrue(TokenMediaHelper.IsStandardDisk(std), "IsStandardDisk");
                AssertTrue(TokenMediaHelper.IsWritableMedia(std), "IsWritableMedia");
                AssertEqual(25L, TokenMediaHelper.GetDisplayValue(std), "Empty std disk = 25");
                AssertEqual(800, TokenMediaHelper.GetFreeSpace(std), "Empty std free space = 800");

                TokenBundle added = TokenMediaHelper.AddTokens(std, new TokenBundle(0, 0, 0, 0, 1000));
                AssertEqual(800, added.Total, "Clamped to 800");
                AssertEqual(800, TokenMediaHelper.GetTotalTokens(std), "Stored 800");
                AssertEqual(0, TokenMediaHelper.GetFreeSpace(std), "Free space 0");
                AssertEqual(25L + 1920L, TokenMediaHelper.GetTrueValue(std), "25 + 800*2.4 = 1945");
            });

            Test("Media-to-media proportional mixing & Flash Chip read-only enforcement", () =>
            {
                GameItem chip = CreateBareMedia(TokenMediaKind.FlashChip, 200, 5, new TokenBundle(0, 0, 0, 0, 200));
                GameItem std = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, new TokenBundle(0, 0, 200, 0, 0));
                ModHelper.SetItemOwnerShip(chip, true);
                ModHelper.SetItemOwnerShip(std, true);

                AssertTrue(!TokenMediaHelper.IsWritableMedia(chip), "Flash chip must be read-only");
                AssertTrue(!TokenMediaHelper.CanPourBetween(std, chip), "Cannot pour disk -> flash chip");
                AssertTrue(TokenMediaHelper.CanPourBetween(chip, std), "Can pour flash chip -> disk");

                TokenBundle moved = TokenMediaHelper.PourAllBetweenMedia(chip, std);
                AssertEqual(200, moved.q4, "Moved 200 Q4");
                AssertTrue(TokenMediaHelper.IsEmpty(chip), "Flash chip emptied");
                AssertEqual(5L, TokenMediaHelper.GetDisplayValue(chip), "Empty flash chip value = 5");
                AssertEqual(400, TokenMediaHelper.GetTotalTokens(std), "Std disk now has 400 tokens");
                AssertEqual(TokenGrade.Q4_Flagship, TokenMediaHelper.GetTrueGrade(std), "200 Q3 + 200 Q4 -> legal Q4 Flagship");

                // PourAllBetweenMedia clamps cleanly to target free space when source exceeds free space
                GameItem fullTarget = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, new TokenBundle(0, 750, 0, 0, 0));
                ModHelper.SetItemOwnerShip(fullTarget, true);
                TokenBundle partial = TokenMediaHelper.PourAllBetweenMedia(std, fullTarget);
                AssertEqual(50, partial.Total, "Clamped to 50 free space");
                AssertEqual(800, TokenMediaHelper.GetTotalTokens(fullTarget), "Target full at 800");
                AssertEqual(350, TokenMediaHelper.GetTotalTokens(std), "Source keeps remaining 350");
            });

            Test("Overt (>=25%) vs Covert (<25%) Q? contraband tagging on media", () =>
            {
                GameItem covertDisk = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, new TokenBundle(0, 0, 80, 20, 0));
                AssertTrue(!ContrabandHelper.IsContraband(covertDisk), "20% Q? must NOT have overt CONTRABAND tag");
                AssertTrue(TokenMediaHelper.GetBundle(covertDisk).IsCovertContraband, "20% Q? is covert contraband");

                GameItem overtDisk = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, new TokenBundle(0, 0, 75, 25, 0));
                AssertTrue(ContrabandHelper.IsContraband(overtDisk), "25% Q? MUST have overt CONTRABAND tag");
                AssertTrue(TokenMediaHelper.GetBundle(overtDisk).IsOvertContraband, "25% Q? is overt contraband");
            });

            Test("Fake labeling alters DisplayValue without changing TrueValue, clears Analyzed, and MatchLabelToTrueGrade resets it", () =>
            {
                GameItem disk = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, new TokenBundle(100, 0, 0, 0, 0));
                TokenMediaHelper.SetAnalyzed(disk, true);
                AssertTrue(TokenMediaHelper.IsAnalyzed(disk), "Analyzed = true");
                AssertTrue(!TokenMediaHelper.IsFakeLabeled(disk), "Initially truthful");
                AssertEqual(25L + 60L, TokenMediaHelper.GetDisplayValue(disk), "Initial display value = 85");

                TokenMediaHelper.SetLabelGrade(disk, TokenGrade.Q4_Flagship);
                AssertTrue(TokenMediaHelper.IsFakeLabeled(disk), "Now fake labeled");
                AssertTrue(TokenMediaHelper.IsOverLabeled(disk), "Now over labeled");
                AssertTrue(!TokenMediaHelper.IsAnalyzed(disk), "Relabeling clears analyzed flag");
                AssertEqual(25L + 240L, TokenMediaHelper.GetDisplayValue(disk), "Display value inflated to 265");
                AssertEqual(25L + 60L, TokenMediaHelper.GetTrueValue(disk), "True value remains 85");

                TokenMediaHelper.MatchLabelToTrueGrade(disk);
                AssertTrue(!TokenMediaHelper.IsFakeLabeled(disk), "Reset to true grade");
                AssertEqual(85L, TokenMediaHelper.GetDisplayValue(disk), "Display value back to 85");
            });
        }

        // =========================================================================
        // 6. TokenAccountHelper (Specs, Valuation, Toggle, Ban, Heat)
        // =========================================================================
        private static void RunTokenAccountTests()
        {
            Test("All 6 account specs have valid yields, unlock days, flags, and unique sprites", () =>
            {
                AssertEqual(6, TokenAccountHelper.AllTypeIds.Length, "Account type count");
                var sprites = new HashSet<string>();
                foreach (string id in TokenAccountHelper.AllTypeIds)
                {
                    var spec = TokenAccountHelper.GetSpec(id);
                    AssertEqual(id, spec.typeId, "Spec typeId");
                    AssertTrue(spec.nightlyYield.Total > 0, $"{id} yield > 0");
                    AssertTrue(spec.defaultDays >= spec.minDays && spec.defaultDays <= spec.maxDays, $"{id} defaultDays in range");
                    AssertTrue(sprites.Add(spec.spriteKey), $"Duplicate spriteKey {spec.spriteKey}");
                }

                AssertTrue(TokenAccountHelper.GetSpec(TokenAccountHelper.TYPE_BLACKPINK).isContraband, "Blackpink must be contraband");
                AssertEqual(130, TokenAccountHelper.GetSpec(TokenAccountHelper.TYPE_BLACKPINK).nightlyYield.qx, "Blackpink yields 130 Q?");
                AssertTrue(!TokenAccountHelper.GetSpec(TokenAccountHelper.TYPE_BLACK).isHighTier, "Black not high-tier");
                AssertTrue(TokenAccountHelper.GetSpec(TokenAccountHelper.TYPE_RAINBOW).isHighTier, "Rainbow is high-tier");
                AssertTrue(TokenAccountHelper.GetSpec(TokenAccountHelper.TYPE_WHITE).isHighTier, "White is high-tier");
                AssertTrue(TokenAccountHelper.GetSpec(TokenAccountHelper.TYPE_ORANGE).isHighTier, "Orange is high-tier");
                AssertEqual(10, TokenAccountHelper.GetSpec(TokenAccountHelper.TYPE_ORANGE).baseBanPercent, "Orange base ban 10%");
                AssertEqual(180, TokenAccountHelper.GetSpec(TokenAccountHelper.TYPE_ORANGE).nightlyYield.q4, "Orange yields 180 Q4");
            });

            Test("ComputeBanChancePercent handles clean, heated, Orange base ban, negative, and 95% cap", () =>
            {
                var black = TokenAccountHelper.GetSpec(TokenAccountHelper.TYPE_BLACK);
                var orange = TokenAccountHelper.GetSpec(TokenAccountHelper.TYPE_ORANGE);

                AssertEqual(0, TokenAccountHelper.ComputeBanChancePercent(black, 0), "Clean black = 0%");
                AssertEqual(0, TokenAccountHelper.ComputeBanChancePercent(black, -10), "Negative heat clamped to 0%");
                AssertEqual(20, TokenAccountHelper.ComputeBanChancePercent(black, 40), "Black heat 40 -> 20%");
                AssertEqual(50, TokenAccountHelper.ComputeBanChancePercent(black, 100), "Black heat 100 -> 50%");

                AssertEqual(10, TokenAccountHelper.ComputeBanChancePercent(orange, 0), "Clean orange = 10%");
                AssertEqual(30, TokenAccountHelper.ComputeBanChancePercent(orange, 40), "Orange heat 40 -> 30%");
                AssertEqual(60, TokenAccountHelper.ComputeBanChancePercent(orange, 100), "Orange heat 100 -> 60%");
                AssertEqual(95, TokenAccountHelper.ComputeBanChancePercent(orange, 500), "Capped at 95%");
            });

            Test("Account lifecycle: valuation, ToggleAccount (ON/OFF ban risk), BanAccount, and Expiration", () =>
            {
                GameItem orange = CreateBareAccount(TokenAccountHelper.TYPE_ORANGE, days: 5, heat: 40, enabled: true);
                AssertTrue(TokenAccountHelper.IsValid(orange), "Orange valid");
                AssertTrue(TokenAccountHelper.IsEnabled(orange), "Orange enabled");
                AssertEqual(30, TokenAccountHelper.GetBanChanceTonight(orange), "Orange ON ban chance = 30%");
                // 5 nights * 180 Q4 * 2.40 = 2160; 2160 * 0.58 = 1252.8 -> 1253
                AssertEqual(1253L, orange.unitValue, "Orange 5d unitValue = 1253");

                TokenAccountHelper.ToggleAccount(orange);
                AssertTrue(!TokenAccountHelper.IsEnabled(orange), "Orange paused");
                AssertEqual(0, TokenAccountHelper.GetBanChanceTonight(orange), "Paused account ban chance = 0%");

                TokenAccountHelper.BanAccount(orange);
                AssertTrue(TokenAccountHelper.IsBanned(orange), "Orange banned");
                AssertTrue(!TokenAccountHelper.IsValid(orange), "Banned account invalid");
                AssertEqual(5L, orange.unitValue, "Banned account value = 5");
                AssertTrue(orange.IsGameItemType(TypeHelper.JUNK), "Banned account becomes JUNK");

                GameItem expired = CreateBareAccount(TokenAccountHelper.TYPE_BLACK, days: 0, heat: 0, enabled: true);
                AssertTrue(!TokenAccountHelper.IsValid(expired) && !TokenAccountHelper.IsBanned(expired), "0-day account is expired");
                AssertEqual(5L, expired.unitValue, "Expired account value = 5");
                AssertTrue(expired.IsGameItemType(TypeHelper.JUNK), "Expired account becomes JUNK");
            });
        }

        // =========================================================================
        // 7. TokenComputeRigHelper (Quality Curve, Perf Scaling, Water-Filling)
        // =========================================================================
        private static void RunTokenComputeRigTests()
        {
            Test("Compute Rig dimensions (2x4) and cluster bonus constants match design", () =>
            {
                AssertEqual(2, TokenComputeRigHelper.RIG_WIDTH, "Rig width = 2");
                AssertEqual(4, TokenComputeRigHelper.RIG_HEIGHT, "Rig height = 4");
                AssertEqual(4, TokenComputeRigHelper.MAX_CLUSTER_NEIGHBORS, "Max cluster neighbors");
                AssertEqual(15, TokenComputeRigHelper.CLUSTER_PERF_PER_NEIGHBOR, "Perf per neighbor");
                AssertEqual(12, TokenComputeRigHelper.CLUSTER_QUAL_PER_NEIGHBOR, "Qual per neighbor");
            });

            Test("Connected Compute Rig cluster BFS shares all adjacent storage targets and blocks across offline rigs", () =>
            {
                GameItem rig1 = new TestGameItem(TokenConfig.ItemIdTokenComputeRig); rig1.EnableTag(TokenComputeRigHelper.TOKEN_COMPUTE_RIG_TAG);
                GameItem rig2 = new TestGameItem(TokenConfig.ItemIdTokenComputeRig); rig2.EnableTag(TokenComputeRigHelper.TOKEN_COMPUTE_RIG_TAG);
                GameItem rig3 = new TestGameItem(TokenConfig.ItemIdTokenComputeRig); rig3.EnableTag(TokenComputeRigHelper.TOKEN_COMPUTE_RIG_TAG);
                GameItem offRig = new TestGameItem(TokenConfig.ItemIdTokenComputeRig); offRig.EnableTag(TokenComputeRigHelper.TOKEN_COMPUTE_RIG_TAG);
                GameItem arr1 = new TestGameItem(TokenConfig.ItemIdTokenStorageArray); arr1.EnableTag(TokenStorageArrayHelper.TOKEN_STORAGE_ARRAY_TAG);
                GameItem disk1 = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, TokenBundle.Empty);

                // Graph: arr1 -- rig1 -- rig2 -- rig3 -- disk1, and rig2 -- offRig -- (isolated)
                var adj = new Dictionary<GameItem, List<GameItem>>
                {
                    [rig1] = new List<GameItem> { arr1, rig2 },
                    [rig2] = new List<GameItem> { rig1, rig3, offRig },
                    [rig3] = new List<GameItem> { rig2, disk1 },
                    [offRig] = new List<GameItem> { rig2 }
                };
                var online = new HashSet<GameItem> { rig1, rig2, rig3 };

                TokenComputeRigHelper.CollectConnectedClusterAndTargets(
                    rig1,
                    n => adj.TryGetValue(n, out var list) ? list : null,
                    r => online.Contains(r),
                    t => t == arr1 || t == disk1,
                    out var clusterRigs,
                    out var targets
                );

                AssertEqual(3, clusterRigs.Count, "Connected operational cluster has 3 rigs (excludes offRig)");
                AssertEqual(2, targets.Count, "Cluster shares both arr1 (at rig1) and disk1 (at rig3)");
                AssertTrue(targets.Contains(arr1) && targets.Contains(disk1), "Contains both arr1 and disk1");

                // If rig2 goes offline, rig1 only reaches arr1 and rig3 only reaches disk1
                online.Remove(rig2);
                TokenComputeRigHelper.CollectConnectedClusterAndTargets(
                    rig1,
                    n => adj.TryGetValue(n, out var list) ? list : null,
                    r => online.Contains(r),
                    t => t == arr1 || t == disk1,
                    out var splitRigs,
                    out var splitTargets
                );
                AssertEqual(1, splitRigs.Count, "Offline middle rig splits cluster");
                AssertEqual(1, splitTargets.Count, "rig1 only reaches arr1 when rig2 is offline");
                AssertTrue(splitTargets.Contains(arr1), "rig1 reaches arr1");
            });

            Test("ComputeNightlyBundle two-segment Quality curve & Q3 cap (never Q4 or Q?)", () =>
            {
                GameItem rig = new TestGameItem(TokenConfig.ItemIdTokenComputeRig);
                rig.EnableTag(TokenComputeRigHelper.TOKEN_COMPUTE_RIG_TAG);

                // 0 cluster neighbors, 0 modules -> Perf=0, Qual=0 -> Total=100, Q1=70, Q2=30, Q3=0
                TokenBundle b0 = TokenComputeRigHelper.ComputeNightlyBundle(rig, forcedClusterCount: 0);
                AssertEqual(100, b0.Total, "0-cluster total = 100");
                AssertEqual(70, b0.q1, "Qual 0: Q1 = 70");
                AssertEqual(30, b0.q2, "Qual 0: Q2 = 30");
                AssertEqual(0, b0.q3, "Qual 0: Q3 = 0");
                AssertEqual(0, b0.qx, "Rig never produces Q?");
                AssertEqual(0, b0.q4, "Rig never produces Q4");

                // 4 cluster neighbors -> Perf=+60%, Qual=+48% -> Total=160
                TokenBundle b4 = TokenComputeRigHelper.ComputeNightlyBundle(rig, forcedClusterCount: 4);
                AssertEqual(160, b4.Total, "4-cluster total = 160");
                AssertTrue(b4.q3 > 0, "Qual 48 produces Q3");
                AssertEqual(0, b4.qx, "4-cluster never produces Q?");
                AssertEqual(0, b4.q4, "4-cluster never produces Q4");
            });

            Test("DistributeWaterFill splits evenly and cascades overflow with 100% conservation", () =>
            {
                // Target A: only 20 free space; Target B: 800 free; Target C: 800 free
                GameItem diskA = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, new TokenBundle(0, 780, 0, 0, 0));
                GameItem diskB = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, TokenBundle.Empty);
                GameItem diskC = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, TokenBundle.Empty);

                TokenBundle incoming = new TokenBundle(q1: 30, q2: 60, q3: 90, qx: 0, q4: 0); // Total 180
                TokenBundle stored = TokenComputeRigHelper.DistributeWaterFill(incoming, new List<GameItem> { diskA, diskB, diskC });

                AssertEqual(180, stored.Total, "All 180 stored");
                AssertEqual(800, TokenMediaHelper.GetTotalTokens(diskA), "Disk A filled to 800 (+20)");
                AssertEqual(80, TokenMediaHelper.GetTotalTokens(diskB), "Disk B got 80");
                AssertEqual(80, TokenMediaHelper.GetTotalTokens(diskC), "Disk C got 80");
                // Strict per-band conservation across all 3 disks minus initial 780 Q2 in diskA
                TokenBundle sum = TokenMediaHelper.GetBundle(diskA) + TokenMediaHelper.GetBundle(diskB) + TokenMediaHelper.GetBundle(diskC);
                AssertEqual(30, sum.q1, "Conserved Q1");
                AssertEqual(780 + 60, sum.q2, "Conserved Q2");
                AssertEqual(90, sum.q3, "Conserved Q3");
            });
        }

        // =========================================================================
        // 8. TokenStorageArrayHelper (Upgrades & Connected-Vessels Auto-Equalization)
        // =========================================================================
        private static void RunTokenStorageArrayTests()
        {
            Test("Upgrade progression tables are aligned (Elec Lv0-4, Ingot Lv0-3)", () =>
            {
                AssertEqual(5, TokenStorageArrayHelper.BuiltInCapacities.Length, "5 capacity levels");
                AssertEqual(4, TokenStorageArrayHelper.ElectronicCostsForNext.Length, "4 electronic cost transitions");
                AssertEqual(600, TokenStorageArrayHelper.BuiltInCapacities[0], "Lv0 cap 600");
                AssertEqual(5000, TokenStorageArrayHelper.BuiltInCapacities[4], "Lv4 cap 5000");

                AssertEqual(4, TokenStorageArrayHelper.SlotWidths.Length, "4 slot levels");
                AssertEqual(4, TokenStorageArrayHelper.SlotHeights.Length, "4 slot heights");
                AssertEqual(3, TokenStorageArrayHelper.IngotCostsForNext.Length, "3 ingot transitions");
                int prevArea = 0;
                for (int i = 0; i < TokenStorageArrayHelper.SlotWidths.Length; i++)
                {
                    int area = TokenStorageArrayHelper.SlotWidths[i] * TokenStorageArrayHelper.SlotHeights[i];
                    AssertTrue(area > prevArea, $"Slot level {i} area {area} not > {prevArea}");
                    prevArea = area;
                }
            });

            Test("Connected-vessels DepositTokens & EqualizePool preserve 100% integer conservation across built-in + slotted disks", () =>
            {
                GameItem array = new TestGameItem(TokenConfig.ItemIdTokenStorageArray);
                array.EnableTag(TokenStorageArrayHelper.TOKEN_STORAGE_ARRAY_TAG);

                // Built-in Lv0 capacity = 600
                AssertEqual(600, TokenStorageArrayHelper.GetBuiltInCapacity(array), "Lv0 built-in cap 600");
                TokenBundle incoming = new TokenBundle(q1: 77, q2: 113, q3: 149, qx: 31, q4: 130); // Total 500
                TokenBundle accepted = TokenStorageArrayHelper.DepositTokens(array, incoming);
                AssertEqual(500, accepted.Total, "Accepted all 500 into built-in");
                TokenBundle pool = TokenStorageArrayHelper.GetTotalPool(array);
                AssertEqual(77, pool.q1, "Conserved Q1");
                AssertEqual(113, pool.q2, "Conserved Q2");
                AssertEqual(149, pool.q3, "Conserved Q3");
                AssertEqual(31, pool.qx, "Conserved Q?");
                AssertEqual(130, pool.q4, "Conserved Q4");

                // Overflow clamping when depositing another 300 into 100 remaining free space
                TokenBundle overflow = TokenStorageArrayHelper.DepositTokens(array, new TokenBundle(100, 100, 100, 0, 0));
                AssertEqual(100, overflow.Total, "Clamped to remaining 100 free space");
                AssertEqual(600, TokenStorageArrayHelper.GetTotalPool(array).Total, "Pool full at 600");
                AssertEqual(0, TokenStorageArrayHelper.GetTotalFreeSpace(array), "Free space 0");
            });
        }

        // =========================================================================
        // 9. TokenClients & TokenRelayState Rules
        // =========================================================================
        private static void RunBayClientRelayTests()
        {
            Test("TokenClients.DoesUpperBrokerAcceptItem enforces Full/Flagship media & High-Tier non-contraband accounts", () =>
            {
                GameItem emptyDisk = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, TokenBundle.Empty);
                GameItem q2Disk = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, new TokenBundle(0, 100, 0, 0, 0));
                GameItem q3Disk = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, new TokenBundle(0, 0, 100, 0, 0));
                GameItem q4Disk = CreateBareMedia(TokenMediaKind.EnterpriseDisk, 3200, 120, new TokenBundle(0, 0, 0, 0, 100));
                GameItem overtQxDisk = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, new TokenBundle(0, 0, 70, 30, 0));
                GameItem fakeFlagshipDisk = CreateBareMedia(TokenMediaKind.StandardDisk, 800, 25, new TokenBundle(100, 0, 0, 0, 0));
                TokenMediaHelper.SetLabelGrade(fakeFlagshipDisk, TokenGrade.Q4_Flagship);

                AssertTrue(!TokenClients.DoesUpperBrokerAcceptItem(emptyDisk), "Rejects empty disk");
                AssertTrue(!TokenClients.DoesUpperBrokerAcceptItem(q2Disk), "Rejects Q2 disk");
                AssertTrue(TokenClients.DoesUpperBrokerAcceptItem(q3Disk), "Accepts Q3 disk");
                AssertTrue(TokenClients.DoesUpperBrokerAcceptItem(q4Disk), "Accepts Q4 disk");
                AssertTrue(!TokenClients.DoesUpperBrokerAcceptItem(overtQxDisk), "Rejects overt Q? contraband disk");
                AssertTrue(TokenClients.DoesUpperBrokerAcceptItem(fakeFlagshipDisk), "Accepts fake-labeled Q4 disk onto counter (subject to 95% inspection)");

                GameItem blackAcc = CreateBareAccount(TokenAccountHelper.TYPE_BLACK, 5);
                GameItem blackpinkAcc = CreateBareAccount(TokenAccountHelper.TYPE_BLACKPINK, 5);
                GameItem rainbowAcc = CreateBareAccount(TokenAccountHelper.TYPE_RAINBOW, 5);
                GameItem orangeAcc = CreateBareAccount(TokenAccountHelper.TYPE_ORANGE, 5);

                AssertTrue(!TokenClients.DoesUpperBrokerAcceptItem(blackAcc), "Rejects low-tier Black account");
                AssertTrue(!TokenClients.DoesUpperBrokerAcceptItem(blackpinkAcc), "Rejects contraband Blackpink account");
                AssertTrue(TokenClients.DoesUpperBrokerAcceptItem(rainbowAcc), "Accepts high-tier Rainbow account");
                AssertTrue(TokenClients.DoesUpperBrokerAcceptItem(orangeAcc), "Accepts high-tier Orange account");
            });

            Test("TokenRelayState constants and !PlayerStore.HasInstance null-safety", () =>
            {
                AssertEqual(3, TokenRelayState.MAX_REPEAT_STACKS, "Max repeat stacks");
                AssertEqual(3, TokenRelayState.REPEAT_DURATION_DAYS, "Repeat duration days");
                AssertEqual(15, TokenRelayState.REPEAT_BONUS_PER_STACK_PCT, "Repeat bonus pct");
                AssertTrue(!PlayerStore.HasInstance, "PlayerStore.HasInstance should be false in offline test");
                AssertEqual(0, TokenRelayState.GetRepeatStacks(), "Safe GetRepeatStacks");
                AssertEqual(0, TokenRelayState.GetRepeatDaysLeft(), "Safe GetRepeatDaysLeft");
                AssertApprox(1.0, TokenRelayState.GetRepeatMultiplier(), 1e-9, "Safe GetRepeatMultiplier");
                AssertEqual(0, TokenRelayState.GetLastNightAccountTokens(), "Safe GetLastNightAccountTokens");
                AssertEqual(0, TokenRelayState.GetLastNightRigTokens(), "Safe GetLastNightRigTokens");
                AssertEqual(0, TokenRelayState.GetLastNightOverflowLost(), "Safe GetLastNightOverflowLost");
                AssertEqual(0, TokenRelayState.GetLastNightBannedAccounts(), "Safe GetLastNightBannedAccounts");
            });

            Test("Boot-time registration helpers succeed without PlayerStore.HasInstance (no crash at Main Menu)", () =>
            {
                AssertTrue(!PlayerStore.HasInstance, "PlayerStore.HasInstance must be false");
                var entry = new TokenModEntry();
                MethodInfo regNet = typeof(TokenModEntry).GetMethod("RegisterNetworkUpgrades", BindingFlags.NonPublic | BindingFlags.Instance);
                AssertTrue(regNet != null, "RegisterNetworkUpgrades method exists");
                // Must be a safe no-op when !PlayerStore.HasInstance (previously threw NullReferenceException in PlayerStore..ctor)
                regNet.Invoke(entry, null);
                AssertTrue(!PlayerStore.HasInstance, "RegisterNetworkUpgrades must not instantiate PlayerStore");

                TokenClients.RegisterClientFactories();
                try
                {
                    AssertTrue(StoreClientListDict.storeClientDict.ContainsKey(TokenClients.ClientIdBuyer), "Buyer factory registered");
                    AssertTrue(StoreClientListDict.storeClientDict.ContainsKey(TokenClients.ClientIdBroker), "Broker factory registered");
                    AssertTrue(StoreClientListDict.storeClientDict.ContainsKey(TokenClients.ClientIdHardwareDealer), "HW Dealer factory registered");
                }
                finally
                {
                    TokenClients.UnregisterClientFactories();
                    ModHelper.RemoveNetworkUpgrades(TokenConfig.ModId);
                }
                AssertTrue(!StoreClientListDict.storeClientDict.ContainsKey(TokenClients.ClientIdBuyer), "Buyer factory unregistered");
            });
        }
    }
}

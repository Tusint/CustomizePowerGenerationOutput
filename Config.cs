using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

namespace CustomizePowerGenerationOutput
{
    public class GeneratorConfigEntry
    {
        /// <summary>
        /// 建筑中文/英文备注名称（仅供阅读，不影响游戏逻辑）
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 是否启用该建筑的自定义配置（false 表示保持游戏原版数值）
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// 发电功率（单位：W）。设为负数表示保持原版值。
        /// </summary>
        public float PowerWatts { get; set; } = -1f;

        /// <summary>
        /// 燃料/输入消耗速率（键为游戏内部元素或标签名，值为 g/s）。
        /// 例如煤炭发电机：{"Coal": 1000.0}
        /// </summary>
        public Dictionary<string, float> Inputs { get; set; } = new Dictionary<string, float>();

        /// <summary>
        /// 副产物/输出释放速率（键为游戏内部元素名，值为 g/s；设为 0 可关闭该副产物输出）。
        /// 例如煤炭发电机：{"CarbonDioxide": 20.0}
        /// </summary>
        public Dictionary<string, float> Outputs { get; set; } = new Dictionary<string, float>();
    }

    public class ModConfig
    {
        /// <summary>
        /// 各发电建筑的配置表，键为建筑的 PrefabID
        /// </summary>
        public Dictionary<string, GeneratorConfigEntry> Generators { get; set; } = new Dictionary<string, GeneratorConfigEntry>();

        public static ModConfig CreateDefault()
        {
            return new ModConfig
            {
                Generators = new Dictionary<string, GeneratorConfigEntry>
                {
                    ["Generator"] = new GeneratorConfigEntry
                    {
                        Name = "煤炭发电机 (Coal Generator)",
                        Enabled = true,
                        PowerWatts = 600f,
                        Inputs = new Dictionary<string, float>
                        {
                            ["Coal"] = 1000f
                        },
                        Outputs = new Dictionary<string, float>
                        {
                            ["CarbonDioxide"] = 20f
                        }
                    },
                    ["WoodGasGenerator"] = new GeneratorConfigEntry
                    {
                        Name = "木料燃烧器 (Wood Burner)",
                        Enabled = true,
                        PowerWatts = 300f,
                        Inputs = new Dictionary<string, float>
                        {
                            ["WoodLog"] = 1200f
                        },
                        Outputs = new Dictionary<string, float>
                        {
                            ["CarbonDioxide"] = 170f
                        }
                    },
                    ["PeatGenerator"] = new GeneratorConfigEntry
                    {
                        Name = "泥炭燃烧器 (Peat Burner, 史前行星包 DLC)",
                        Enabled = true,
                        PowerWatts = 480f,
                        Inputs = new Dictionary<string, float>
                        {
                            ["Peat"] = 1000f
                        },
                        Outputs = new Dictionary<string, float>
                        {
                            ["CarbonDioxide"] = 40f,
                            ["DirtyWater"] = 200f
                        }
                    },
                    ["HydrogenGenerator"] = new GeneratorConfigEntry
                    {
                        Name = "氢气发电机 (Hydrogen Generator)",
                        Enabled = true,
                        PowerWatts = 800f,
                        Inputs = new Dictionary<string, float>
                        {
                            ["Hydrogen"] = 100f
                        },
                        Outputs = new Dictionary<string, float>()
                    },
                    ["MethaneGenerator"] = new GeneratorConfigEntry
                    {
                        Name = "天然气发电机 (Natural Gas Generator)",
                        Enabled = true,
                        PowerWatts = 800f,
                        Inputs = new Dictionary<string, float>
                        {
                            ["Methane"] = 90f
                        },
                        Outputs = new Dictionary<string, float>
                        {
                            ["DirtyWater"] = 67.5f,
                            ["CarbonDioxide"] = 22.5f
                        }
                    },
                    ["PetroleumGenerator"] = new GeneratorConfigEntry
                    {
                        Name = "石油发电机 (Petroleum Generator)",
                        Enabled = true,
                        PowerWatts = 2000f,
                        Inputs = new Dictionary<string, float>
                        {
                            ["CombustibleLiquid"] = 2000f
                        },
                        Outputs = new Dictionary<string, float>
                        {
                            ["CarbonDioxide"] = 500f,
                            ["DirtyWater"] = 750f
                        }
                    },
                    ["ManualGenerator"] = new GeneratorConfigEntry
                    {
                        Name = "人力发电机 (Manual Generator)",
                        Enabled = true,
                        PowerWatts = 400f,
                        Inputs = new Dictionary<string, float>(),
                        Outputs = new Dictionary<string, float>()
                    },
                    ["SolarPanel"] = new GeneratorConfigEntry
                    {
                        Name = "太阳能板 (Solar Panel, 最大发电功率)",
                        Enabled = true,
                        PowerWatts = 380f,
                        Inputs = new Dictionary<string, float>(),
                        Outputs = new Dictionary<string, float>()
                    },
                    ["SteamTurbine2"] = new GeneratorConfigEntry
                    {
                        Name = "蒸汽涡轮机 (Steam Turbine, 最大发电功率与蒸汽吸入速率)",
                        Enabled = true,
                        PowerWatts = 850f,
                        Inputs = new Dictionary<string, float>
                        {
                            ["Steam"] = 2000f
                        },
                        Outputs = new Dictionary<string, float>()
                    },
                    ["ElectrobankDischarger"] = new GeneratorConfigEntry
                    {
                        Name = "紧凑型移动电源放电器 (Compact Discharger, 仿生增幅包 DLC)",
                        Enabled = true,
                        PowerWatts = 60f,
                        Inputs = new Dictionary<string, float>(),
                        Outputs = new Dictionary<string, float>()
                    },
                    ["LargeElectrobankDischarger"] = new GeneratorConfigEntry
                    {
                        Name = "大型移动电源放电器 (Large Discharger, 仿生增幅包 DLC)",
                        Enabled = true,
                        PowerWatts = 480f,
                        Inputs = new Dictionary<string, float>(),
                        Outputs = new Dictionary<string, float>()
                    }
                }
            };
        }
    }

    public static class ConfigManager
    {
        public static ModConfig Config { get; private set; } = ModConfig.CreateDefault();

        private static Dictionary<string, GeneratorConfigEntry> _lookup =
            new Dictionary<string, GeneratorConfigEntry>(StringComparer.OrdinalIgnoreCase);

        public static void LoadConfig()
        {
            try
            {
                string modPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string configPath = Path.Combine(modPath, "config.json");

                if (File.Exists(configPath))
                {
                    string json = File.ReadAllText(configPath);
                    ModConfig loaded = JsonConvert.DeserializeObject<ModConfig>(json);
                    if (loaded != null && loaded.Generators != null && loaded.Generators.Count > 0)
                    {
                        Config = loaded;
                        Debug.Log($"[CustomizePowerGenerationOutput] 成功加载配置文件，共 {Config.Generators.Count} 个发电建筑配置。");
                    }
                    else
                    {
                        Debug.LogWarning("[CustomizePowerGenerationOutput] 配置文件为空或格式无效，使用内置默认配置。");
                        Config = ModConfig.CreateDefault();
                    }
                }
                else
                {
                    Config = ModConfig.CreateDefault();
                    SaveDefaultConfig(configPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CustomizePowerGenerationOutput] 读取配置文件失败: {ex.Message}，使用内置默认配置。");
                Config = ModConfig.CreateDefault();
            }

            RebuildLookup();
        }

        private static void SaveDefaultConfig(string configPath)
        {
            try
            {
                string json = JsonConvert.SerializeObject(Config, Formatting.Indented);
                File.WriteAllText(configPath, json);
                Debug.Log($"[CustomizePowerGenerationOutput] 已自动生成默认配置文件: {configPath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CustomizePowerGenerationOutput] 生成默认配置文件失败: {ex.Message}");
            }
        }

        private static void RebuildLookup()
        {
            _lookup = new Dictionary<string, GeneratorConfigEntry>(StringComparer.OrdinalIgnoreCase);
            if (Config?.Generators == null) return;

            foreach (var kv in Config.Generators)
            {
                if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                {
                    _lookup[kv.Key] = kv.Value;
                }
            }
        }

        public static bool TryGetGeneratorConfig(string prefabId, out GeneratorConfigEntry entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(prefabId) || _lookup == null)
                return false;

            if (_lookup.TryGetValue(prefabId, out var found) && found != null && found.Enabled)
            {
                entry = found;
                return true;
            }

            return false;
        }

        public static bool TryGetRateGramsPerSec(Dictionary<string, float> dict, string key, out float gramsPerSec)
        {
            gramsPerSec = 0f;
            if (dict == null || string.IsNullOrEmpty(key))
                return false;

            if (dict.TryGetValue(key, out gramsPerSec))
                return true;

            foreach (var kv in dict)
            {
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    gramsPerSec = kv.Value;
                    return true;
                }
            }

            return false;
        }
    }
}

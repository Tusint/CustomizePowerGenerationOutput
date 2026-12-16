using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CustomizePowerGenerationOutput
{
    public static class Patches
    {
        // 记录当前正在注册的 BuildingDef，便于 RegisterBuilding 完成后修改其 BuildingComplete 预制体
        private static BuildingDef _currentBuildingDef;

        /// <summary>
        /// 拦截 BuildingConfigManager.RegisterBuilding：
        /// Prefix 清空缓存，Postfix 在 DoPostConfigureComplete 执行完毕后修改预制体上的公式与组件参数
        /// </summary>
        [HarmonyPatch(typeof(BuildingConfigManager), nameof(BuildingConfigManager.RegisterBuilding))]
        public static class BuildingConfigManager_RegisterBuilding_Patch
        {
            public static void Prefix()
            {
                _currentBuildingDef = null;
            }

            public static void Postfix()
            {
                try
                {
                    if (_currentBuildingDef != null && _currentBuildingDef.BuildingComplete != null)
                    {
                        ApplyGeneratorPrefabConfig(_currentBuildingDef, _currentBuildingDef.BuildingComplete);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[CustomizePowerGenerationOutput] 修改建筑预制体 {_currentBuildingDef?.PrefabID} 时发生异常: {ex}");
                }
                finally
                {
                    _currentBuildingDef = null;
                }
            }
        }

        /// <summary>
        /// 拦截 Assets.AddBuildingDef：修改发电建筑的额定功率（建造菜单显示与 Generator.BaseWattageRating 均读取此处）
        /// </summary>
        [HarmonyPatch(typeof(Assets), nameof(Assets.AddBuildingDef))]
        public static class Assets_AddBuildingDef_Patch
        {
            public static void Postfix(BuildingDef def)
            {
                if (def == null) return;

                _currentBuildingDef = def;

                try
                {
                    if (!ConfigManager.TryGetGeneratorConfig(def.PrefabID, out var cfg))
                        return;

                    if (cfg.PowerWatts >= 0f)
                    {
                        float oldWatts = def.GeneratorWattageRating;
                        def.GeneratorWattageRating = cfg.PowerWatts;

                        // 确保内部电能缓冲容量不低于单秒发电量，避免高功率配置被截断
                        if (def.GeneratorBaseCapacity > 0f && def.GeneratorBaseCapacity < cfg.PowerWatts)
                        {
                            def.GeneratorBaseCapacity = cfg.PowerWatts;
                        }

                        Debug.Log($"[CustomizePowerGenerationOutput] {def.PrefabID}: 发电功率 {oldWatts}W -> {cfg.PowerWatts}W");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[CustomizePowerGenerationOutput] 修改 BuildingDef {def.PrefabID} 功率失败: {ex}");
                }
            }
        }

        /// <summary>
        /// 太阳能板的 EnergySim200ms 内部硬编码了 380W 上限，通过拦截 GenerateJoules 按比例缩放实际输出电能
        /// </summary>
        [HarmonyPatch(typeof(Generator), nameof(Generator.GenerateJoules))]
        public static class Generator_GenerateJoules_Patch
        {
            private const float VanillaSolarMaxWatts = 380f;

            public static void Prefix(Generator __instance, ref float joulesAvailable)
            {
                if (!(__instance is SolarPanel))
                    return;

                if (!ConfigManager.TryGetGeneratorConfig("SolarPanel", out var cfg))
                    return;

                if (cfg.PowerWatts >= 0f)
                {
                    float scale = cfg.PowerWatts / VanillaSolarMaxWatts;
                    joulesAvailable *= scale;
                }
            }
        }

        /// <summary>
        /// 同步缩放太阳能板信息面板上显示的当前功率（CurrentWattage）
        /// </summary>
        [HarmonyPatch]
        public static class SolarPanel_CurrentWattage_Patch
        {
            private const float VanillaSolarMaxWatts = 380f;

            public static bool Prepare()
            {
                return TargetMethod() != null;
            }

            public static MethodBase TargetMethod()
            {
                PropertyInfo prop = typeof(SolarPanel).GetProperty("CurrentWattage",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return prop?.GetGetMethod(true);
            }

            public static void Postfix(ref float __result)
            {
                if (!ConfigManager.TryGetGeneratorConfig("SolarPanel", out var cfg))
                    return;

                if (cfg.PowerWatts >= 0f)
                {
                    __result *= (cfg.PowerWatts / VanillaSolarMaxWatts);
                }
            }
        }

        private static void ApplyGeneratorPrefabConfig(BuildingDef def, GameObject go)
        {
            if (!ConfigManager.TryGetGeneratorConfig(def.PrefabID, out var cfg))
                return;

            // 1. 标准燃料型发电机（煤炭、木料、泥炭、氢气、天然气、石油等）
            EnergyGenerator energyGenerator = go.GetComponent<EnergyGenerator>();
            if (energyGenerator != null)
            {
                ApplyEnergyGeneratorFormula(def.PrefabID, go, energyGenerator, cfg);
            }

            // 2. 蒸汽涡轮机（最大发电功率与最大蒸汽吸入速率）
            SteamTurbine steamTurbine = go.GetComponent<SteamTurbine>();
            if (steamTurbine != null)
            {
                ApplySteamTurbineConfig(def.PrefabID, steamTurbine, cfg);
            }
        }

        private static void ApplyEnergyGeneratorFormula(string prefabId, GameObject go, EnergyGenerator eg, GeneratorConfigEntry cfg)
        {
            EnergyGenerator.Formula formula = eg.formula;
            bool modified = false;

            // 修改燃料输入速率（配置单位 g/s -> 游戏内部单位 kg/s）
            if (formula.inputs != null && cfg.Inputs != null && cfg.Inputs.Count > 0)
            {
                for (int i = 0; i < formula.inputs.Length; i++)
                {
                    EnergyGenerator.InputItem input = formula.inputs[i];
                    string tagName = input.tag.Name;

                    if (ConfigManager.TryGetRateGramsPerSec(cfg.Inputs, tagName, out float gramsPerSec) && gramsPerSec >= 0f)
                    {
                        float oldKgPerSec = input.consumptionRate;
                        float newKgPerSec = gramsPerSec / 1000f;

                        input.consumptionRate = newKgPerSec;
                        if (newKgPerSec > 0f && input.maxStoredMass < newKgPerSec * 2f)
                        {
                            input.maxStoredMass = newKgPerSec * 2f;
                        }

                        formula.inputs[i] = input;
                        modified = true;

                        EnsureInputDeliveryCapacity(go, input.tag, newKgPerSec);
                        Debug.Log($"[CustomizePowerGenerationOutput] {prefabId} 输入 [{tagName}]: {oldKgPerSec * 1000f:F2} g/s -> {gramsPerSec:F2} g/s");
                    }
                }
            }

            // 修改副产物输出速率（配置单位 g/s -> 游戏内部单位 kg/s）
            if (formula.outputs != null && cfg.Outputs != null && cfg.Outputs.Count > 0)
            {
                for (int i = 0; i < formula.outputs.Length; i++)
                {
                    EnergyGenerator.OutputItem output = formula.outputs[i];
                    string elementName = output.element.ToString();

                    if (ConfigManager.TryGetRateGramsPerSec(cfg.Outputs, elementName, out float gramsPerSec) && gramsPerSec >= 0f)
                    {
                        float oldKgPerSec = output.creationRate;
                        float newKgPerSec = gramsPerSec / 1000f;

                        output.creationRate = newKgPerSec;
                        formula.outputs[i] = output;
                        modified = true;

                        Debug.Log($"[CustomizePowerGenerationOutput] {prefabId} 输出 [{elementName}]: {oldKgPerSec * 1000f:F2} g/s -> {gramsPerSec:F2} g/s");
                    }
                }
            }

            if (modified)
            {
                eg.formula = formula;
            }
        }

        /// <summary>
        /// 当用户把燃料消耗调高时，确保管道输入器或搬运存储上限不会卡死燃料供应
        /// </summary>
        private static void EnsureInputDeliveryCapacity(GameObject go, Tag fuelTag, float newKgPerSec)
        {
            if (newKgPerSec <= 0f) return;

            ConduitConsumer[] consumers = go.GetComponents<ConduitConsumer>();
            if (consumers != null)
            {
                foreach (ConduitConsumer cc in consumers)
                {
                    if (cc == null) continue;
                    if (cc.capacityTag == fuelTag || cc.capacityTag == GameTags.Any || consumers.Length == 1)
                    {
                        if (cc.consumptionRate < newKgPerSec)
                        {
                            cc.consumptionRate = newKgPerSec;
                        }
                        if (cc.capacityKG < newKgPerSec * 2f)
                        {
                            cc.capacityKG = newKgPerSec * 2f;
                        }
                    }
                }
            }

            ManualDeliveryKG[] deliveries = go.GetComponents<ManualDeliveryKG>();
            if (deliveries != null)
            {
                foreach (ManualDeliveryKG md in deliveries)
                {
                    if (md != null && md.RequestedItemTag == fuelTag && md.capacity < newKgPerSec * 2f)
                    {
                        md.capacity = newKgPerSec * 2f;
                    }
                }
            }

            Storage storage = go.GetComponent<Storage>();
            if (storage != null && storage.capacityKg < newKgPerSec * 2f)
            {
                storage.capacityKg = newKgPerSec * 2f;
            }
        }

        private static void ApplySteamTurbineConfig(string prefabId, SteamTurbine turbine, GeneratorConfigEntry cfg)
        {
            // 通过反射兼容不同版本的字段名（maxBuildingWattage / maxWattage）
            if (cfg.PowerWatts >= 0f)
            {
                if (TrySetFloatField(turbine, "maxBuildingWattage", cfg.PowerWatts) ||
                    TrySetFloatField(turbine, "maxWattage", cfg.PowerWatts))
                {
                    Debug.Log($"[CustomizePowerGenerationOutput] {prefabId}: 蒸汽涡轮机最大发电上限已设为 {cfg.PowerWatts}W");
                }
            }

            // 蒸汽最大吸入速率（g/s -> kg/s）
            if (cfg.Inputs != null && ConfigManager.TryGetRateGramsPerSec(cfg.Inputs, "Steam", out float steamGramsPerSec) && steamGramsPerSec >= 0f)
            {
                float newPumpKgRate = steamGramsPerSec / 1000f;
                if (TrySetFloatField(turbine, "pumpKGRate", newPumpKgRate))
                {
                    Debug.Log($"[CustomizePowerGenerationOutput] {prefabId}: 蒸汽最大吸入速率已设为 {steamGramsPerSec:F2} g/s");
                }
            }
        }

        private static bool TrySetFloatField(object target, string fieldName, float value)
        {
            if (target == null) return false;
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null || field.FieldType != typeof(float))
                return false;

            field.SetValue(target, value);
            return true;
        }
    }
}

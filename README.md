# Customize Power Generation Output

A lightweight Harmony mod for **Oxygen Not Included** that lets you freely customize the **power output (W)**, **fuel consumption rate (g/s)**, and **byproduct emission rate (g/s)** for every power generator via `config.json`.

Pre-configured **1x, 2x, 3x, and 5x** presets are included out of the box.

---

## ✨ Features

* **Independent Per-Generator Tuning:** Adjust wattage, fuel consumption, and byproduct outputs separately for each generator. Set any output rate to `0` to disable that byproduct, or set `"Enabled": false` to leave a generator at its vanilla values.
* **Base Game & DLC Support:** Supports all vanilla generators as well as generators from *Prehistoric Planet Pack* and *Bionic Booster Pack*.
* **No Extra Heat Scaling:** Building heat production is intentionally left unchanged so increasing generator output will not overheat your base.
* **Automatic Intake & Buffer Scaling:** When fuel consumption is increased above vanilla values, the mod automatically scales up the building's `ConduitConsumer` intake rate, `ManualDeliveryKG` capacity, and internal fuel storage (to at least 2 seconds of consumption) so high-rate generators do not starve.

---

## 🔌 Supported Generators (`PrefabID`)

| PrefabID | Generator | Vanilla Power (W) | Vanilla Inputs (g/s) | Vanilla Outputs (g/s) |
| :--- | :--- | :---: | :--- | :--- |
| `Generator` | Coal Generator | 600 | `Coal`: 1000 | `CarbonDioxide`: 20 |
| `WoodGasGenerator` | Wood Burner | 300 | `WoodLog`: 1200 | `CarbonDioxide`: 170 |
| `PeatGenerator` | Peat Burner *(Prehistoric Planet DLC)* | 480 | `Peat`: 1000 | `CarbonDioxide`: 40, `DirtyWater`: 200 |
| `HydrogenGenerator` | Hydrogen Generator | 800 | `Hydrogen`: 100 | — |
| `MethaneGenerator` | Natural Gas Generator | 800 | `Methane`: 90 | `DirtyWater`: 67.5, `CarbonDioxide`: 22.5 |
| `PetroleumGenerator` | Petroleum Generator | 2000 | `CombustibleLiquid`: 2000 | `CarbonDioxide`: 500, `DirtyWater`: 750 |
| `ManualGenerator` | Manual Generator | 400 | — | — |
| `SolarPanel` | Solar Panel *(Max Output)* | 380 | — | — |
| `SteamTurbine2` | Steam Turbine *(Max Output & Steam Intake)* | 850 | `Steam`: 2000 | — |
| `ElectrobankDischarger` | Compact Discharger *(Bionic Booster DLC)* | 60 | — | — |
| `LargeElectrobankDischarger` | Large Discharger *(Bionic Booster DLC)* | 480 | — | — |

---

## 📦 Installation & Presets

1. Download the latest release zip from the **[Releases](../../releases)** page and extract it.
2. Create a folder named `CustomizePowerGenerationOutput` inside your local mods directory:
   * **Windows:** `Documents\Klei\OxygenNotIncluded\mods\local\CustomizePowerGenerationOutput`
   * **Mac / Linux:** `~/.config/unity3d/Klei/Oxygen Not Included/mods/local/CustomizePowerGenerationOutput`
3. Place `CustomizePowerGenerationOutput.dll`, `mod.yaml`, `mod_info.yaml`, `config.json`, and the `presets/` folder inside that directory.
4. Launch the game and enable **Customize Power Generation Output** in the Mods menu.

### Applying a Preset (`1x`, `2x`, `3x`, `5x`)
Copy your desired preset file from the `presets/` folder (`config_1x.json`, `config_2x.json`, `config_3x.json`, or `config_5x.json`), rename it to `config.json` to overwrite the active config file, and restart the game.

> **Note on Vanilla Pipe Limits:** The mod scales each generator's internal intake, not the physical throughput of vanilla pipes (`10,000 g/s` for Liquid Pipes, `1,000 g/s` for Gas Pipes). On the **5x** preset, Petroleum Generators (`10,000 g/s`), Natural Gas Generators (`450 g/s`), and Hydrogen Generators (`500 g/s`) all fit within single vanilla pipe limits and run smoothly at full load. If you manually set fuel consumption higher than vanilla pipe limits, pair this mod with a high-flow pipe mod.

---

## ⚙️ Configuration Reference (`config.json`)

```json
{
  "Generators": {
    "MethaneGenerator": {
      "Name": "天然气发电机 (Natural Gas Generator)",
      "Enabled": true,
      "PowerWatts": 800.0,
      "Inputs": {
        "Methane": 90.0
      },
      "Outputs": {
        "DirtyWater": 67.5,
        "CarbonDioxide": 22.5
      }
    }
  }
}

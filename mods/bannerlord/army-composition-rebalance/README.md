# Army Composition Rebalance

Soft rebalance of AI army mixes for Bannerlord **1.4.x**. Inspired by **Realistic Party Composition** (Sky), with bandit recruitment blocking integrated.

## Features

- Soft AI party composition toward culture-based % targets (recruit + upgrade bias)
- Per-culture MCM settings (Global) + presets
- Interactive troop classification menu (portraits, skills, weapons, filters, Unclassified)
- Mercenary / minor-faction clans are left on vanilla recruitment
- Optional bandit prisoner / bandit volunteer blocks (on by default)
- Optional debug report (off by default): one AI party per culture → `Documents\...\ArmyCompositionRebalance\debug_composition_report.txt` every 48 in-game hours

## Requirements

- Bannerlord 1.4.x
- Harmony
- ButterLib
- UIExtenderEx
- Mod Configuration Menu (MCM)

## Install (Vortex)

1. Install `ArmyCompositionRebalance.zip` via Vortex (Install from file)
2. Enable the module **after** Harmony / ButterLib / UIExtenderEx / MCM
3. Disable / remove any previous **Realistic Party Composition Reforged** module if present

## Credits

- Based on [Realistic Party Composition](https://www.nexusmods.com/mountandblade2bannerlord/mods/9028) by **Sky**
- Bandit prisoner blocking inspired by / integrated from **Bandit Belong To Prisoners**

## Notes

- Soft balancing only (biases recruit/upgrade; no hard caps / troop dumping)
- Safe to add mid-save; a new campaign gives cleaner composition baselines
- “Other cultures” composition template is **disabled** by default
- Classification JSON migrates automatically from the old `RealisticPartyCompositionReforged` config folder if present

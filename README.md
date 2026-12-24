<div align="center">

# Retro Jackpot Slots

**Classic 3-reel retro-arcade slot machine built in Unity (`UGUI`) with decoupled C# game logic, automated Editor scene generation, and an exported WebGL build.**

[![Unity](https://img.shields.io/badge/Unity-6000.7.0f1%20%2F%202022.3%2B-111827?style=for-the-badge&logo=unity&logoColor=white)](ProjectSettings/ProjectVersion.txt)
[![C#](https://img.shields.io/badge/Language-C%23-239120?style=for-the-badge&logo=csharp&logoColor=white)](Assets/Scripts/Core/SlotMachineManager.cs)
[![WebGL](https://img.shields.io/badge/Build-WebGL%20Ready-ea580c?style=for-the-badge)](Build/WebGL/index.html)

</div>

---

## Game Overview

- **Reels & Payline:** 3 vertical reels with 3 visible symbol rows per reel and an active center payline.
- **Economy & Bet Steps:** Starts with **500 credits** (persisted via `PlayerPrefs`) and supports bet steps of `10`, `25`, `50`, and `100` credits.
- **Paytable (3 matching symbols on center payline):**
  - `3x Lucky 7` — **50x** bet (Jackpot)
  - `3x Triple BAR` — **20x** bet
  - `3x Golden Bell` — **10x** bet
  - `3x Cherries` — **4x** bet

### Controls

| Action | Input |
| --- | --- |
| Spin Reels | Click **SPIN**, click the cabinet lever on the right, or press `Space` / `Enter` |
| Adjust Bet | Left / Right bet arrow buttons (`10` / `25` / `50` / `100`) |
| View Paytable | Click **PAYTABLE** to open `PaytableModalView` |
| Toggle Audio | Click **SFX: ON/OFF** (saved in `PlayerPrefs`) |

---

## Bonus Features & Mechanics

- **Fever Streak Meter (`FeverMeter`):** Consecutive winning spins charge a 3-pip streak meter. Reaching 3 charges activates **FEVER 2X** for the next spin, doubling any winning payout. A losing spin decays the meter by one pip instead of wiping progress immediately.
- **Double-or-Nothing Risk Round (`BonusGambleController`):** After any non-jackpot win, `PopupDialogView` offers a fair 50/50 gamble (`YES` to double the win, `NO` to bank it immediately).
- **Near-Miss Anticipation:** When Reel 1 and Reel 2 land on matching symbols, Reel 3 spins slightly longer (`nearMissExtraDelay`) before settling—building tension without altering RNG probabilities.
- **Free Credit Refill & Retro SFX:** Dropping below the minimum bet opens a quick `+500` credit refill popup, accompanied by custom WAV sound effects (`lever_pull`, `reel_tick`, `reel_stop`, `button_click`, `bonus_win`, `bonus_lose`).

---

## Project Structure

```text
retro-jackpot-slots/
├── Assets/
│   ├── Animations/          # Cabinet idle pulse animation & AnimatorController
│   ├── Editor/              # SlotSceneBuilder.cs (sprite slicing, scene/prefab setup, WebGL build)
│   ├── Prefabs/             # ReelSymbol, ReelColumn, PopupDialog, PaytableModal
│   ├── Scenes/              # MainScene.unity
│   ├── ScriptableObjects/   # DefaultPaytable.asset
│   ├── Scripts/
│   │   ├── Audio/           # AudioManager.cs
│   │   ├── Bonus/           # FeverMeter.cs, BonusGambleController.cs
│   │   ├── Core/            # SlotMachineManager.cs, PayoutEvaluator.cs, SpinOutcome.cs,
│   │   │                    # IRngProvider.cs, SystemRngProvider.cs
│   │   ├── Data/            # SymbolId.cs, SymbolConfig.cs, PaytableConfig.cs
│   │   ├── Reels/           # ReelColumn.cs, ReelSymbolView.cs, LeverController.cs
│   │   └── UI/              # SlotHudView.cs, PopupDialogView.cs, PaytableModalView.cs
│   ├── Sounds/              # Retro arcade WAV sound effects
│   └── UI/                  # Background, Buttons, Cabinet, Popups, Symbols
├── Build/
│   └── WebGL/               # Pre-compiled Unity WebGL build ready to serve
└── ProjectSettings/         # Unity 6000.7.0f1 project & build configuration
```

---

## Running the WebGL Build Locally

Unity WebGL builds cannot run directly over `file://` due to browser CORS and WebAssembly restrictions, so serve `Build/WebGL` over a local HTTP server:

### Option 1: Python (built-in)

```bash
git clone https://github.com/Yxshh07/retro-jackpot-slots.git
cd retro-jackpot-slots/Build/WebGL
python -m http.server 8080
```

Then open **[http://localhost:8080](http://localhost:8080)** in Chrome, Edge, or Firefox.

### Option 2: Node.js (`npx serve`)

```bash
npx serve Build/WebGL
```

---

## Building from the Unity Editor

1. Open the repository in Unity (**Unity `6000.7.0f1`** or compatible `2022.3 LTS+`) with the **WebGL Build Support** module installed.
2. Run **`Tools -> RetroJackpot -> 1. Setup Project & Scene`** if opening from a fresh clone without a pre-generated `Library/`.
3. Run **`Tools -> RetroJackpot -> 2. Build WebGL`** (or **File -> Build Settings -> WebGL -> Build**) to export into `Build/WebGL`.

---

## Architecture & Engineering Notes

- **Separation of Logic & Presentation:** Outcome generation (`IRngProvider`, `SystemRngProvider`, `PaytableConfig`), payout evaluation (`PayoutEvaluator`, `SpinOutcome`), and bonus state (`FeverMeter`, `BonusGambleController`) are pure C# classes decoupled from `MonoBehaviour` reel animation timing. Every spin's outcome is decided fairly upfront before the reels start moving.
- **Exact Strip Wrapping & Settle:** Instead of guessing stop positions with timers, `ReelColumn` computes the exact pixel distance required to land the target `SymbolId` onto the center payline (`offsetInCell == 0`) with a cubic ease-out curve and damped bounce—guaranteeing visual reels always match `SpinOutcome`.
- **Sprite Layering:** The cabinet sprite (`slot-machine4.png`) provides transparent reel cutouts over a backing strip (`slot-machine5.png`), letting masked `ReelColumn` viewports sit cleanly between the layers.
- **Automated Scene & Prefab Tooling:** [`SlotSceneBuilder.cs`](Assets/Editor/SlotSceneBuilder.cs) automates sprite slicing, prefab construction, scene wiring, and scripted WebGL builds (`BuildWebGLFromCli`).

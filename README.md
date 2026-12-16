# Retro Jackpot Slots

A classic 3-reel retro-arcade slot machine built in Unity (`UGUI`) around the provided cabinet, symbol, and UI sprite pack.

## Game Overview

- **Reels & Payline:** 3 vertical reels with 3 visible symbol rows per reel and an active center payline.
- **Win Condition:** Landing 3 matching symbols on the center payline triggers a payout based on the active bet (`10`, `25`, `50`, or `100` credits).
- **Paytable:**
  - `3x Lucky 7` — **50x** bet (Jackpot)
  - `3x Triple BAR` — **20x** bet
  - `3x Golden Bell` — **10x** bet
  - `3x Cherries` — **4x** bet
- **Controls:** Click **SPIN**, click the cabinet lever on the right, or press `Space` / `Enter` to spin. Use the left/right arrow buttons to adjust your bet, and open **PAYTABLE** anytime to check payouts.

## Bonus Features

- **Fever Streak Meter (2x Multiplier):** Winning spins charge a 3-pip streak meter (`FeverMeter`). Reaching 3 charges activates **FEVER 2X** for the next spin, doubling any winning payout. Missing decays the meter by one pip instead of wiping progress immediately.
- **Double or Nothing Risk Round:** After any non-jackpot win, a modal (`PopupDialogView`) offers a fair 50/50 flip (`YES` to double the win, `NO` to bank it immediately).
- **Near-Miss Anticipation:** When Reel 1 and Reel 2 land on matching symbols, Reel 3 spins slightly longer before settling to build tension without altering RNG odds.
- **Free Credit Top-Up & Retro SFX:** Running below the minimum bet opens a quick refill popup (`+500` credits), and custom retro WAV effects play for lever pulls, reel ticks, stops, and wins (with an `SFX: ON/OFF` toggle saved in `PlayerPrefs`).

## Project Structure

```text
Assets/
  Animations/          # Cabinet idle pulse animation and AnimatorController
  Editor/              # SlotSceneBuilder.cs (sprite slicing, scene/prefab setup, WebGL build)
  Prefabs/             # ReelSymbol, ReelColumn, PopupDialog, PaytableModal
  Scenes/              # MainScene.unity
  ScriptableObjects/   # DefaultPaytable.asset
  Scripts/
    Audio/             # AudioManager.cs
    Bonus/             # FeverMeter.cs, BonusGambleController.cs
    Core/              # SlotMachineManager.cs, PayoutEvaluator.cs, IRngProvider.cs, SystemRngProvider.cs
    Data/              # SymbolId.cs, SymbolConfig.cs, PaytableConfig.cs
    Reels/             # ReelColumn.cs, ReelSymbolView.cs, LeverController.cs
    UI/                # SlotHudView.cs, PopupDialogView.cs, PaytableModalView.cs
  Sounds/              # Retro arcade WAV sound effects
  UI/                  # Background, Buttons, Cabinet, Popups, Symbols
Build/
  WebGL/               # Exported Unity WebGL build
```

## Instructions to Run WebGL Build

Unity WebGL builds cannot run directly over `file://` due to browser CORS and WebAssembly restrictions, so serve `Build/WebGL` over a local HTTP server:

### Option 1: Python (built-in)
```bash
cd Build/WebGL
python -m http.server 8080
```
Then open `http://localhost:8080` in Chrome, Edge, or Firefox.

### Option 2: Node.js (`npx serve`)
```bash
npx serve Build/WebGL
```

### Building from Unity Editor
1. Open the project in Unity (`2022.3 LTS` or newer) with the **WebGL Build Support** module installed.
2. Run **Tools -> RetroJackpot -> 1. Setup Project & Scene** if opening from a fresh clone without pre-generated `Library/`.
3. Run **Tools -> RetroJackpot/2. Build WebGL** (or **File -> Build Settings -> WebGL -> Build**) and output to `Build/WebGL`.

## Thought Process & Approach

- **Separation of Logic & Presentation:** Outcome generation (`IRngProvider`, `PaytableConfig`), payout evaluation (`PayoutEvaluator`), and bonus state (`FeverMeter`, `BonusGambleController`) are plain C# classes independent of `MonoBehaviour` animation timing. That keeps the RNG fair, deterministic upfront, and easy to reason about.
- **Exact Strip Wrapping & Settle:** Instead of approximating reel stops with timed stops, `ReelColumn` calculates the exact pixel distance needed to shift the target symbol onto the center row (`offsetInCell == 0`) using a cubic ease-out curve, followed by a brief damped bounce on the strip container. This guarantees the visual landing symbol always matches the evaluated `SpinOutcome`.
- **Sprite Layering:** The cabinet artwork (`slot-machine4.png`) already has transparent reel cutouts and a matching backing strip (`slot-machine5.png`). Layering masked `ReelColumn` viewports directly between those two layers keeps the reel edges cleanly framed inside the cabinet window.

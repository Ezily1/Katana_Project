# KATANA

> A fast pixel-art 2D action platformer where you slice through enemies with a katana, back it up with a pistol, and rewind time to undo your mistakes.

**Name:** Yiğit Dutar · **Student No:** 240404020 · **GitHub:** [Ezily1](https://github.com/Ezily1)  
**Unity version:** 6000.6.7f1  
**Figma board:** _[add the Figma link here, sharing: "Anyone with the link can view"]_

---

## 1. Concept

KATANA is a side-scrolling action platformer set in a moonlit city at night. The player is a lone swordsman who runs, wall-jumps and dashes through hand-built levels, cutting down enemies with quick and heavy katana strikes and a short-range pistol. One hit can turn a fight around, so the player can rewind time by a few seconds to undo a mistake. The goal is to clear every enemy in the level and reach the exit alive.

## 2. Core Mechanic

- **The player:** runs, jumps (double jump), wall-slides and wall-jumps, dashes/rolls through attacks, slashes with the katana (light, heavy and dash-slash), shoots a 5-round pistol, and rewinds time 4 seconds with **R**.
- **Win when:** every enemy in the level is defeated and the player reaches the level exit.
- **Lose when:** health reaches 0 and the player does not rewind in time.

## 3. Controls

| Key / Input | Action |
|---|---|
| A / D | Run left / right |
| Space | Jump (hold for higher, press again in the air for double jump) |
| Hold towards a wall | Wall slide |
| Space while on a wall | Wall jump |
| S + Space | Drop through a one-way platform |
| Left Shift | Dash (air) / roll (ground), invincible while dashing |
| Left Mouse | Light attack towards the cursor |
| Right Mouse (hold) | Heavy attack (charges for 0.45 s) |
| Left Shift, then Left Mouse | Dash slash |
| E | Shoot the pistol towards the cursor (5 bullets, 10 s reload) |
| R | Rewind time 4 seconds (also works after dying) |
| ESC | Pause |

All gameplay keys can be rebound in **Settings > Controls** and are saved.

## 4. UI Vision

- **Feel:** dark, sharp and tense, but readable. Crisp pixel art on a deep purple night palette, with warm moon-yellow highlights for anything the player can interact with. Every interaction gives physical feedback: buttons squash and punch, panels pop in, the title breathes slowly.
- **Inspirations:**
  - _Katana ZERO_: the VHS / tape-rewind look used for the time-rewind screen effect and the dark neon night mood.
  - _Hotline Miami_: big, bold title text that moves on its own, so the menu never feels static.
  - _Celeste_: clean, low-resolution pixel menus that stay sharp at any screen size, with simple bouncy button feedback.
  - _Dead Cells_: a compact HUD in the corner that never covers the action.
- **How the UI helps the player:** health pips, ammo pips, the reload bar and the rewind icon sit together in one corner, so a quick glance answers "how much health do I have, can I shoot, can I rewind?". The hover colour (moon yellow) always marks the selected button, and the whole UI is scaled by whole numbers so pixel text stays sharp and easy to read.

## 5. Style Guide

| | |
|---|---|
| **Font(s)** | `PixelFont` (custom 5×7 bitmap font, titles and buttons, sizes 10/20/30) · `PixelFontSmall` (3×5, labels, size 8). Both are generated in the project and include ç, ğ, ı, İ, ö, ş, ü |
| **Colours** | `#12101C` (background) · `#2E2442` (button / panel fill) · `#4D3D6B` (panel border, button light edge) · `#E6D9A0` (moon accent, hover outline) · `#FFD14D` (hover / selected text) · `#FFFFFF` (text) |
| **Button style** | Pixel-art, 1 px dark outline (`#0D0A14`), cut corners, light top edge and dark bottom edge (bevel), 9-sliced (4 px borders), sprite swap on hover / press with a moon-yellow outline, DOTween scale and punch on interaction |
| **Reference resolution** | 384 × 216 pixel canvas, scaled by whole numbers with `PixelCanvasScaler` (5× at 1920 × 1080). Chosen instead of "1920 × 1080, Match 0.5" so pixel art and pixel fonts never blur |

## 6. Project Structure

```
Assets/
  Scenes/        Splash, MainMenu, Level01, Level02, Level03
  Scripts/
    Core/        Damage, CameraFollow, HitStop, BloodSystem, GameSettings, LevelExit, ...
    Player/      PlayerController, PlayerInputReader, PlayerGun, TimeRewind
    Combat/      Projectile, EnemyDummy
    UI/          MainMenu, HUD, UIJuice, TitleBreathe, PanelAnimator, SplashScreen, ...
    Editor/      KatanaSetup, LevelBuilder, PlayerAnimationBuilder, MainMenuBuilder, SplashBuilder, PixelFontBuilder
  Art/
    UI/          UI_Button.png, UI_Panel.png, UI_Slider_*.png, UI_Background_Menu.png
    Characters/  Player/ Player_Idle.png, Player_Run.png, Player_Dash.png (80 × 40 frames) + clips + Player.controller
    Tilesets/    Tileset_First.png + Tile_First_*.asset
    Placeholder/ temporary tiles and sprites
    Palettes/    Tile palette
    Materials/   MenuBackground.mat
  Fonts/         PixelFont, PixelFontSmall
  Prefabs/
  Audio/
  Shaders/       UIPincushion.shader
  Settings/      URP settings (Unity template)
  Plugins/       DOTween (Demigiant), left where it installs itself
```

- **Scenes in Build order:** 0 Splash · 1 MainMenu · 2 Level01 · 3 Level02 · 4 Level03
- **Levels:** Play opens Level01. A glowing door at the end of each level opens the next one (Level01 → Level02 → Level03 → Main Menu). Level01 teaches running, jumping and double jump; Level02 is a climb up a chimney of one-way platforms and a corridor on top; Level03 has a low corridor (dash slash) and an arena. Every level is closed by walls and a ceiling, and every pit has a floor. The levels are generated with **Katana > Levelleri Olustur (Level01-03)**, which paints the ground with the `Tile_First_*` tiles.
- **Naming:** PascalCase, no spaces, no Turkish characters (e.g. `UI_Button_Play.png`, `PauseMenu.cs`). One class per script, file name = class name.
- The Splash scene is generated with **Katana > Splash Sahnesi Olustur** and the main menu with **Katana > Ana Menu Olustur**.

## 7. Screen List

| # | Screen | What's on it | Goes to | Status |
|---|---|---|---|---|
| 1 | Splash | KATANA logo (scales + fades in), loading bar (Filled, Horizontal), fade out | Main Menu (auto) | Done |
| 2 | Main Menu | Breathing title, Play, Settings, About, Quit | Level01, Settings | Done |
| 3 | Settings | Tabs: Controls (resolution, brightness, key rebinding), Audio (master / SFX / music sliders), Language (English / Türkçe), Back. Opens with pop + fade, closes faster | Main Menu / Pause | Done |
| 4 | Game HUD | Health pips, ammo pips, reload bar, rewind icon, Pause button | Pause, Game Over / Win | In Unity |
| 5 | Pause | Resume, Settings, Main Menu | Game, Settings, Main Menu | Planned |
| 6 | Game Over / Win | Result (DEAD / LEVEL CLEAR), time, kills, Rewind / Restart, Main Menu | Game, Main Menu | Planned |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

| # | Where | Effect | Trigger | DOTween | Status |
|---|---|---|---|---|---|
| 1 | Main Menu buttons | Punch scale | Click | `DOPunchScale` | Done |
| 2 | Main Menu buttons | Grow on hover, squash on press | Pointer enter / down | `DOScale` + `Ease.OutBack` | Done |
| 3 | Title | Breathing | Always (loop) | `DOScale` + `SetLoops(-1, Yoyo)` | Done |
| 4 | Settings / About panels | Pop + fade in | Panel opens | `DOScale` + `Ease.OutBack`, `DOFade` (CanvasGroup) | Done |
| 5 | Settings / About panels | Shrink + fade out (faster than opening) | Back / ESC | `DOScale` + `Ease.InQuad`, `DOFade` | Done |
| 6 | Main Menu panel | Fades and pops back in after a panel closes | Back / ESC | `DOScale`, `DOFade` | Done |
| 7 | Splash logo | Scale up + fade in | Scene start | `DOScale` + `Ease.OutBack`, `DOFade` | Done |
| 8 | Splash bar | Fill, then punch (bar and logo) | Logo in / bar full | `DOTween.To` (fillAmount), `DOPunchScale` | Done |
| 9 | Splash | Fade out, then open the Main Menu | Loading done | `DOFade` (CanvasGroup) | Done |
| 10 | HUD health / ammo pips | Pop | Value changes | `DOPunchScale` | Planned |
| 11 | Game Over panel | Scale in + fade | Game ends | `DOScale`, `DOFade` | Planned |

## 9. Playtest

(Filled in class on 17 December.)

- Tester:
- What confused them:
- What they liked:
- What I changed after the test:

## 10. AI Use

- **Claude (Anthropic):** helped reorganise the project folders and file names, write the DOTween juice scripts (`UIJuice`, `TitleBreathe`, `PanelAnimator`, `SplashScreen`, `SplashBuilder`) and draft this README.
- _[Add any other AI tools you used and what for.]_

## 11. Credits & Licences

| Asset | Source | Licence |
|---|---|---|
| DOTween | [Demigiant](https://dotween.demigiant.com) | Free version, [DOTween licence](https://dotween.demigiant.com/license.php) |
| PixelFont, PixelFontSmall | Made for this project (`PixelFontBuilder`) | Own work |
| UI sprites (`UI_Button`, `UI_Panel`, `UI_Slider_*`) | Made for this project (`MainMenuBuilder`) | Own work |
| Player animations (`Player_Idle`, `Player_Run`, `Player_Dash`) | Drawn for this project in Aseprite | Own work |
| Menu background (`UI_Background_Menu.png`) | _[add source]_ | _[add licence]_ |
| Tileset (`Tileset_First.png`) | _[add source / own work]_ | _[add licence]_ |

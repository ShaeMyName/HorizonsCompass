# Horizons Compass

**Space Engineers 2 · Pulsar Modern · by ShaeMyName**

Creates a new, customizable compass on the HUD that varies whether you're on foot or in a cockpit. Currently, the compass only displays while on a planet.
If you're in a vehicle or cockpit, the compass ribbon at the top of the HUD tracks the vehicle’s heading. The numbers below it follow your camera.

[![Vehicle aligned with the camera at 352 degrees, looking down 26 degrees](Screenshots/cockpit.png)](Screenshots/cockpit.png)

## Reading the ribbon

On foot, the center marker follows your view. In a cockpit, it stays aligned with the vehicle. Diamonds mark the direction of visible GPS points. The first number is your view’s compass bearing. The second is pitch, with **0°** at the horizon, positive above and negative below.

| Shortcut | Action |
| --- | --- |
| **Ctrl + Shift + F8** | Open or close settings |
| **Ctrl + Shift + H** | Toggle the compass. Change or disable this shortcut in settings. |

You can also select **Horizons Compass** in Pulsar’s Plugins menu and click the gear. Click a switch to turn a feature on or off. Use **−** and **+** to adjust values. Changes save immediately. **Done** returns you to the previous screen.

### Looking around from the cockpit

The vehicle is still facing roughly north. The camera has turned to 109°, so you can check the terrain to your right without losing your course.

[![Vehicle facing north while the camera looks east-southeast](Screenshots/free-look.png)](Screenshots/free-look.png)

### On foot

The lighter ribbon leaves more of your view clear. You can enable the on-foot and cockpit displays independently.

[![On-foot compass facing west at 274 degrees](Screenshots/on-foot.png)](Screenshots/on-foot.png)

## Install from source

1. Install [Pulsar](https://github.com/SpaceGT/Pulsar) and launch Space Engineers 2 with **Modern**.
2. Download or clone this repository into a separate folder. Extract the archive if needed.
3. In Pulsar’s plugin sources, add a development folder using the included `HorizonsCompass.xml`. Keep the `src` folder beside it.
4. Enable **Horizons Compass**, apply and restart through Modern. If you previously installed the local DLL, disable that copy first.

The plugin runs on the client and requires natural gravity. It adds no blocks or world data. North is the projection of the universe’s positive Y axis onto the local horizon. At a pole the bearing becomes undefined. Looking straight up or down holds the last usable heading.

Preferences and diagnostics are stored in the `HorizonsCompass` folder inside the active Space Engineers 2 data directory. Each `-appData` profile has its own `settings.json` and `diagnostics.log` (created on error). To keep your v1.0.0 preferences, copy `%LOCALAPPDATA%\HorizonsCompass\settings.json` into that folder with the game closed. If the ribbon is missing, check gravity, visibility switches, opacity and the selected Pulsar profile.

## Development

Tested with Space Engineers 2 4.1.1.97 and Pulsar Modern 2.4.3 on Windows. Pulsar compiles only `src/`. The optional local build uses PowerShell, the .NET 10 SDK, a game installation and Pulsar.

```powershell
.\build.ps1 -Game 'D:\SteamLibrary\steamapps\common\SpaceEngineers2\Game2' -Pulsar 'D:\Pulsar'
```

Adjust both paths for your installation. With the .NET 10 runtime and a separate Roslyn compiler, pass `-Compiler` with the path to `csc.dll`. The build runs navigation, keyboard, HUD and loader checks. Output stays in `build/`.

[Release notes](CHANGELOG.md) · [MIT license](LICENSE) for the plugin code. The gameplay screenshots contain Space Engineers 2 artwork and are excluded from the code license.

# Sky Hoops

Android airplane game for Unity 6000.1.15f1. Fly through hoops using a 3D control stick at the bottom centre of the screen.

## Download
Get the APK from the [Releases page](../../releases). It needs a 64-bit ARM phone with Android 8 or newer.

## Play in the editor
Open this folder in Unity, open `Assets/Scenes/Main.unity`, press Play.
Drag the stick with the mouse, or use WASD / arrow keys (S or Down pulls the stick back). Space = tap, Esc = Android back button.

## Build for Android
Needs a Unity licence and the editor's **Android Build Support** module with its SDK/NDK and OpenJDK options.
Then use the menu **Sky Hoops > Build APK** (or **Build debug APK** for a debuggable build), and install with `adb install -r Builds/SkyHoops.apk`.
For Google Play, use **Build AAB** after setting your own package name and keystore in Player Settings.

## Rules
- Hoop 10 points, near the centre +5, gold hoops x3. Every 5 in a row raises the multiplier, up to x5.
- Three misses, or hitting the sea or an island, ends the run.
- Speed, turns and hoop size get harder over the first 45 hoops.

## Where to change things
- `Scripts/Core/FlightModel.cs`: turn rate, climb angle, bank
- `Scripts/Core/Course.cs`: speed, hoop size, spacing, difficulty
- `Scripts/Core/Models.cs`: plane, stick, hoop and cloud shapes
- `Scripts/Game/ControlStick.cs`: stick size, tilt, drag distance
- `Scripts/Game/Game.cs`: scoring, lives, game states

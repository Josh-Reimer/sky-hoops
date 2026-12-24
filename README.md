# Sky Hoops

Android airplane game for Unity 6000.1.15f1. Fly through hoops and shoot down balloons using a 3D control stick at the bottom centre of the screen.

## Download
Get the APK from the [Releases page](../../releases). It needs a 64-bit ARM phone with Android 8 or newer.

## Controls
- **Steer:** drag anywhere on the screen, including both sides. The stick follows your finger.
- **Shoot:** hold FIRE, or put a second finger anywhere on the screen while steering.
- The title screen has a button to choose whether dragging down climbs or dives.

## Play in the editor
Open this folder in Unity, open `Assets/Scenes/Main.unity`, press Play.
Drag with the mouse, or use WASD / arrow keys (S or Down pulls the stick back). Space or right mouse button = fire, Esc = Android back button.

## Build for Android
Needs a Unity licence and the editor's **Android Build Support** module with its SDK/NDK and OpenJDK options.
Then use the menu **Sky Hoops > Build APK** (or **Build debug APK** for a debuggable build), and install with `adb install -r Builds/SkyHoops.apk`.
For Google Play, use **Build AAB** after setting your own package name and keystore in Player Settings.

## Rules
- Hoop 10 points, near the centre +5, gold hoops x3. Every 5 in a row raises the multiplier, up to x5.
- Balloon 20 points. The sight turns red when the guns are on target. Letting a balloon past, or flying into it, costs a life.
- Losing three lives, or hitting the sea or an island, ends the run.
- Speed, turns and hoop size get harder over the first 45 hoops.

## Where to change things
- `Scripts/Core/FlightModel.cs`: turn rate, climb angle, bank
- `Scripts/Core/Course.cs`: speed, hoop size, spacing, difficulty
- `Scripts/Core/Guns.cs`: range, rate of fire, aim assist
- `Scripts/Core/Sounds.cs`: engine, wind, guns and all other sounds
- `Scripts/Core/Models.cs`: plane, stick, hoop, balloon and cloud shapes
- `Scripts/Game/ControlStick.cs`: stick size, tilt, drag distance
- `Scripts/Game/Game.cs`: scoring, lives, game states

<p align="center"><img src=".github/icon.png" width="96" alt="BoomeGranate"></p>

# BoomeGranate

A pass-the-phone word game for 2 to 12 players. The phone ticks like a bomb. Whoever holds it when the pomegranate bursts takes the card.

Made for Unity 6 (6000.0 or newer). Version 0.1.7.

## Put it on an Android phone

1. Unity Hub > Installs > gear icon on your Unity 6 version > Add modules > tick **Android Build Support** and both items under it (OpenJDK, Android SDK & NDK Tools) > Install.
2. On the phone: Settings > About phone > tap **Build number** 7 times. This unlocks Developer options. Then Settings > System > Developer options > switch on **USB debugging**. (Samsung: Build number is under About phone > Software information, and Developer options is at the bottom of Settings.)
3. Connect the phone by USB and accept the prompt on its screen.
4. In this folder, double-click **Controls > Build BoomeGranate.bat**. It builds the APK and installs it on the connected phone. Unity does not need to be open. The first build takes the longest because Unity imports the project and converts the code to 64-bit.

The APK is saved as `Builds/BoomeGranate.apk`, also when no phone is connected.

The same build is in Unity's top menu: **BoomeGranate > Build and Run on Phone**. To open the project there: Unity Hub > Projects > Add > Add project from disk > pick the `BoomeGranate` folder.

To try it on the computer, press Play with the Game view set to a portrait size such as 1080x2340.

## Change things

| What | Where |
| --- | --- |
| Cards | `Assets/BoomeGranate/Resources/BoomeGranate/Cards.txt`, one card per line, field order on the first line |
| Interface text (English, Greek) | `Scripts/App/Texts.cs` |
| Fuse times | `Fuses` in `Scripts/App/Settings.cs` |
| Sounds | WAV files in `Resources/BoomeGranate/Audio`, keep the file names |
| Icon | `Assets/BoomeGranate/Icon`, keep the file names. Other sizes are in `ArtSource/Icons`, the 3D model is `ArtSource/icon.py` (Blender) |
| Rules | `Scripts/Core/Match.cs` |

Rules tests: Window > General > Test Runner > EditMode > Run All.

Fonts are cut-down versions of Dela Gothic One and Commissioner, both under the SIL Open Font License (`Assets/BoomeGranate/Licenses`).

## License

MIT for my own work. The fonts keep their own licenses. Made by [Antreas Kouloumis](https://www.antreaskouloumis.com).

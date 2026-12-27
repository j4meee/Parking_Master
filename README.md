# Parking Master

Parking Master is a single-player 3D driving game built with Unity 6.3 for the Year 3, Term 1 Game Development final project at CADT.

Drive into the green bay, line up the car and hold it still for **one second**. Start with forward parking, reverse between parked cars, then parallel park beside the kerb before time runs out.

[Rules](#rules) · [Controls](#controls) · [Setup](#setup) · [Play a downloaded build](#play-a-downloaded-build) · [Team](#team-members-and-contributions)

## Gameplay video

[Watch the Parking Master gameplay video](https://youtu.be/QTZq5-RfquM)

## Playable build download

[Open the build folder on Google Drive](https://drive.google.com/drive/folders/1VxMt69w7N3tR6tAvaRr7r5k96X5sadaA?usp=sharing) and follow the [instructions for your platform](#play-a-downloaded-build).

## Inspiration and credits

*Car Parking Multiplayer* by olzhass inspired the tight-space parking challenges. Choose **Credits** on the main menu or **View Credits** after the final score to watch a 32-second credit roll in the selected language. Select **Skip** or press **Esc** to return to the main menu early.

The credits use a separate dusk scene and an original instrumental, *After Hours*, generated with OpenAI Sound. Menu artwork is credited to jcomp / Magnific.

## Objective

Complete all three parking challenges. Finish quickly and protect your lives to earn a higher score.

| Level | Challenge | Time limit | How to park |
| --- | --- | ---: | --- |
| 1 | Forward parking | 60 s | Drive nose-first into the wide bay. |
| 2 | Reverse parking | 45 s | Back into the bay between parked cars. |
| 3 | Parallel parking | 40 s | Line up beside the kerb. Either direction is accepted. |

## Main menu and features

- **Play** starts Level 1 from the 3D café street menu. **Select Level** opens a horizontal list of all three challenges.
- **English / ភាសាខ្មែរ** switches the menu, instructions, driving display, pause screen and results between English and Khmer. The game remembers your choice the next time you play.
- **How to Play** opens the controls page. Select **Next** to read the parking rules and **Back** to return to the controls.
- **Driving display** shows the level, lives, time remaining, parking progress, speed and gear.
- **Sound effects** provide feedback for menu actions, damage, parking confirmation, the countdown, pause, winning and losing.

## Rules

1. **Fit inside the bay.** All four corners of the car must be inside the marked area. Face the direction required by the level and stay within **15°** of the bay's alignment.
2. **Stop and hold for one second.** The car must move at **0.02 m/s or less** and turn at **0.01 rad/s or less**. The progress bar starts filling as soon as all conditions are met. Leaving the bay, turning out of alignment or moving too fast resets it.
3. **Protect your three lives.** An obstacle collision costs one life when the impact speed perpendicular to the surface reaches **1 m/s**. Objects tagged `DamageOnContact` also cost a life on contact, even at low speed. Each level allows **1.5 seconds** between damage events.
4. **Beat the timer.** Running out of time or losing your last life ends the attempt. Choose **Retry** to try again.
5. **Advance to the next challenge.** Select **Next Level** after Levels 1 and 2. Completing Level 3 opens the final results screen.

### Scoring

Each successful park earns **500 points** plus **100 points per remaining life**. The game rounds the time left up to the next whole second and awards **10 points per second**.

The game saves your best score for each level on this device. Open **Select Level** to see your records.

| Example result | Points |
| --- | ---: |
| Successful parking | 500 |
| 29.4 seconds left, rounded up to 30 | 300 |
| 2 lives left | 200 |
| **Total** | **1,000** |

## Controls

| Input | Action |
| --- | --- |
| **W / S** | Drive forward / reverse |
| **A / D** | Steer left / right |
| **Space** | Brake and hold the car still |
| **Mouse movement** | Rotate the camera around the car |
| **Left mouse button** | Choose a menu option or language |
| **Left / Right arrow** | Scroll through levels or switch How to Play pages |
| **Esc** | Pause or resume driving, or return from a menu panel |

To restart while driving, press **Esc** and choose **Restart**.

## Unity version and requirements

| Component | Details |
| --- | --- |
| Unity Editor | [6000.3.8f1](ProjectSettings/ProjectVersion.txt) (Unity 6.3 LTS) |
| Rendering and input | Universal Render Pipeline (URP) and Unity Input System |
| Interface | Unity UI, TextMesh Pro and UI Toolkit |
| Frame rate | [60 FPS target](Assets/Scripts/Managers/FrameRateLimiter.cs). Actual performance depends on the hardware. |
| Development tools | Unity Hub, Git and Git Large File Storage (Git LFS) |

An internet connection is needed on first setup to download large assets and restore the [Unity packages](Packages/manifest.json).

## Setup

1. Install Unity Hub, Unity Editor **6000.3.8f1**, Git and Git LFS.
2. Open a terminal in the folder where you want to keep the project and run the following commands.

   ```bash
   git lfs install
   git clone https://github.com/j4meee/Parking_Master.git
   cd Parking_Master
   git lfs pull
   ```

3. In Unity Hub, choose **Add project from disk**. Select the folder containing `Assets`, `Packages` and `ProjectSettings`.
4. Open the project with the specified Editor version. Wait for Unity to restore packages and import assets.

Keep Unity's `.meta` files alongside their assets so references in scenes and prefabs stay intact.

## Play in the Unity Editor

1. Open [MainMenu.unity](Assets/Scenes/MainMenu.unity) and press **Play** in the Unity toolbar.
2. Choose **English** or **ភាសាខ្មែរ** in the upper-right corner.
3. Select **Play** to begin Level 1 or **Select Level** to practice a specific challenge.
4. Drive toward the green bay. Rotate the camera to check the corners of the car.
5. Line up the car and hold **Space** until the parking bar reaches **100%**.
6. Press the Unity toolbar's **Play** button again to exit Play Mode.

## Project structure

| Path | Contents |
| --- | --- |
| [Assets/Scenes](Assets/Scenes) | Main menu, three playable levels and credits |
| [Assets/Scenes/Testing](Assets/Scenes/Testing) | Environment, gameplay and localization test scenes |
| [Assets/Prefabs](Assets/Prefabs) | Reusable environment and UI objects |
| [Assets/Scripts/Vehicle](Assets/Scripts/Vehicle) and [Camera](Assets/Scripts/Camera) | Car movement, steering, braking and camera controls |
| [Assets/Scripts/Gameplay](Assets/Scripts/Gameplay) | Parking validation, collision damage and lives |
| [Assets/Scripts/Managers](Assets/Scripts/Managers) | Game states, level transitions, scoring and frame rate |
| [Assets/Scripts/UI](Assets/Scripts/UI) and [Audio](Assets/Scripts/Audio) | Menu navigation, driving display, result panels and sound playback |
| [Assets/Scripts/Localization](Assets/Scripts/Localization) | Language selection, text updates and Khmer font sizing |
| [Assets/Localization](Assets/Localization) | English and Khmer translations, fonts, layouts and styles |

### English and Khmer support

[LanguageManager.cs](Assets/Scripts/Localization/LanguageManager.cs) loads **77 translation entries** from [translations.json](Assets/Localization/Translations/translations.json). It saves the selected language in `PlayerPrefs` under `SelectedLanguage` and notifies the UI when the selection changes.

Khmer labels use **Noto Sans Khmer** and UI Toolkit's Advanced Text Generator to position vowels and stacked consonants. The original menu buttons and gameplay controls handle player input in both languages.

To edit a translation, keep its key unchanged and save the JSON as UTF-8. Some gameplay messages are matched by their English text. If you change an English prompt, update the matching string in the gameplay code too. Check both languages in [LocalizationTest](Assets/Scenes/Testing/LocalizationTest.unity) and in the affected game scene.

## Create a playable build

1. Open **File → Build Profiles** in Unity and select **Windows** or **macOS**. Install the corresponding build support module through Unity Hub if needed.
2. Check the [scene list](ProjectSettings/EditorBuildSettings.asset). Enable these five scenes in order. Leave the development test scenes out of the build.

   | Build index | Scene |
   | ---: | --- |
   | 0 | [MainMenu](Assets/Scenes/MainMenu.unity) |
   | 1 | [Level1](Assets/Scenes/Level1.unity) |
   | 2 | [Level2](Assets/Scenes/Level2.unity) |
   | 3 | [Level3](Assets/Scenes/Level3.unity) |
   | 4 | [Credits](Assets/Scenes/Credits.unity) |

3. Choose **Build** and select an empty output folder outside `Assets`.
4. On the target platform, launch the game and check the main menu, all three levels and the credits.
5. For Windows, zip the executable, its `_Data` folder and all accompanying runtime files together. For macOS, zip the entire `.app` bundle with its executable permissions intact.

## Play a downloaded build

Download the ZIP for your platform from the [build folder](#playable-build-download). You can play without installing Unity.

- **Windows 64-bit**. Right-click `ParkingMaster-Windows.zip` and choose **Extract All**. Run `ParkingMaster.exe` from the extracted folder. Keep `UnityPlayer.dll`, `ParkingMaster_Data` and the other runtime files alongside the executable.
- **macOS 12 or later (Intel or Apple Silicon)**. Double-click `ParkingMaster-macOS.zip` in Finder to extract it, then open `ParkingMaster.app`.

Choose **How to Play** to review the controls and parking rules or **Play** to begin.

## Team members and contributions

| Team member | Contributions |
| --- | --- |
| **Kim Sambath** | Built the vehicle controls, wheel physics and third-person camera. Revised the reverse and parallel parking layouts, added direction checks, guide arrows and contact damage, and created Khmer road signs. Added city backgrounds and skyboxes, restyled the menus and HUD, and fixed countdown and parking progress display issues. |
| **Samnang Rithybot** | Implemented parking zone detection, four-corner checks, alignment and speed checks, and the one-second hold. Added collision damage, lives and parking progress tracking. Built English and Khmer localization, adjusted Khmer text rendering, and added the bilingual credits scene, music and final results link. |
| **Hem Eamsocheat** | Built the parking lot environments, lighting, target bay highlight and 3D street menu. Created the level selector, How to Play pages, driving HUD, pause and result panels, and the main menu Credits button. Added interface and gameplay sound effects and set the 60 FPS target. |
| **Eng Vathana** | Implemented the countdown, pause and resume, win and loss handling, scoring, level loading, retries and progression. Saved each level's best score and displayed it on the Select Level screen. |

## Asset references and credits

The following assets are used in the main menu, the three parking levels and the credits.

| Asset | Creator or source | Used in project |
| --- | --- | --- |
| [After Hours](Assets/Audio/AfterHours.wav) | Generated with OpenAI Sound | Credits music |
| [Car Kit 3.1](Assets/kenney_car-kit/License.txt) | Kenney | Parked vehicles and traffic cones (`sedan`, `suv`, `taxi`, `cone`) |
| [City Kit Commercial 2.1](Assets/License.txt) | Kenney | Background city skyline, corner shop, and parasols (`building-a`–`n`, `building-skyscraper-a`–`e`, `detail-parasol-a`/`b`) |
| [City Kit Roads 2.2](Assets/kenney_city-kit-roads/License.txt) | Kenney | Main menu street tiles, crosswalks, barriers, and lamps (`road-straight`, `road-crossing`, `road-crossroad-path`, `construction-barrier`, `light-curved`) |
| [City Kit Suburban 2.0](Assets/kenney_city-kit-suburban_20/License.txt) | Kenney | Suburban houses, trees, fences, and planters (`building-type-a`–`d`, `tree-large`, `tree-small`, `fence-low`, `planter`) |
| [Game Icons](Assets/kenney_game-icons/license.txt) | Kenney Vleugels | Menu and HUD icons plus 9-sliced box (`exit`, `fastForward`, `home`, `information`, `left`, `massiveMultiplayer`, `menuGrid`, `mouse`, `next`, `pause`, `return`, `right`, `stop`, `target`, `trophy`, `warning`) |
| [Interface Sounds 1.0](Assets/kenney_interface-sounds/License.txt) | Kenney | Menu and HUD feedback SFX (`confirmation_001`/`002`/`004`, `drop_003`, `error_006`/`007`, `glass_004`, `maximize_008`, `minimize_008`, `toggle_001`/`002`) |
| [Skyboxes 1.0](Assets/kenney_skyboxes/License.txt) | Kenney | Daytime, morning, and night skyboxes (`skybox-day`, `skybox-morning`, `skybox-night`) |
| [Menu UI Panels & Buttons](Assets/Materials/MenuUI) | jcomp on Magnific | Glossy menu window, inset cards, and buttons (`Window`, `Inset`, `Gold`, `Pink`, `Teal`, `Ice`) |
| [Cartoon Sports Car](<Assets/Models/Car/Cartoon Sports Car/prefabs/CARRERA.prefab>) | Creator unconfirmed | Player vehicle and main menu hero car (`CARRERA`) |
| [Khmer Road Signs](Assets/Materials/Environment/RoadSigns) | Project asset | Street signs used in scenes (`Stop`, `ParkingRight`) |
| [HUD Life Heart](Assets/Prefabs/UI/LifeHeart.png) | Project asset | Lives indicator icon in gameplay HUD (`LifeHeart`) |
| [Noto Sans Khmer](https://fonts.google.com/noto/specimen/Noto+Sans+Khmer) | Noto project | Khmer UI font ([NotoSansKhmer-Regular.ttf](Assets/Localization/Fonts/NotoSansKhmer-Regular.ttf)) |
| [TextMesh Pro](<Assets/TextMesh Pro>) | Unity | English UI font (`LiberationSans SDF`) and numeric HUD labels |

The linked Kenney asset packs are distributed under CC0. Other third-party assets retain their own licenses.

## Tutorial references

| Reference | Author | Topic |
| --- | --- | --- |
| [Create a car with Wheel colliders](https://docs.unity3d.com/6000.3/Documentation/Manual/WheelColliderTutorial.html) | Unity | Set up the car body, suspension and wheel colliders. |
| [WheelCollider](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/WheelCollider.html) | Unity | Control steering, motor torque and braking. |
| [WheelCollider.GetWorldPose](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/WheelCollider.GetWorldPose.html) | Unity | Match the visible wheels to their simulated positions and rotations. |

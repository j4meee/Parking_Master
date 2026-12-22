# Parking Master

Parking Master is a single-player 3D driving game built in Unity for the Year 3, Term 1 Game Development final project at CADT.

Drive into a marked bay, line up the car and hold it still for two seconds. The first level gives you a wide space to practice. The next two ask you to reverse between cars and parallel park beside a kerb.

## Gameplay video

**Video link** — Pending.

## Playable build download

**Windows download** — Pending. You can [play in the Unity Editor](#play-in-the-unity-editor) using the project source.

## Objective

Complete all three parking challenges before each level’s timer runs out. Park quickly and protect your lives to earn a higher score.

## Rules

- You start each level with **three lives**. Running out of time or losing your last life ends the attempt.
- A collision with an obstacle costs one life if the impact speed perpendicular to the surface reaches **1 m/s**. Gentle taps below that threshold are ignored. The three level scenes give you **1.5 seconds** between damage events.
- Fit all four corners of the car inside the highlighted bay. Face the required direction and stay within **15°** of the bay’s alignment.
- Brake until your speed is **0.2 m/s or less**. Keep all parking conditions satisfied for **two continuous seconds**. Moving too fast, turning too far or crossing a boundary resets the progress bar.
- After a successful attempt, select **NEXT LEVEL** to continue. Level 3 ends with the completion screen. Select **RETRY** to improve your score or **MAIN MENU** to return home.

Each successful park earns **500 points**, plus **10 points per remaining second** (rounded up) and **100 points per remaining life**. Finishing with 30 seconds and two lives left earns 1,000 points.

### Level configuration

| Level | Challenge | Time limit | How to park |
| --- | --- | ---: | --- |
| 1 | Forward parking | 60 s | Drive nose-first into the wide bay. |
| 2 | Reverse parking | 45 s | Back into the bay between parked cars. |
| 3 | Parallel parking | 40 s | Line up beside the kerb. Either direction is accepted. |

Choose **PLAY** to start at Level 1 or **SELECT LEVEL** to practice any challenge directly.

## Controls

| Input | Action |
| --- | --- |
| **W** | Accelerate forward |
| **S** | Reverse |
| **A / D** | Steer left / right |
| **Space** | Brake |
| **Mouse movement** | Rotate the camera around the car |
| **Esc** | Pause or resume driving, or close a main menu panel |
| **Left mouse button** | Choose a menu option |

To start the current level over while driving, press **Esc** and choose **RESTART**.

## Unity version and requirements

- **Unity Editor** — [6000.3.8f1](ProjectSettings/ProjectVersion.txt) (Unity 6.3).
- **Rendering** — Universal Render Pipeline (URP).
- **Input** — Keyboard and mouse through Unity’s Input System.
- **Development tools** — Unity Hub, Git and Git Large File Storage (Git LFS).
- **Internet connection** — Required to fetch large assets and restore the [Unity packages](Packages/manifest.json) on first setup.

## Setup

1. Install Unity Hub, Unity Editor **6000.3.8f1**, Git and Git LFS.
2. Open a terminal in the folder where you want to keep the project. Run these commands to clone the repository and download the large assets.

   ```bash
   git lfs install
   git clone https://github.com/j4meee/Parking_Master.git
   cd Parking_Master
   git lfs pull
   ```

3. In Unity Hub, choose **Add project from disk**. Select the `Parking_Master` folder containing `Assets`, `Packages` and `ProjectSettings`.
4. Open the project with the specified Editor version. Wait for Unity to restore packages and import assets.
5. In the Project window, open [Assets/Scenes/MainMenu.unity](Assets/Scenes/MainMenu.unity).

Keep Unity’s `.meta` files alongside their assets so references in scenes and prefabs stay intact.

## Play in the Unity Editor

1. Open `Assets/Scenes/MainMenu.unity`. The scenes in `Assets/Scenes/Testing` are for development.
2. Press **Play** in the Unity toolbar, then select **PLAY** in the game menu.
3. Drive toward the highlighted bay. Use the mouse to check the corners of the car.
4. Hold **Space** once you are aligned. Watch the parking bar in the upper-right corner fill to **100%**.
5. Select **NEXT LEVEL** after Levels 1 and 2. If you run out of time or lives, select **RETRY**.
6. Press the Unity toolbar’s **Play** button again to exit Play Mode.

## Create a playable build

1. Open **File → Build Profiles** in Unity and select Windows. Install Windows build support through Unity Hub if needed.
2. Check the [scene list](ProjectSettings/EditorBuildSettings.asset). Enable these four scenes in order so the game launches at the main menu.

   | Build index | Scene |
   | ---: | --- |
   | 0 | [MainMenu](Assets/Scenes/MainMenu.unity) |
   | 1 | [Level1](Assets/Scenes/Level1.unity) |
   | 2 | [Level2](Assets/Scenes/Level2.unity) |
   | 3 | [Level3](Assets/Scenes/Level3.unity) |

3. Choose **Build** and select an empty output folder outside `Assets`.
4. Launch the executable. Test level selection, pause, retry, both loss conditions and the full run from Level 1 through Level 3.
5. Zip the entire output folder, including the executable, its `_Data` folder and the generated runtime files. After uploading the archive, add the download link above.

## Play a downloaded build

1. Once the [Windows build](#playable-build-download) is available, download the ZIP file and extract it completely.
2. Open the extracted folder and run the game’s `.exe` file. Keep the accompanying files in place.
3. Select **HOW TO PLAY** to review the controls or **PLAY** to begin.

The standalone build runs without Unity Editor.

## Team members and contributions

| Team member | Contributions |
| --- | --- |
| **Eng Vathana** | Game states, countdown, scoring, pause and resume, scene loading, level progression and gameplay integration. |
| **Samnang Rithybot** | Four-corner parking validation, alignment and speed checks, two-second confirmation, collision damage, lives, HUD updates and gameplay events. |
| **Kim Sambath** | Vehicle physics, wheel controls, third-person camera, parking direction checks and adjustments to the reverse and parallel parking layouts. |
| **Hem Eamsocheat** | Parking environments, lighting, target bay highlights, main menu, level selection, driving HUD, pause and result panels. |

## Asset references and credits

| Asset | Creator or source | Use |
| --- | --- | --- |
| [Car Kit 3.1](Assets/kenney_car-kit/License.txt) | Kenney | Vehicle and parking environment assets |
| [City Kit Roads 2.2](Assets/kenney_city-kit-roads/License.txt) | Kenney | Road and street assets |
| [City Kit Suburban 2.0](Assets/kenney_city-kit-suburban_20/License.txt) | Kenney | Buildings and surrounding scenery |
| [Game Icons](Assets/kenney_game-icons/license.txt) | Kenney Vleugels | Interface icons |
| [Cartoon Sports Car](<Assets/Models/Car/Cartoon Sports Car/prefabs/CARRERA.prefab>) | Creator unconfirmed | Player vehicle model |
| [TextMesh Pro](<Assets/TextMesh Pro>) | Unity | Menu labels, timer, speed and parking feedback |

The four linked Kenney license files specify CC0. Other third-party assets retain their own licenses.

## Tutorial references

| Reference | Author | Topic |
| --- | --- | --- |
| [Create a car with Wheel colliders](https://docs.unity3d.com/6000.3/Documentation/Manual/WheelColliderTutorial.html) | Unity | Set up the car body, suspension and wheel colliders. |
| [WheelCollider](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/WheelCollider.html) | Unity | Control steering, motor torque and braking. |
| [WheelCollider.GetWorldPose](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/WheelCollider.GetWorldPose.html) | Unity | Match the visible wheels to their simulated positions and rotations. |

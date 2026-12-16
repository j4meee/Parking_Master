# Assets/Scripts — Folder Organization

Keep each MonoBehaviour in its own .cs file named after the class, placed in the folder for its system (always move .cs and .cs.meta together in Unity or via git mv):

- Vehicle/ — Player car physics & controls (PlayerCarController.cs) — **Kim Sambath**
- Camera/ — Third-person camera rigs (CameraFollow.cs) — **Kim Sambath**
- Environment/ — Shared palette & level visual helpers (ParkingPalette.cs, TargetBayHighlight.cs) — **Hem Eamsocheat**
- UI/ — Gameplay HUD, menus & result panels (UIManager.cs) — **Hem Eamsocheat**
- Gameplay/ — Parking validation, collision & health (ParkingZone.cs, HealthSystem.cs) — **Samnang Rithybot**
- Managers/ — Core loop, level progression & audio (GameManager.cs, LevelManager.cs, AudioManager.cs) — **Eng Vathana / Hem Eamsocheat**

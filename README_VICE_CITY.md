# Vice City 86 — Open-World Action Game (Blender 5.3 + Unity 6)

Welcome to **Vice City 86**, a 3D GTA: Vice City-inspired open-world game modeled in **Blender 5.3** and built for **Unity 6 (`6000.6.10f1`)**.

---

## Quick Start (1-Click Auto-Build in Unity 6)
Because Unity 6 requires an active **Unity Hub** sign-in session to build scenes and `.exe` players:
1. Open **Unity Hub** and make sure you are signed in.
2. Click **Add -> Add project from disk** and select:
   `c:\Users\prann\Downloads\JVL_City_Windows_Release\ViceCityUnityProject`
3. Open the project in Unity **`6000.6.10f1`**:
   - On open, `ViceCityProjectBuilder` automatically imports all 18 Blender models, generates GPU-instanced Vice materials, creates the 1,600m × 1,600m multi-region world (`Assets/Scenes/ViceCity.unity`), and places Tommy in front of his villa.
   - Press **Play (▶)** inside Unity Editor to play immediately!
4. **Export Windows `.exe`**:
   - Inside Unity Editor, click **`ViceCity -> 2. Build Complete Game & Windows EXE`**, **OR**
   - Double-click `ViceCityUnityProject\build_windows_exe.bat` (while Unity Hub is open) to compile `ViceCity_Windows_Build\ViceCityGame.exe`.

---

## Controls
| Action | Key / Button |
|---|---|
| Move / Drive | `W A S D` or Arrow Keys |
| Sprint / Car Nitro Boost | `Left Shift` |
| Jump / Car Handbrake Drift | `Space` |
| Aim & Shoot | `Mouse` + `Left Mouse Button` (hold for SMG / Assault Rifle), `Right Mouse Button` (Zoom) |
| **Punch Button** | `Z` key or HUD **`PUNCH [Z]`** button |
| **Kick Button** | `X` / `V` key or HUD **`KICK [X]`** button |
| **Throw Frag Grenade** | `G` key or HUD **`BOMB [G]`** button |
| Switch Weapons | `1` Fists · `2` Pistol · `3` SMG · `4` Combat Shotgun · `5` M16 Assault Rifle (or Mouse Wheel) |
| Enter / Exit / Jack Vehicle | `F` |
| Interact / Home Rest / **Breach Bank Vault** | `E` |
| **Mission Select Menu** | `M` key or HUD **`MISSIONS [M]`** button |
| Toggle Vice FM Synthwave Radio / Rob Supermarket | `R` |
| Toggle Controls Card / Pause | `H` / `Esc` |

---

## Walk-In Enterable Buildings
1. **Tommy's Starfish Villa** (`115, 0, -45` on Ocean Drive): Walk inside and press **`E`** to heal to 100 HP, clear low heat, save your Home Respawn point, and spawn a fresh **Vice Cheetah** outside.
2. **Vice Gun Shop** (`25, 0, -95`): Walk inside to browse and buy weapons/gear (`F1` SMG \$350, `F2` Combat Shotgun \$600, `F3` M16 Assault Rifle \$850, `F4` Kevlar Armor \$200, `F5` Frag Grenades x3 \$300).
3. **Vice Mart 24/7 Supermarket** (`25, 0, 55`): Walk inside to buy healing snacks & Espresso speed boost (`F1–F3`), or press **`R`** to rob the cash register (`+$450` + 1 Wanted Star).
4. **Vice National Bank** (`-85, 0, 40`): Walk through the grand marble portico into the lobby, head to the rear **Steel Vault Door**, and press **`E`** to plant a thermal breach charge (`1.5s` blast swings the `VaultDoor` open 105° and triggers 4-Star Police alert).
5. **Pay 'n' Spray Garage** (`-95, 0, -110`): Drive any vehicle through the neon arch to repaint your car and clear all Wanted Stars!

---

## World Regions & 10,000-NPC Crowd
- **Big Cities (Downtown & Uptown Metropolis)**: Multi-avenue neon skyline with skyscrapers, pastel Art Deco hotels, cruising AI traffic, and `5,200` city citizens.
- **Ocean Drive & Vice Beach**: Boardwalk hotels, palm trees, golden beach, turquoise Atlantic Ocean, and `2,400` beachgoers.
- **Emerald Pine Forest**: Western highway surrounded by 450+ evergreen pine & palm trees and `1,400` forest hikers/travelers.
- **Vice Ridge Mountains**: Procedural 3D mountain range rising up to 135m with a driveable mountain road leading up to the **Mountain Summit Hideout (`-640, 52, 260`)** and `1,000` mountain travelers.
- *Performance Architecture (`MegaCrowdManager.cs`)*: Keeps **10,000 live NPCs** simulated across all 4 regions, dynamically binding the nearest 45 citizens to full articulated Blender `NPC_Character` bodies (`NPCController`) while rendering distant crowds via GPU-instanced batches (`Graphics.DrawMeshInstanced`).

---

## 7 Story Missions (Walk into Pink Corona or Press `[M]`)
1. **Welcome to Vice City (\$800)** — Timed Ocean Drive checkpoint race in Tommy's white Vice Cheetah.
2. **Locked & Loaded: Police War (\$3,000)** — Gear up inside the **Vice Gun Shop** (unlocks Shotgun, M16 Rifle, SMG & Grenades), then battle and defeat **12 armed VCPD Police Officers** using guns, grenades, punches (`Z`), and kicks (`X`).
3. **The Great Vice Bank Robbery (\$15,000)** — Storm **Vice National Bank**, eliminate 4 armed lobby guards, breach the **Steel Vault Door (`E`)**, grab **3 Gold Briefcases** inside the open vault, fight past a **5-Star VCPD Lockdown**, and escape through the Emerald Pine Forest up to the **Mountain Summit Hideout**!
4. **Neon Courier (\$1,800)** — Timed 3-briefcase pickup run across Downtown.
5. **Dockside Ambush (\$3,200)** — Defeat 5 Shark Cartel guards at Vice Port Docks and recover contraband.
6. **Heat on Ocean Drive (\$4,500)** — Steal the Cartel Gold Cheetah and lose a 3-Star chase at Pay 'n' Spray.
7. **Kingpin of Vice City (\$20,000)** — Defeat the Cartel Boss & 5 SMG bodyguards at Starfish Plaza to unlock **Infinite SMG Ammo** and Kingpin Free Roam.

---

## Blender 5.3 Assets (`BlenderModels/`)
All 18 models were generated with [`generate_vice_city_models.py`](BlenderModels/generate_vice_city_models.py) and saved as both editable `.blend` files in [`BlenderModels/blend/`](BlenderModels/blend/) (including the full showcase [`ViceCity_AllAssets.blend`](BlenderModels/blend/ViceCity_AllAssets.blend)) and Unity-ready `.fbx` files in [`ViceCityUnityProject/Assets/Models/`](ViceCityUnityProject/Assets/Models/).

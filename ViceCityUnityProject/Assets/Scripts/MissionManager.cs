using System.Collections.Generic;
using UnityEngine;

namespace ViceCity
{
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        public GameObject NPCPrefab;
        public GameObject BriefcasePrefab;
        public GameObject CheetahPrefab;

        public int CurrentMissionIndex { get; private set; } // 0..6 for 7 missions, 7 = Free Roam/Kingpin
        public bool IsMissionActive { get; private set; }
        public string ActiveMissionTitle { get; private set; } = "";
        public string ActiveObjectiveText { get; private set; } = "Walk into Pink Corona or press [M] to pick a Mission";
        public float MissionTimer { get; private set; }
        public bool HasTimer { get; private set; }
        public Vector3 CurrentObjectivePos { get; private set; }
        public bool HasObjectiveTarget { get; private set; }

        private int _stage;
        private int _collectedCount;
        private int _killCount;
        private GameObject _startCorona;
        private GameObject _objectiveMarker;
        private readonly List<GameObject> _spawnedProps = new List<GameObject>();
        private readonly List<NPCController> _missionEnemies = new List<NPCController>();
        private ViceVehicleController _missionTargetCar;

        private static readonly string[] MissionTitles =
        {
            "1: WELCOME TO VICE CITY ($800)",
            "2: LOCKED & LOADED: POLICE WAR ($3,000)",
            "3: THE GREAT VICE BANK ROBBERY ($15,000)",
            "4: NEON COURIER ($1,800)",
            "5: DOCKSIDE AMBUSH ($3,200)",
            "6: HEAT ON OCEAN DRIVE ($4,500)",
            "7: KINGPIN OF VICE CITY ($20,000)"
        };

        private static readonly Vector3[] MissionStartPoints =
        {
            new Vector3(95f, 0f, -52f),    // 1: Outside Tommy's Villa
            new Vector3(25f, 0f, -72f),    // 2: Outside Gun Shop (Police War)
            new Vector3(-85f, 0f, 16f),    // 3: Outside Vice National Bank (Bank Robbery)
            new Vector3(25f, 0f, 34f),     // 4: Outside Supermarket
            new Vector3(-95f, 0f, -92f),   // 5: Near Pay 'n' Spray
            new Vector3(-120f, 0f, 95f),   // 6: Downtown Plaza
            new Vector3(-165f, 0f, 195f)   // 7: Starfish Cartel Plaza
        };

        // Landmark positions
        private static readonly Vector3 GunShopDoorPos = new Vector3(25f, 0f, -84f);
        private static readonly Vector3 BankLobbyPos = new Vector3(-85f, 0f, 38f);
        private static readonly Vector3 BankVaultPos = new Vector3(-85f, 0f, 47.5f);
        private static readonly Vector3 MountainSummitPos = new Vector3(-640f, 52f, 260f);
        private static readonly Vector3 DocksPos = new Vector3(-210f, 0f, -240f);
        private static readonly Vector3 PayNSprayPos = new Vector3(-95f, 0f, -110f);
        private static readonly Vector3 CartelPlazaPos = new Vector3(-180f, 0f, 240f);
        private static readonly Vector3 HomeFrontPos = new Vector3(95f, 0f, -45f);

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            SpawnStartCorona();
        }

        public string[] GetMissionList() => MissionTitles;

        public void LaunchMissionDirect(int missionIdx)
        {
            if (missionIdx < 0 || missionIdx >= MissionTitles.Length) return;
            CleanupMissionObjects();
            CurrentMissionIndex = missionIdx;
            StartMission(missionIdx);
        }

        private void SpawnStartCorona()
        {
            if (_startCorona != null) Destroy(_startCorona);
            if (CurrentMissionIndex >= MissionTitles.Length)
            {
                ActiveMissionTitle = "KINGPIN FREE ROAM";
                ActiveObjectiveText = "Press [M] anytime to replay any Mission (Police War, Bank Robbery, etc.)!";
                HasObjectiveTarget = false;
                return;
            }

            Vector3 pos = MissionStartPoints[CurrentMissionIndex];
            _startCorona = CreateGlowingCorona("MissionStartCorona", pos, new Color(1f, 0.22f, 0.65f, 0.55f), 2.5f);
            CurrentObjectivePos = pos;
            HasObjectiveTarget = true;
            ActiveMissionTitle = "AVAILABLE: " + MissionTitles[CurrentMissionIndex];
            ActiveObjectiveText = "Walk into Pink Corona (or press [M] to jump straight into any Mission)";
        }

        private void Update()
        {
            TommyPlayerController player = TommyPlayerController.Instance;
            if (player == null) return;

            if (!IsMissionActive && _startCorona != null && CurrentMissionIndex < MissionTitles.Length)
            {
                float d = Vector3.Distance(player.transform.position, _startCorona.transform.position);
                if (d < 3.2f)
                {
                    StartMission(CurrentMissionIndex);
                }
            }

            if (!IsMissionActive) return;

            if (HasTimer)
            {
                MissionTimer -= Time.deltaTime;
                if (MissionTimer <= 0f)
                {
                    FailActiveMission("Time ran out!");
                    return;
                }
            }

            UpdateActiveMission(player);
        }

        private void StartMission(int idx)
        {
            CleanupMissionObjects();
            if (_startCorona != null) Destroy(_startCorona);

            IsMissionActive = true;
            _stage = 0;
            _collectedCount = 0;
            _killCount = 0;
            HasTimer = false;
            ActiveMissionTitle = MissionTitles[idx];

            switch (idx)
            {
                case 0: // Welcome to Vice City
                    HasTimer = true;
                    MissionTimer = 90f;
                    SpawnCheckpoint(new Vector3(90f, 0f, 45f));
                    ActiveObjectiveText = "Drive to Checkpoint 1/3 along Ocean Drive!";
                    ViceHUDManager.Instance?.ShowDialogue("KEN: Grab your white Vice Cheetah out front and hit the 3 Ocean Drive checkpoints!", 6f);
                    break;

                case 1: // Police War
                    TommyPlayerController.Instance.AddShotgunAmmo(48);
                    TommyPlayerController.Instance.AddRifleAmmo(180);
                    TommyPlayerController.Instance.AddSMGAmmo(120);
                    TommyPlayerController.Instance.AddGrenades(4);
                    TommyPlayerController.Instance.Damageable.Heal(100f, 100f);
                    TommyPlayerController.Instance.SelectWeapon(PlayerWeaponType.AssaultRifle);

                    if (EnterableBuildingZone.CurrentPlayerBuilding != null &&
                        EnterableBuildingZone.CurrentPlayerBuilding.Kind == BuildingKind.GunShop)
                    {
                        BeginPoliceWarStage();
                    }
                    else
                    {
                        SetObjectiveMarker(GunShopDoorPos, Color.yellow);
                        ActiveObjectiveText = "Enter the Vice Gun Shop to gear up for the Police War!";
                        ViceHUDManager.Instance?.ShowDialogue("TOMMY: Let's hit the Gun Shop first — Shotgun, M16 & Grenades unlocked! Step inside!", 6f);
                    }
                    break;

                case 2: // The Great Vice Bank Robbery
                    if (EnterableBuildingZone.BankInstance != null)
                    {
                        EnterableBuildingZone.BankInstance.ResetBankVault();
                    }
                    SpawnBankGuards();
                    SetObjectiveMarker(BankLobbyPos, new Color(1f, 0.85f, 0.15f));
                    ActiveObjectiveText = "Storm Vice National Bank & eliminate all 4 Bank Guards (0/4)!";
                    ViceHUDManager.Instance?.ShowDialogue("HEIST CREW: Storm Vice National Bank, drop the 4 guards, and blow the Vault Door [E]!", 6.5f);
                    break;

                case 3: // Neon Courier
                    HasTimer = true;
                    MissionTimer = 110f;
                    SpawnBriefcases(new[]
                    {
                        new Vector3(90f, 0.4f, 60f),
                        new Vector3(-15f, 0.4f, -15f),
                        new Vector3(-95f, 0.4f, 95f)
                    });
                    ActiveObjectiveText = "Collect 3 Neon Cash Briefcases across Downtown (0/3)!";
                    ViceHUDManager.Instance?.ShowDialogue("SONNY: Three briefcases got scattered downtown. Grab all 3 before time expires!", 6f);
                    break;

                case 4: // Dockside Ambush
                    SpawnCartelSquad(DocksPos, 5, false);
                    SpawnBriefcases(new[] { DocksPos + new Vector3(0f, 0.4f, 4f) });
                    SetObjectiveMarker(DocksPos, Color.red);
                    ActiveObjectiveText = "Wipe out the 5 Shark Cartel Guards at Vice Port Docks (0/5)!";
                    ViceHUDManager.Instance?.ShowDialogue("TOMMY: Time to clean out the Docks. Watch out—those Cartel boys carry SMGs!", 6f);
                    break;

                case 5: // Heat on Ocean Drive
                    SpawnGoldTargetCheetah(new Vector3(-135f, 0.2f, 110f));
                    SetObjectiveMarker(new Vector3(-135f, 0f, 110f), Color.yellow);
                    ActiveObjectiveText = "Steal the Gold Vice Cheetah parked Downtown!";
                    ViceHUDManager.Instance?.ShowDialogue("LANCE: The Cartel's Gold Cheetah is staked out by VCPD. Boost it and hit Pay 'n' Spray!", 6f);
                    break;

                case 6: // Kingpin of Vice City
                    SpawnCartelSquad(CartelPlazaPos, 5, true);
                    SetObjectiveMarker(CartelPlazaPos, Color.red);
                    ActiveObjectiveText = "Defeat Diaz's Boss & 5 SMG Enforcers at Starfish Plaza!";
                    ViceHUDManager.Instance?.ShowDialogue("TOMMY: This city is mine. Take down the Boss and his guards at Starfish Plaza!", 6.5f);
                    break;
            }
        }

        private void BeginPoliceWarStage()
        {
            _stage = 1;
            _killCount = 0;
            Vector3 center = TommyPlayerController.Instance.transform.position;
            SpawnPoliceWave(center, 6);
            WantedSystem.Instance?.SetWantedStars(4);
            HasObjectiveTarget = false;
            ActiveObjectiveText = "POLICE WAR: Defeat 12 VCPD Police Officers (0/12) with Guns, Grenades, Punch [Z] or Kick [X]!";
            ViceHUDManager.Instance?.ShowDialogue("VCPD DISPATCH: All units open fire! Fight through 12 officers with Guns [1-5], [G] Grenades, [Z] Punch, [X] Kick!", 6.5f);
        }

        private void SpawnPoliceWave(Vector3 nearPos, int count)
        {
            if (NPCPrefab == null) return;
            for (int i = 0; i < count; i++)
            {
                float ang = i * (360f / count) * Mathf.Deg2Rad;
                Vector3 pos = nearPos + new Vector3(Mathf.Cos(ang) * 18f, 0.2f, Mathf.Sin(ang) * 18f);
                GameObject go = Instantiate(NPCPrefab, pos, Quaternion.identity);
                go.name = $"Mission_PoliceOfficer_{i}";
                NPCController npc = go.AddComponent<NPCController>();
                npc.IsMissionUnit = true;
                npc.Configure(NPCRole.PoliceOfficer, new Color(0.10f, 0.18f, 0.44f), 90f);
                AttachMinimapDot(go, new Color(0.25f, 0.65f, 1f));
                _missionEnemies.Add(npc);
            }
        }

        private void SpawnBankGuards()
        {
            if (NPCPrefab == null) return;
            Vector3[] spots =
            {
                new Vector3(-91f, 0.2f, 36f),
                new Vector3(-79f, 0.2f, 36f),
                new Vector3(-89f, 0.2f, 43f),
                new Vector3(-81f, 0.2f, 43f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                GameObject go = Instantiate(NPCPrefab, spots[i], Quaternion.Euler(0, 180, 0));
                go.name = $"BankGuard_{i}";
                NPCController npc = go.AddComponent<NPCController>();
                npc.IsMissionUnit = true;
                npc.Configure(NPCRole.CartelEnemy, new Color(0.12f, 0.14f, 0.18f), 95f);
                AttachMinimapDot(go, Color.red);
                _missionEnemies.Add(npc);
            }
        }

        private void SpawnCartelSquad(Vector3 center, int guards, bool includeBoss)
        {
            if (NPCPrefab == null) return;
            for (int i = 0; i < guards; i++)
            {
                float ang = i * (360f / guards) * Mathf.Deg2Rad;
                Vector3 pos = center + new Vector3(Mathf.Cos(ang) * 9f, 0.2f, Mathf.Sin(ang) * 9f);
                GameObject go = Instantiate(NPCPrefab, pos, Quaternion.identity);
                go.name = $"CartelGuard_{i}";
                NPCController npc = go.AddComponent<NPCController>();
                npc.IsMissionUnit = true;
                npc.Configure(NPCRole.CartelEnemy, new Color(0.75f, 0.12f, 0.22f), 110f);
                AttachMinimapDot(go, Color.red);
                _missionEnemies.Add(npc);
            }

            if (includeBoss)
            {
                GameObject bossGo = Instantiate(NPCPrefab, center + Vector3.up * 0.2f, Quaternion.identity);
                bossGo.name = "CartelBoss";
                bossGo.transform.localScale = Vector3.one * 1.15f;
                NPCController boss = bossGo.AddComponent<NPCController>();
                boss.IsMissionUnit = true;
                boss.Configure(NPCRole.CartelBoss, new Color(0.95f, 0.72f, 0.12f), 420f);
                AttachMinimapDot(bossGo, new Color(1f, 0.85f, 0.1f));
                _missionEnemies.Add(boss);
            }
        }

        private void SpawnBriefcases(Vector3[] positions)
        {
            foreach (Vector3 p in positions)
            {
                GameObject bc = BriefcasePrefab != null
                    ? Instantiate(BriefcasePrefab, p, Quaternion.identity)
                    : GameObject.CreatePrimitive(PrimitiveType.Cube);
                bc.name = "MissionBriefcase";
                bc.transform.localScale = Vector3.one * 1.3f;
                AttachMinimapDot(bc, Color.yellow);
                _spawnedProps.Add(bc);
            }
        }

        private void SpawnGoldTargetCheetah(Vector3 pos)
        {
            if (CheetahPrefab == null) return;
            GameObject go = Instantiate(CheetahPrefab, pos, Quaternion.identity);
            go.name = "TargetGoldCheetah";
            ViceVehicleController vc = go.AddComponent<ViceVehicleController>();
            vc.VehicleName = "Cartel Gold Cheetah";
            vc.MaxForwardSpeed = 38f;
            vc.RepaintCar(new Color(1f, 0.78f, 0.12f));
            AttachMinimapDot(go, Color.yellow);
            _missionTargetCar = vc;
            _spawnedProps.Add(go);
        }

        private void SpawnCheckpoint(Vector3 pos)
        {
            if (_objectiveMarker != null) Destroy(_objectiveMarker);
            _objectiveMarker = CreateGlowingCorona("CheckpointCorona", pos, new Color(0f, 0.94f, 1f, 0.55f), 4.2f);
            CurrentObjectivePos = pos;
            HasObjectiveTarget = true;
        }

        private void SetObjectiveMarker(Vector3 pos, Color col)
        {
            if (_objectiveMarker != null) Destroy(_objectiveMarker);
            _objectiveMarker = CreateGlowingCorona("ObjectiveCorona", pos, new Color(col.r, col.g, col.b, 0.5f), 3.2f);
            CurrentObjectivePos = pos;
            HasObjectiveTarget = true;
        }

        public void NotifyVisitedGunShop()
        {
            if (IsMissionActive && CurrentMissionIndex == 1 && _stage == 0)
            {
                BeginPoliceWarStage();
            }
        }

        public void NotifyBankVaultBreached()
        {
            if (IsMissionActive && CurrentMissionIndex == 2 && _stage == 1)
            {
                _stage = 2;
                _collectedCount = 0;
                SpawnBriefcases(new[]
                {
                    BankVaultPos + new Vector3(-2.5f, 0.45f, 1.8f),
                    BankVaultPos + new Vector3(0f, 0.45f, 2.2f),
                    BankVaultPos + new Vector3(2.5f, 0.45f, 1.8f)
                });
                SetObjectiveMarker(BankVaultPos + Vector3.forward * 2f, Color.yellow);
                ActiveObjectiveText = "Walk inside the Open Vault and grab 3 Gold Briefcases (0/3)!";
            }
        }

        public void NotifyPayNSprayUsed()
        {
            if (IsMissionActive && CurrentMissionIndex == 5 && _stage == 1)
            {
                CompleteActiveMission(4500, "HOT WHEELS COOLED OFF!");
            }
            else if (IsMissionActive && CurrentMissionIndex == 1 && _stage == 2)
            {
                CompleteActiveMission(3000, "POLICE WAR SURVIVED!");
            }
        }

        public void NotifyNPCDied(NPCController npc)
        {
            if (!IsMissionActive) return;

            if (CurrentMissionIndex == 1 && _stage == 1 && npc.Role == NPCRole.PoliceOfficer)
            {
                _killCount++;
                ActiveObjectiveText = $"POLICE WAR: Defeat VCPD Officers ({_killCount}/12)!";
                if (_killCount < 12 && _missionEnemies.FindAll(e => e != null && !e.GetComponent<DamageableEntity>().IsDead).Count <= 2)
                {
                    SpawnPoliceWave(TommyPlayerController.Instance.transform.position, Mathf.Min(5, 12 - _killCount));
                }
                if (_killCount >= 12)
                {
                    _stage = 2;
                    SetObjectiveMarker(PayNSprayPos, Color.cyan);
                    ActiveObjectiveText = "All 12 Officers down! Escape to Pay 'n' Spray or survive until heat clears!";
                    ViceHUDManager.Instance?.ShowDialogue("12 OFFICERS DOWN! Hit Pay 'n' Spray or lose your Wanted Stars to finish!", 5.5f);
                }
            }
            else if (CurrentMissionIndex == 2 && _stage == 0 && _missionEnemies.Contains(npc))
            {
                _killCount++;
                ActiveObjectiveText = $"Eliminate Bank Guards ({_killCount}/4)!";
                if (_killCount >= 4)
                {
                    _stage = 1;
                    SetObjectiveMarker(BankVaultPos, Color.yellow);
                    ActiveObjectiveText = "Walk up to the Steel Vault Door & press [E] to breach it!";
                    ViceHUDManager.Instance?.ShowDialogue("Guards down! Approach the Steel Vault Door at the back and press [E]!", 5.5f);
                }
            }
            else if (CurrentMissionIndex == 4 && _stage == 0 && _missionEnemies.Contains(npc))
            {
                _killCount++;
                ActiveObjectiveText = $"Eliminate Shark Cartel Guards ({_killCount}/5)!";
                if (_killCount >= 5)
                {
                    _stage = 1;
                    SetObjectiveMarker(DocksPos + new Vector3(0, 0, 4), Color.yellow);
                    ActiveObjectiveText = "Grab the Contraband Briefcase!";
                }
            }
            else if (CurrentMissionIndex == 6 && _missionEnemies.Contains(npc))
            {
                _killCount++;
                int alive = 0;
                foreach (NPCController e in _missionEnemies)
                {
                    if (e != null && !e.GetComponent<DamageableEntity>().IsDead) alive++;
                }
                ActiveObjectiveText = $"Defeat Starfish Cartel Plaza Squad ({6 - alive}/6)!";
                if (alive == 0)
                {
                    TommyPlayerController.Instance.InfiniteSMGUnlocked = true;
                    CompleteActiveMission(20000, "VICE CITY CONQUERED — KINGPIN UNLOCKED!");
                }
            }
        }

        private void UpdateActiveMission(TommyPlayerController player)
        {
            // Spin briefcases and check pickup
            for (int i = _spawnedProps.Count - 1; i >= 0; i--)
            {
                GameObject prop = _spawnedProps[i];
                if (prop == null) continue;
                if (prop.name == "MissionBriefcase")
                {
                    prop.transform.Rotate(Vector3.up, 110f * Time.deltaTime);
                    if (Vector3.Distance(player.transform.position, prop.transform.position) < 2.6f)
                    {
                        Destroy(prop);
                        _spawnedProps.RemoveAt(i);
                        _collectedCount++;
                        ViceAudioSynthesizer.Instance?.PlayPickup();
                        OnBriefcasePickedUp();
                    }
                }
            }

            switch (CurrentMissionIndex)
            {
                case 0: // 3 Ocean Drive Checkpoints
                    if (Vector3.Distance(player.transform.position, CurrentObjectivePos) < 5.5f)
                    {
                        _stage++;
                        ViceAudioSynthesizer.Instance?.PlayPickup();
                        if (_stage == 1)
                        {
                            SpawnCheckpoint(new Vector3(90f, 0f, 185f));
                            ActiveObjectiveText = "Drive to Checkpoint 2/3!";
                        }
                        else if (_stage == 2)
                        {
                            SpawnCheckpoint(new Vector3(25f, 0f, 185f));
                            ActiveObjectiveText = "Turn West to Final Checkpoint 3/3!";
                        }
                        else
                        {
                            CompleteActiveMission(800, "OCEAN DRIVE RUN COMPLETE!");
                        }
                    }
                    break;

                case 1: // Police War escape stage
                    if (_stage == 2 && (WantedSystem.Instance == null || WantedSystem.Instance.WantedStars == 0))
                    {
                        CompleteActiveMission(3000, "POLICE WAR VICTORY!");
                    }
                    break;

                case 2: // Bank Robbery escape to Mountain Summit Hideout
                    if (_stage == 3)
                    {
                        if (Vector3.Distance(player.transform.position, MountainSummitPos) < 12f)
                        {
                            WantedSystem.Instance?.ClearWanted();
                            CompleteActiveMission(15000, "GREAT VICE BANK HEIST COMPLETE!");
                        }
                    }
                    break;

                case 3: // Neon Courier final return
                    if (_stage == 1 && Vector3.Distance(player.transform.position, HomeFrontPos) < 5.5f)
                    {
                        CompleteActiveMission(1800, "NEON COURIER COMPLETE!");
                    }
                    break;

                case 4: // Dockside Ambush final return
                    if (_stage == 2 && Vector3.Distance(player.transform.position, HomeFrontPos) < 5.5f)
                    {
                        CompleteActiveMission(3200, "DOCKSIDE AMBUSH COMPLETE!");
                    }
                    break;

                case 5: // Heat on Ocean Drive
                    if (_stage == 0 && _missionTargetCar != null && player.CurrentVehicle == _missionTargetCar)
                    {
                        _stage = 1;
                        WantedSystem.Instance?.SetWantedStars(3);
                        SetObjectiveMarker(PayNSprayPos, Color.cyan);
                        ActiveObjectiveText = "3-STAR CHASE! Drive the Gold Cheetah into Pay 'n' Spray!";
                        ViceHUDManager.Instance?.ShowDialogue("VCPD CHASE! Lose the cops at Pay 'n' Spray to the South-West!", 5.5f);
                    }
                    break;
            }
        }

        private void OnBriefcasePickedUp()
        {
            if (CurrentMissionIndex == 2 && _stage == 2)
            {
                ActiveObjectiveText = $"Grab Gold Briefcases inside Vault ({_collectedCount}/3)!";
                if (_collectedCount >= 3)
                {
                    _stage = 3;
                    WantedSystem.Instance?.SetWantedStars(5);
                    SetObjectiveMarker(MountainSummitPos, Color.green);
                    ActiveObjectiveText = "5-STAR HEIST! Escape through the Pine Forest up to Mountain Summit Hideout!";
                    ViceHUDManager.Instance?.ShowDialogue("GOT THE GOLD! Fight past the cops, grab a getaway car outside, and drive West up the Mountain Summit!", 7f);
                }
            }
            else if (CurrentMissionIndex == 3)
            {
                ActiveObjectiveText = $"Collect Neon Briefcases ({_collectedCount}/3)!";
                if (_collectedCount >= 3)
                {
                    _stage = 1;
                    SetObjectiveMarker(HomeFrontPos, Color.yellow);
                    ActiveObjectiveText = "Deliver the cash back to Tommy's Villa!";
                }
            }
            else if (CurrentMissionIndex == 4 && _collectedCount >= 1)
            {
                _stage = 2;
                SetObjectiveMarker(HomeFrontPos, Color.yellow);
                ActiveObjectiveText = "Return the shipment to Tommy's Villa!";
            }
        }

        private void CompleteActiveMission(int cashReward, string bannerText)
        {
            IsMissionActive = false;
            HasTimer = false;
            HasObjectiveTarget = false;
            CleanupMissionObjects();

            if (TommyPlayerController.Instance != null)
            {
                TommyPlayerController.Instance.AddCash(cashReward);
            }

            ViceAudioSynthesizer.Instance?.PlayMissionPassed();
            ViceHUDManager.Instance?.ShowSplash($"MISSION PASSED!\n{bannerText}\n+${cashReward}", new Color(1f, 0.84f, 0.25f), 4.2f);

            CurrentMissionIndex = Mathf.Min(CurrentMissionIndex + 1, MissionTitles.Length);
            SpawnStartCorona();
        }

        public void FailActiveMission(string reason)
        {
            if (!IsMissionActive) return;
            IsMissionActive = false;
            HasTimer = false;
            HasObjectiveTarget = false;
            CleanupMissionObjects();
            ViceHUDManager.Instance?.ShowDialogue($"MISSION FAILED: {reason} — Retry anytime via Corona or [M].", 5f);
            SpawnStartCorona();
        }

        private void CleanupMissionObjects()
        {
            if (_objectiveMarker != null) Destroy(_objectiveMarker);
            foreach (GameObject p in _spawnedProps)
            {
                if (p != null) Destroy(p);
            }
            _spawnedProps.Clear();

            foreach (NPCController npc in _missionEnemies)
            {
                if (npc != null) Destroy(npc.gameObject);
            }
            _missionEnemies.Clear();
            _missionTargetCar = null;
        }

        private GameObject CreateGlowingCorona(string objName, Vector3 pos, Color col, float radius)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = objName;
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos + Vector3.up * 1.6f;
            go.transform.localScale = new Vector3(radius * 2f, 1.6f, radius * 2f);

            Material mat = new Material(Shader.Find("Standard"));
            mat.SetFloat("_Mode", 3);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            mat.color = col;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(col.r, col.g, col.b) * 2.5f);
            go.GetComponent<Renderer>().material = mat;

            AttachMinimapDot(go, new Color(col.r, col.g, col.b));
            return go;
        }

        private void AttachMinimapDot(GameObject parent, Color col)
        {
            GameObject blip = GameObject.CreatePrimitive(PrimitiveType.Quad);
            blip.name = "MinimapBlip";
            Destroy(blip.GetComponent<Collider>());
            blip.transform.SetParent(parent.transform);
            blip.transform.localPosition = new Vector3(0f, 38f, 0f);
            blip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            blip.transform.localScale = new Vector3(6f, 6f, 1f);
            Material m = new Material(Shader.Find("Unlit/Color"));
            m.color = col;
            blip.GetComponent<Renderer>().material = m;
        }
    }
}

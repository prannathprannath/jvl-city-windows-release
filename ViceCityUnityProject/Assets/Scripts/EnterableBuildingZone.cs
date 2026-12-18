using System.Collections;
using UnityEngine;

namespace ViceCity
{
    public enum BuildingKind
    {
        GunShop,
        Supermarket,
        TommyHome,
        Bank
    }

    public class EnterableBuildingZone : MonoBehaviour
    {
        public static EnterableBuildingZone CurrentPlayerBuilding { get; private set; }
        public static EnterableBuildingZone BankInstance { get; private set; }

        public BuildingKind Kind;
        public string DisplayName = "Building";
        public Vector3 HalfExtents = new Vector3(8.5f, 4f, 6.5f);
        public Transform VaultDoorTransform;
        public GameObject CheetahPrefab;
        public GameObject LootBriefcasePrefab;

        public bool IsPlayerInside { get; private set; }
        public bool IsVaultBreached { get; private set; }
        public bool IsBreaching { get; private set; }

        private float _interactCooldown;
        private Quaternion _vaultClosedRot;
        private bool _robbedSupermarket;

        private void Awake()
        {
            if (Kind == BuildingKind.Bank)
            {
                BankInstance = this;
                if (VaultDoorTransform != null)
                {
                    _vaultClosedRot = VaultDoorTransform.localRotation;
                }
            }
        }

        private void Update()
        {
            if (_interactCooldown > 0f) _interactCooldown -= Time.deltaTime;

            TommyPlayerController player = TommyPlayerController.Instance;
            if (player == null) return;

            bool insideNow = false;
            if (player.CurrentVehicle == null)
            {
                Vector3 localPos = transform.InverseTransformPoint(player.transform.position);
                insideNow = Mathf.Abs(localPos.x) <= HalfExtents.x &&
                            Mathf.Abs(localPos.z) <= HalfExtents.z &&
                            localPos.y >= -0.5f && localPos.y <= HalfExtents.y;
            }

            if (insideNow && !IsPlayerInside)
            {
                IsPlayerInside = true;
                CurrentPlayerBuilding = this;
                OnPlayerEntered(player);
            }
            else if (!insideNow && IsPlayerInside)
            {
                IsPlayerInside = false;
                if (CurrentPlayerBuilding == this) CurrentPlayerBuilding = null;
            }

            if (!IsPlayerInside || _interactCooldown > 0f) return;

            HandleBuildingKeys(player);
        }

        private void OnPlayerEntered(TommyPlayerController player)
        {
            if (Kind == BuildingKind.GunShop)
            {
                if (MissionManager.Instance != null)
                {
                    MissionManager.Instance.NotifyVisitedGunShop();
                }
            }

            if (ViceHUDManager.Instance != null)
            {
                string welcome = Kind switch
                {
                    BuildingKind.GunShop => "AMMUNATION VICE: Step up to the counter! Use F1-F5 or HUD buttons to buy weapons.",
                    BuildingKind.Supermarket => "VICE MART 24/7: Use F1-F3 to heal & boost, or press [R] to rob the register!",
                    BuildingKind.TommyHome => "TOMMY'S VILLA: Welcome home! Press [E] to heal, save respawn & spawn a fresh Cheetah.",
                    BuildingKind.Bank => "VICE NATIONAL BANK: Head to the rear steel vault door and press [E] to breach!",
                    _ => ""
                };
                ViceHUDManager.Instance.ShowDialogue(welcome, 5.5f);
            }
        }

        private void HandleBuildingKeys(TommyPlayerController player)
        {
            if (Kind == BuildingKind.GunShop)
            {
                if (Input.GetKeyDown(KeyCode.F1)) BuyGunShopItem(0);
                else if (Input.GetKeyDown(KeyCode.F2)) BuyGunShopItem(1);
                else if (Input.GetKeyDown(KeyCode.F3)) BuyGunShopItem(2);
                else if (Input.GetKeyDown(KeyCode.F4)) BuyGunShopItem(3);
                else if (Input.GetKeyDown(KeyCode.F5)) BuyGunShopItem(4);
            }
            else if (Kind == BuildingKind.Supermarket)
            {
                if (Input.GetKeyDown(KeyCode.F1)) BuySupermarketItem(0);
                else if (Input.GetKeyDown(KeyCode.F2)) BuySupermarketItem(1);
                else if (Input.GetKeyDown(KeyCode.F3)) BuySupermarketItem(2);
                else if (Input.GetKeyDown(KeyCode.R)) RobSupermarketRegister();
            }
            else if (Kind == BuildingKind.TommyHome)
            {
                if (Input.GetKeyDown(KeyCode.E)) UseHomeRest();
            }
            else if (Kind == BuildingKind.Bank)
            {
                if (Input.GetKeyDown(KeyCode.E) && !IsVaultBreached && !IsBreaching)
                {
                    float distToVault = VaultDoorTransform != null
                        ? Vector3.Distance(player.transform.position, VaultDoorTransform.position)
                        : Vector3.Distance(player.transform.position, transform.position + transform.forward * 4.5f);
                    if (distToVault < 7.5f)
                    {
                        TryBreachBankVault();
                    }
                    else if (ViceHUDManager.Instance != null)
                    {
                        ViceHUDManager.Instance.ShowDialogue("Walk closer to the Steel Vault Door at the back of the bank, then press [E]!", 3.5f);
                    }
                }
            }
        }

        public void BuyGunShopItem(int itemIndex)
        {
            TommyPlayerController player = TommyPlayerController.Instance;
            if (player == null) return;
            _interactCooldown = 0.25f;

            switch (itemIndex)
            {
                case 0: // SMG + 150
                    if (player.Cash < 350) { NotEnoughCash(); return; }
                    player.AddCash(-350);
                    player.AddSMGAmmo(150);
                    player.SelectWeapon(PlayerWeaponType.SMG);
                    SuccessMessage("Bought Vice SMG + 150 Ammo!");
                    break;
                case 1: // Shotgun + 48
                    if (player.Cash < 600) { NotEnoughCash(); return; }
                    player.AddCash(-600);
                    player.AddShotgunAmmo(48);
                    player.SelectWeapon(PlayerWeaponType.Shotgun);
                    SuccessMessage("Bought Combat Shotgun + 48 Shells!");
                    break;
                case 2: // Assault Rifle + 180
                    if (player.Cash < 850) { NotEnoughCash(); return; }
                    player.AddCash(-850);
                    player.AddRifleAmmo(180);
                    player.SelectWeapon(PlayerWeaponType.AssaultRifle);
                    SuccessMessage("Bought Vice M16 Rifle + 180 Ammo!");
                    break;
                case 3: // Heavy Armor
                    if (player.Cash < 200) { NotEnoughCash(); return; }
                    player.AddCash(-200);
                    player.Damageable.Heal(0f, 100f);
                    SuccessMessage("Equipped Heavy Kevlar Armor (100)!");
                    break;
                case 4: // 3 Grenades
                    if (player.Cash < 300) { NotEnoughCash(); return; }
                    player.AddCash(-300);
                    player.AddGrenades(3);
                    SuccessMessage("Bought 3 Frag Grenades! Press [G] to throw.");
                    break;
            }
        }

        public void BuySupermarketItem(int itemIndex)
        {
            TommyPlayerController player = TommyPlayerController.Instance;
            if (player == null) return;
            _interactCooldown = 0.25f;

            switch (itemIndex)
            {
                case 0:
                    if (player.Cash < 40) { NotEnoughCash(); return; }
                    player.AddCash(-40);
                    player.Damageable.Heal(40f, 0f);
                    SuccessMessage("Drank Vice Soda (+40 HP)!");
                    break;
                case 1:
                    if (player.Cash < 90) { NotEnoughCash(); return; }
                    player.AddCash(-90);
                    player.Damageable.Heal(100f, 0f);
                    SuccessMessage("Ate Miami Pizza (Full 100 HP)!");
                    break;
                case 2:
                    if (player.Cash < 120) { NotEnoughCash(); return; }
                    player.AddCash(-120);
                    player.ActivateSpeedBoost(60f);
                    SuccessMessage("Vice Espresso! 60s Super Sprint Speed!");
                    break;
            }
        }

        public void RobSupermarketRegister()
        {
            TommyPlayerController player = TommyPlayerController.Instance;
            if (player == null) return;
            if (_robbedSupermarket)
            {
                ViceHUDManager.Instance?.ShowDialogue("The Vice Mart register is already empty!", 3f);
                return;
            }
            _robbedSupermarket = true;
            _interactCooldown = 1.0f;
            player.AddCash(450);
            WantedSystem.Instance?.AddHeat(1.4f);
            ViceAudioSynthesizer.Instance?.PlayPickup();
            ViceHUDManager.Instance?.ShowDialogue("Stick-up! Grabbed $450 from Vice Mart — VCPD alerted!", 4.5f);
        }

        public void UseHomeRest()
        {
            TommyPlayerController player = TommyPlayerController.Instance;
            if (player == null) return;
            _interactCooldown = 1.2f;
            player.Damageable.RestoreFull();
            player.SetHomeRespawn(transform.position + transform.forward * 14f + Vector3.up * 0.25f);
            if (WantedSystem.Instance != null && WantedSystem.Instance.WantedStars <= 2)
            {
                WantedSystem.Instance.ClearWanted();
            }

            if (CheetahPrefab != null)
            {
                Vector3 carSpot = transform.position + transform.forward * 15.5f + transform.right * 4f;
                bool hasNearbyCar = false;
                foreach (ViceVehicleController v in Object.FindObjectsByType<ViceVehicleController>())
                {
                    if (Vector3.Distance(v.transform.position, carSpot) < 5f)
                    {
                        hasNearbyCar = true;
                        break;
                    }
                }
                if (!hasNearbyCar)
                {
                    GameObject c = Instantiate(CheetahPrefab, carSpot, Quaternion.Euler(0f, -90f, 0f));
                    c.name = "TommyHome_ViceCheetah";
                    ViceVehicleController vc = c.AddComponent<ViceVehicleController>();
                    vc.VehicleName = "Tommy's Vice Cheetah";
                    vc.MaxForwardSpeed = 37f;
                }
            }

            ViceAudioSynthesizer.Instance?.PlayPickup();
            ViceHUDManager.Instance?.ShowDialogue("TOMMY'S VILLA: Rested up! Full HP, Home Respawn saved, & Cheetah ready outside.", 4.5f);
        }

        public void TryBreachBankVault()
        {
            if (IsVaultBreached || IsBreaching) return;
            StartCoroutine(BreachVaultRoutine());
        }

        public void ResetBankVault()
        {
            StopAllCoroutines();
            IsVaultBreached = false;
            IsBreaching = false;
            if (VaultDoorTransform != null)
            {
                VaultDoorTransform.localRotation = _vaultClosedRot;
            }
        }

        private IEnumerator BreachVaultRoutine()
        {
            IsBreaching = true;
            ViceHUDManager.Instance?.ShowDialogue("THERMAL CHARGE PLANTED ON VAULT DOOR! Stand back (1.5s)...", 2.5f);
            yield return new WaitForSeconds(1.5f);

            IsBreaching = false;
            IsVaultBreached = true;

            ViceAudioSynthesizer.Instance?.PlayExplosion();
            ViceAudioSynthesizer.Instance?.PlayBankAlarm();

            if (WantedSystem.Instance != null && WantedSystem.Instance.WantedStars < 4)
            {
                WantedSystem.Instance.SetWantedStars(4);
            }

            // Swing VaultDoor outward 105 degrees based on hinge X sign
            if (VaultDoorTransform != null)
            {
                float sign = VaultDoorTransform.localPosition.x >= 0f ? 1f : -1f;
                Quaternion target = _vaultClosedRot * Quaternion.Euler(0f, 105f * sign, 0f);
                float t = 0f;
                while (t < 0.85f)
                {
                    t += Time.deltaTime;
                    VaultDoorTransform.localRotation = Quaternion.Slerp(_vaultClosedRot, target, t / 0.85f);
                    yield return null;
                }
            }

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.NotifyBankVaultBreached();
            }

            ViceHUDManager.Instance?.ShowDialogue("VAULT BREACHED! Walk inside the vault to grab the Gold Loot!", 5f);
        }

        private void NotEnoughCash()
        {
            ViceHUDManager.Instance?.ShowDialogue("Not enough cash, Tommy! Complete missions or knock out cartel guys.", 3f);
        }

        private void SuccessMessage(string msg)
        {
            ViceAudioSynthesizer.Instance?.PlayPickup();
            ViceHUDManager.Instance?.ShowDialogue(msg, 3.5f);
        }
    }
}

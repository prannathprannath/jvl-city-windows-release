using System.Collections;
using UnityEngine;

namespace ViceCity
{
    public enum PlayerWeaponType
    {
        Fists = 0,
        Pistol = 1,
        SMG = 2,
        Shotgun = 3,
        AssaultRifle = 4
    }

    [RequireComponent(typeof(CharacterController))]
    public class TommyPlayerController : MonoBehaviour
    {
        public static TommyPlayerController Instance { get; private set; }

        [Header("Movement")]
        public float WalkSpeed = 6.0f;
        public float SprintSpeed = 10.5f;
        public float JumpHeight = 1.4f;
        public float Gravity = -22f;

        [Header("Weapon Prefabs")]
        public GameObject PistolModelPrefab;
        public GameObject SMGModelPrefab;
        public GameObject ShotgunModelPrefab;
        public GameObject AssaultRifleModelPrefab;

        public bool UnlockedSMG { get; set; } = true;
        public bool UnlockedShotgun { get; set; } = false;
        public bool UnlockedRifle { get; set; } = false;
        public bool InfiniteSMGUnlocked { get; set; } = false;

        public PlayerWeaponType ActiveWeapon { get; private set; } = PlayerWeaponType.Pistol;
        public int PistolAmmo { get; private set; } = 999;
        public int SMGAmmo { get; private set; } = 120;
        public int ShotgunAmmo { get; private set; } = 0;
        public int RifleAmmo { get; private set; } = 0;
        public int FragGrenades { get; private set; } = 3;
        public int Cash { get; private set; } = 1200;

        public ViceVehicleController CurrentVehicle { get; private set; }
        public ViceVehicleController NearbyVehicle { get; private set; }
        public DamageableEntity Damageable { get; private set; }

        private CharacterController _cc;
        private CharacterAnimatorProcedural _anim;
        private GameObject _pistolInstance;
        private GameObject _smgInstance;
        private GameObject _shotgunInstance;
        private GameObject _rifleInstance;

        private float _verticalVelocity;
        private float _fireCooldown;
        private float _meleeCooldown;
        private float _grenadeCooldown;
        private float _speedBoostTimer;
        private Vector3 _respawnPos;
        private bool _isWasted;

        private void Awake()
        {
            Instance = this;
            _cc = GetComponent<CharacterController>();
            _cc.stepOffset = 0.4f;
            _cc.radius = 0.34f;
            _cc.height = 1.8f;
            _cc.center = new Vector3(0f, 0.9f, 0f);

            _anim = GetComponent<CharacterAnimatorProcedural>();
            if (_anim == null) _anim = gameObject.AddComponent<CharacterAnimatorProcedural>();

            Damageable = GetComponent<DamageableEntity>();
            if (Damageable == null)
            {
                Damageable = gameObject.AddComponent<DamageableEntity>();
            }
            Damageable.Faction = EntityFaction.Player;
            Damageable.MaxHealth = 100f;
            Damageable.Health = 100f;
            Damageable.MaxArmor = 100f;
            Damageable.Armor = 50f;
            Damageable.OnDied += HandlePlayerDied;

            _respawnPos = transform.position;
        }

        private void Start()
        {
            _anim.CacheParts();
            AttachWeaponsToSocket();
            SelectWeapon(PlayerWeaponType.Pistol);
        }

        private void AttachWeaponsToSocket()
        {
            Transform socket = _anim.WeaponSocket != null ? _anim.WeaponSocket : transform;
            _pistolInstance = SpawnWeaponAttachment(PistolModelPrefab, socket);
            _smgInstance = SpawnWeaponAttachment(SMGModelPrefab, socket);
            _shotgunInstance = SpawnWeaponAttachment(ShotgunModelPrefab, socket);
            _rifleInstance = SpawnWeaponAttachment(AssaultRifleModelPrefab, socket);
        }

        private GameObject SpawnWeaponAttachment(GameObject prefab, Transform socket)
        {
            if (prefab == null) return null;
            GameObject go = Instantiate(prefab, socket);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.SetActive(false);
            return go;
        }

        public void AddCash(int amount) => Cash = Mathf.Max(0, Cash + amount);
        public void AddSMGAmmo(int amount) { UnlockedSMG = true; SMGAmmo += amount; }
        public void AddShotgunAmmo(int amount) { UnlockedShotgun = true; ShotgunAmmo += amount; }
        public void AddRifleAmmo(int amount) { UnlockedRifle = true; RifleAmmo += amount; }
        public void AddGrenades(int amount) => FragGrenades += amount;
        public void SetHomeRespawn(Vector3 pos) => _respawnPos = pos;
        public void ActivateSpeedBoost(float duration) => _speedBoostTimer = Mathf.Max(_speedBoostTimer, duration);

        public int GetActiveAmmo()
        {
            switch (ActiveWeapon)
            {
                case PlayerWeaponType.Pistol: return PistolAmmo;
                case PlayerWeaponType.SMG: return InfiniteSMGUnlocked ? 999 : SMGAmmo;
                case PlayerWeaponType.Shotgun: return ShotgunAmmo;
                case PlayerWeaponType.AssaultRifle: return RifleAmmo;
                default: return 0;
            }
        }

        public void SelectWeapon(PlayerWeaponType weapon)
        {
            if (weapon == PlayerWeaponType.Shotgun && !UnlockedShotgun) return;
            if (weapon == PlayerWeaponType.AssaultRifle && !UnlockedRifle) return;

            ActiveWeapon = weapon;
            if (_pistolInstance != null) _pistolInstance.SetActive(weapon == PlayerWeaponType.Pistol);
            if (_smgInstance != null) _smgInstance.SetActive(weapon == PlayerWeaponType.SMG);
            if (_shotgunInstance != null) _shotgunInstance.SetActive(weapon == PlayerWeaponType.Shotgun);
            if (_rifleInstance != null) _rifleInstance.SetActive(weapon == PlayerWeaponType.AssaultRifle);

            if (_anim != null)
            {
                _anim.HasGun = weapon != PlayerWeaponType.Fists;
                _anim.HasTwoHandGun = weapon == PlayerWeaponType.Shotgun || weapon == PlayerWeaponType.AssaultRifle;
            }
        }

        private void Update()
        {
            if (_isWasted) return;
            if (ViceCameraController.Instance != null && ViceCameraController.Instance.IsPaused) return;

            if (_fireCooldown > 0f) _fireCooldown -= Time.deltaTime;
            if (_meleeCooldown > 0f) _meleeCooldown -= Time.deltaTime;
            if (_grenadeCooldown > 0f) _grenadeCooldown -= Time.deltaTime;
            if (_speedBoostTimer > 0f) _speedBoostTimer -= Time.deltaTime;

            FindClosestVehicle();

            if (Input.GetKeyDown(KeyCode.F))
            {
                if (CurrentVehicle != null) ExitCurrentVehicle();
                else if (NearbyVehicle != null) EnterVehicle(NearbyVehicle);
            }

            if (CurrentVehicle != null)
            {
                HandleDrivingInput();
                return;
            }

            HandleOnFootMovement();
            HandleWeaponSwitching();
            HandleCombat();
        }

        private void FindClosestVehicle()
        {
            NearbyVehicle = null;
            if (CurrentVehicle != null) return;

            float bestDist = 4.6f;
            ViceVehicleController[] cars = Object.FindObjectsByType<ViceVehicleController>();
            foreach (ViceVehicleController car in cars)
            {
                float d = Vector3.Distance(transform.position, car.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    NearbyVehicle = car;
                }
            }
        }

        public void EnterVehicle(ViceVehicleController car)
        {
            if (car == null) return;
            if (car.Mode == VehicleControlMode.AITraffic || car.Mode == VehicleControlMode.AIPolicePursuit)
            {
                if (WantedSystem.Instance != null)
                {
                    WantedSystem.Instance.AddHeat(car.IsPoliceCar ? 2f : 0.7f);
                }
            }

            CurrentVehicle = car;
            car.EnterVehicle(this);
            _cc.enabled = false;
            SetRenderersVisible(false);
            transform.SetParent(car.transform);
            transform.localPosition = Vector3.up * 0.5f;
            _anim.IsSeated = true;
        }

        public void ExitCurrentVehicle()
        {
            if (CurrentVehicle == null) return;
            Vector3 exitPos = CurrentVehicle.ExitPosition;
            CurrentVehicle.ExitVehicle();
            CurrentVehicle = null;

            transform.SetParent(null);
            transform.position = exitPos;
            SetRenderersVisible(true);
            _cc.enabled = true;
            _anim.IsSeated = false;
        }

        private void SetRenderersVisible(bool visible)
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.name.Contains("MinimapBlip")) continue;
                r.enabled = visible;
            }
        }

        private void HandleDrivingInput()
        {
            if (Input.GetKeyDown(KeyCode.R) && ViceAudioSynthesizer.Instance != null)
            {
                ViceAudioSynthesizer.Instance.ToggleRadio();
            }
        }

        private void HandleOnFootMovement()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 inputDir = new Vector3(h, 0f, v).normalized;

            Vector3 camFwd = ViceCameraController.Instance != null ? ViceCameraController.Instance.FlatForward : Vector3.forward;
            Vector3 camRight = ViceCameraController.Instance != null ? ViceCameraController.Instance.FlatRight : Vector3.right;

            Vector3 moveDir = (camFwd * inputDir.z + camRight * inputDir.x).normalized;
            bool isSprinting = Input.GetKey(KeyCode.LeftShift) && moveDir.sqrMagnitude > 0.01f;
            float boost = _speedBoostTimer > 0f ? 1.32f : 1f;
            float targetSpeed = (isSprinting ? SprintSpeed : WalkSpeed) * boost;

            if (_cc.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                }
            }
            _verticalVelocity += Gravity * Time.deltaTime;

            Vector3 velocity = moveDir * targetSpeed;
            velocity.y = _verticalVelocity;
            _cc.Move(velocity * Time.deltaTime);

            bool aiming = Input.GetMouseButton(1) || Input.GetMouseButton(0);
            _anim.IsAiming = aiming;
            _anim.MoveSpeed = moveDir.magnitude * targetSpeed;

            if (aiming && ActiveWeapon != PlayerWeaponType.Fists)
            {
                Quaternion aimRot = Quaternion.LookRotation(camFwd, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, aimRot, Time.deltaTime * 16f);
            }
            else if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 12f);
            }
        }

        private void HandleWeaponSwitching()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectWeapon(PlayerWeaponType.Fists);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectWeapon(PlayerWeaponType.Pistol);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectWeapon(PlayerWeaponType.SMG);
            else if (Input.GetKeyDown(KeyCode.Alpha4)) SelectWeapon(PlayerWeaponType.Shotgun);
            else if (Input.GetKeyDown(KeyCode.Alpha5)) SelectWeapon(PlayerWeaponType.AssaultRifle);

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.05f)
            {
                int dir = scroll > 0f ? 1 : -1;
                for (int step = 1; step <= 5; step++)
                {
                    int idx = (((int)ActiveWeapon + dir * step) % 5 + 5) % 5;
                    PlayerWeaponType cand = (PlayerWeaponType)idx;
                    if (cand == PlayerWeaponType.Shotgun && !UnlockedShotgun) continue;
                    if (cand == PlayerWeaponType.AssaultRifle && !UnlockedRifle) continue;
                    SelectWeapon(cand);
                    break;
                }
            }
        }

        private void HandleCombat()
        {
            // Dedicated Punch Button (Z) & Kick Button (X or V)
            if (Input.GetKeyDown(KeyCode.Z))
            {
                PerformPunch();
            }
            if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.V))
            {
                PerformKick();
            }
            if (Input.GetKeyDown(KeyCode.G))
            {
                ThrowGrenade();
            }

            bool isAuto = ActiveWeapon == PlayerWeaponType.SMG || ActiveWeapon == PlayerWeaponType.AssaultRifle;
            bool wantsFire = isAuto ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
            if (!wantsFire || _fireCooldown > 0f) return;

            switch (ActiveWeapon)
            {
                case PlayerWeaponType.Fists:
                    PerformPunch();
                    _fireCooldown = 0.36f;
                    break;

                case PlayerWeaponType.Pistol:
                    _fireCooldown = 0.25f;
                    _anim.TriggerRecoil();
                    if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlayPistolShot();
                    FireRay(38f, 62f, 0f);
                    break;

                case PlayerWeaponType.SMG:
                    if (!InfiniteSMGUnlocked && SMGAmmo <= 0) { SelectWeapon(PlayerWeaponType.Pistol); return; }
                    if (!InfiniteSMGUnlocked) SMGAmmo--;
                    _fireCooldown = 0.095f;
                    _anim.TriggerRecoil();
                    if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlaySMGShot();
                    FireRay(24f, 48f, 1.8f);
                    break;

                case PlayerWeaponType.Shotgun:
                    if (ShotgunAmmo <= 0) { SelectWeapon(PlayerWeaponType.Pistol); return; }
                    ShotgunAmmo--;
                    _fireCooldown = 0.72f;
                    _anim.TriggerRecoil();
                    if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlayShotgunShot();
                    for (int p = 0; p < 7; p++)
                    {
                        FireRay(22f, 32f, 5.5f);
                    }
                    break;

                case PlayerWeaponType.AssaultRifle:
                    if (RifleAmmo <= 0) { SelectWeapon(PlayerWeaponType.Pistol); return; }
                    RifleAmmo--;
                    _fireCooldown = 0.11f;
                    _anim.TriggerRecoil();
                    if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlayRifleShot();
                    FireRay(34f, 85f, 0.9f);
                    break;
            }
        }

        public void PerformPunch()
        {
            if (CurrentVehicle != null || _isWasted || _meleeCooldown > 0f) return;
            _meleeCooldown = 0.34f;
            _anim.TriggerPunch();
            if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlayPunch();
            ApplyMeleeHit(40f, 1.75f, 3.5f);
        }

        public void PerformKick()
        {
            if (CurrentVehicle != null || _isWasted || _meleeCooldown > 0f) return;
            _meleeCooldown = 0.42f;
            _anim.TriggerKick();
            if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlayKick();
            ApplyMeleeHit(60f, 2.2f, 7.5f);
        }

        private void ApplyMeleeHit(float damage, float reach, float knockback)
        {
            Vector3 origin = transform.position + Vector3.up * 1.0f + transform.forward * (reach * 0.5f);
            Collider[] hits = Physics.OverlapSphere(origin, reach * 0.7f);
            bool hitAny = false;
            foreach (Collider c in hits)
            {
                if (c.transform.root == transform) continue;
                DamageableEntity dmg = c.GetComponentInParent<DamageableEntity>();
                if (dmg != null && !dmg.IsDead)
                {
                    dmg.TakeDamage(damage, origin, gameObject);
                    hitAny = true;

                    CharacterController targetCC = dmg.GetComponent<CharacterController>();
                    if (targetCC != null && targetCC.enabled)
                    {
                        Vector3 push = (dmg.transform.position - transform.position).normalized * (knockback * 0.2f);
                        push.y = 0f;
                        targetCC.Move(push);
                    }

                    if (WantedSystem.Instance != null)
                    {
                        if (dmg.Faction == EntityFaction.Police) WantedSystem.Instance.AddHeat(1.0f);
                        else if (dmg.Faction == EntityFaction.Civilian) WantedSystem.Instance.AddHeat(0.6f);
                    }
                    break;
                }
            }

            if (hitAny && ViceAudioSynthesizer.Instance != null)
            {
                ViceAudioSynthesizer.Instance.PlayHit();
            }
        }

        public void ThrowGrenade()
        {
            if (CurrentVehicle != null || _isWasted || FragGrenades <= 0 || _grenadeCooldown > 0f) return;
            FragGrenades--;
            _grenadeCooldown = 0.8f;

            Camera cam = Camera.main;
            Vector3 fwd = cam != null ? cam.transform.forward : transform.forward;
            Vector3 spawnPos = transform.position + Vector3.up * 1.55f + transform.forward * 0.6f;

            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = "FragGrenade";
            g.transform.position = spawnPos;
            g.transform.localScale = Vector3.one * 0.28f;
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.15f, 0.35f, 0.12f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(1f, 0.2f, 0.4f) * 2f);
            g.GetComponent<Renderer>().material = mat;

            Rigidbody rb = g.AddComponent<Rigidbody>();
            rb.mass = 0.5f;
            rb.linearVelocity = (fwd.normalized * 16f) + Vector3.up * 5.5f;
            StartCoroutine(ExplodeGrenadeAfterDelay(g, 1.75f));
        }

        private IEnumerator ExplodeGrenadeAfterDelay(GameObject grenade, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (grenade == null) yield break;

            Vector3 pos = grenade.transform.position;
            Destroy(grenade);

            if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlayExplosion();

            Collider[] hits = Physics.OverlapSphere(pos, 7.8f);
            foreach (Collider c in hits)
            {
                DamageableEntity dmg = c.GetComponentInParent<DamageableEntity>();
                if (dmg != null && !dmg.IsDead)
                {
                    float dist = Vector3.Distance(pos, dmg.transform.position);
                    float falloff = Mathf.Clamp01(1f - dist / 8.2f);
                    float amount = dmg.Faction == EntityFaction.Player ? 28f * falloff : 185f * falloff;
                    dmg.TakeDamage(amount, pos, gameObject);

                    if (WantedSystem.Instance != null)
                    {
                        if (dmg.Faction == EntityFaction.Police) WantedSystem.Instance.AddHeat(1.5f);
                        else if (dmg.Faction == EntityFaction.Civilian) WantedSystem.Instance.AddHeat(0.9f);
                    }
                }
            }

            StartCoroutine(SpawnExplosionVFX(pos));
        }

        private IEnumerator SpawnExplosionVFX(Vector3 pos)
        {
            GameObject blast = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(blast.GetComponent<Collider>());
            blast.transform.position = pos;
            Material m = new Material(Shader.Find("Unlit/Color"));
            m.color = new Color(1f, 0.45f, 0.12f);
            blast.GetComponent<Renderer>().material = m;

            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                float s = Mathf.Lerp(1.2f, 11.5f, t / 0.35f);
                blast.transform.localScale = Vector3.one * s;
                m.color = Color.Lerp(new Color(1f, 0.65f, 0.15f), new Color(1f, 0.15f, 0.5f), t / 0.35f);
                yield return null;
            }
            Destroy(blast);
            Destroy(m);
        }

        private void FireRay(float damage, float range, float spreadDeg)
        {
            Camera cam = Camera.main;
            Vector3 rayOrigin = cam != null ? cam.transform.position : transform.position + Vector3.up * 1.45f;
            Vector3 rayDir = cam != null ? cam.transform.forward : transform.forward;

            if (spreadDeg > 0.01f)
            {
                rayDir = Quaternion.Euler(
                    Random.Range(-spreadDeg, spreadDeg),
                    Random.Range(-spreadDeg, spreadDeg),
                    0f
                ) * rayDir;
            }

            Vector3 targetPoint = rayOrigin + rayDir * range;
            if (Physics.Raycast(rayOrigin, rayDir, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.root != transform)
                {
                    targetPoint = hit.point;
                    DamageableEntity dmg = hit.collider.GetComponentInParent<DamageableEntity>();
                    if (dmg != null && !dmg.IsDead)
                    {
                        dmg.TakeDamage(damage, hit.point, gameObject);
                        if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlayHit();

                        if (WantedSystem.Instance != null)
                        {
                            if (dmg.Faction == EntityFaction.Police) WantedSystem.Instance.AddHeat(1.2f);
                            else if (dmg.Faction == EntityFaction.Civilian) WantedSystem.Instance.AddHeat(0.8f);
                        }
                    }
                }
            }

            Vector3 muzzleStart = (_anim.WeaponSocket != null)
                ? _anim.WeaponSocket.position
                : (transform.position + Vector3.up * 1.35f + transform.forward * 0.45f);
            StartCoroutine(SpawnTracer(muzzleStart, targetPoint));

            if (MegaCrowdManager.Instance != null)
            {
                MegaCrowdManager.Instance.AlertGunfire(transform.position, 28f);
            }
        }

        private IEnumerator SpawnTracer(Vector3 start, Vector3 end)
        {
            GameObject go = new GameObject("BulletTracer");
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = 0.045f;
            lr.endWidth = 0.015f;
            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(1f, 0.9f, 0.25f, 0.95f);
            lr.material = mat;
            yield return new WaitForSeconds(0.06f);
            Destroy(go);
            Destroy(mat);
        }

        private void HandlePlayerDied(GameObject attacker)
        {
            if (_isWasted) return;
            StartCoroutine(WastedRoutine());
        }

        private IEnumerator WastedRoutine()
        {
            _isWasted = true;
            if (CurrentVehicle != null) ExitCurrentVehicle();

            bool busted = WantedSystem.Instance != null && WantedSystem.Instance.WantedStars >= 2;
            if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlayWasted();
            if (ViceHUDManager.Instance != null)
            {
                ViceHUDManager.Instance.ShowSplash(busted ? "BUSTED" : "WASTED", busted ? new Color(0.2f, 0.7f, 1f) : new Color(1f, 0.2f, 0.45f), 2.8f);
            }
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.FailActiveMission("Tommy went down!");
            }

            yield return new WaitForSeconds(2.8f);

            _cc.enabled = false;
            transform.position = _respawnPos;
            _cc.enabled = true;
            Damageable.RestoreFull();
            Damageable.Armor = 50f;
            if (WantedSystem.Instance != null) WantedSystem.Instance.ClearWanted();
            _isWasted = false;
        }
    }
}

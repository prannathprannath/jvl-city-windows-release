using System.Collections.Generic;
using UnityEngine;

namespace ViceCity
{
    public enum VehicleControlMode
    {
        Parked,
        PlayerDriven,
        AITraffic,
        AIPolicePursuit
    }

    [RequireComponent(typeof(Rigidbody))]
    public class ViceVehicleController : MonoBehaviour
    {
        public string VehicleName = "Vice Cheetah";
        public bool IsPoliceCar;
        public VehicleControlMode Mode = VehicleControlMode.Parked;

        [Header("Performance")]
        public float MaxForwardSpeed = 34f;
        public float MaxReverseSpeed = 12f;
        public float Acceleration = 26f;
        public float BrakeDeceleration = 34f;
        public float SteerSpeed = 115f;
        public float NitroMultiplier = 1.45f;

        [Header("AI Waypoints")]
        public Vector3[] Waypoints;
        private int _waypointIndex;

        private Rigidbody _rb;
        private Transform _wheelFL, _wheelFR, _wheelRL, _wheelRR;
        private Quaternion _flBase, _frBase, _rlBase, _rrBase;
        private GameObject _policeLightbar;
        private Renderer _beaconRedRenderer;
        private Renderer _beaconBlueRenderer;

        private float _wheelSpinAngle;
        private float _steerAngle;
        private float _currentForwardSpeed;
        private float _sirenFlashTimer;
        private float _stuckTimer;
        private DamageableEntity _damageable;

        public float CurrentSpeed => _currentForwardSpeed;
        public TommyPlayerController Driver { get; private set; }
        public Vector3 ExitPosition => transform.position - transform.right * 2.1f + Vector3.up * 0.3f;

        private void Awake()
        {
            if (GetComponent<Collider>() == null)
            {
                BoxCollider bc = gameObject.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.72f, 0f);
                bc.size = new Vector3(2.0f, 1.15f, 4.4f);
            }
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 1350f;
            _rb.linearDamping = 0.65f;
            _rb.angularDamping = 3.2f;
            _rb.centerOfMass = new Vector3(0f, -0.35f, 0f);
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            _damageable = GetComponent<DamageableEntity>();
            if (_damageable == null)
            {
                _damageable = gameObject.AddComponent<DamageableEntity>();
                _damageable.Faction = EntityFaction.Vehicle;
                _damageable.MaxHealth = 400f;
                _damageable.Health = 400f;
            }

            CacheWheelsAndLightbar();
        }

        private void CacheWheelsAndLightbar()
        {
            Quaternion invRoot = Quaternion.Inverse(transform.rotation);
            Transform[] children = GetComponentsInChildren<Transform>(true);
            foreach (Transform t in children)
            {
                string n = t.name;
                if (n.Contains("Wheel_FL")) { _wheelFL = t; _flBase = invRoot * t.rotation; }
                else if (n.Contains("Wheel_FR")) { _wheelFR = t; _frBase = invRoot * t.rotation; }
                else if (n.Contains("Wheel_RL")) { _wheelRL = t; _rlBase = invRoot * t.rotation; }
                else if (n.Contains("Wheel_RR")) { _wheelRR = t; _rrBase = invRoot * t.rotation; }
                else if (n.Contains("PoliceLightbar"))
                {
                    _policeLightbar = t.gameObject;
                    _policeLightbar.SetActive(IsPoliceCar);
                    foreach (Renderer r in _policeLightbar.GetComponentsInChildren<Renderer>(true))
                    {
                        foreach (Material m in r.sharedMaterials)
                        {
                            if (m == null) continue;
                            if (m.name.Contains("SirenRed")) _beaconRedRenderer = r;
                            else if (m.name.Contains("SirenBlue")) _beaconBlueRenderer = r;
                        }
                    }
                }
            }
        }

        public void SetPoliceMode(bool isPolice)
        {
            IsPoliceCar = isPolice;
            if (_policeLightbar != null)
            {
                _policeLightbar.SetActive(isPolice);
            }
        }

        public void EnterVehicle(TommyPlayerController player)
        {
            Driver = player;
            Mode = VehicleControlMode.PlayerDriven;
            if (ViceAudioSynthesizer.Instance != null)
            {
                ViceAudioSynthesizer.Instance.PlayCarDoor();
            }
        }

        public void ExitVehicle()
        {
            Driver = null;
            Mode = VehicleControlMode.Parked;
            if (ViceAudioSynthesizer.Instance != null)
            {
                ViceAudioSynthesizer.Instance.PlayCarDoor();
                ViceAudioSynthesizer.Instance.SetDrivingAudio(false, 0f);
            }
        }

        public void RepaintCar(Color newColor)
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name.Contains("Car"))
                    {
                        if (!mats[i].name.Contains("Glass"))
                        {
                            mats[i].color = newColor;
                        }
                    }
                }
                r.materials = mats;
            }
            if (_damageable != null) _damageable.RestoreFull();
        }

        private void FixedUpdate()
        {
            if (Mode == VehicleControlMode.PlayerDriven && Driver != null)
            {
                DriveByPlayer();
            }
            else if (Mode == VehicleControlMode.AITraffic)
            {
                DriveTrafficAI();
            }
            else if (Mode == VehicleControlMode.AIPolicePursuit)
            {
                DrivePoliceAI();
            }
            else
            {
                // Parked drag
                Vector3 vel = _rb.linearVelocity;
                vel.x = Mathf.Lerp(vel.x, 0f, Time.fixedDeltaTime * 3.5f);
                vel.z = Mathf.Lerp(vel.z, 0f, Time.fixedDeltaTime * 3.5f);
                _rb.linearVelocity = vel;
                _currentForwardSpeed = Vector3.Dot(vel, transform.forward);
            }

            UpdateWheelVisuals();
            UpdateSirenVisuals();
        }

        private void DriveByPlayer()
        {
            float throttle = Input.GetAxisRaw("Vertical");
            float steerInput = Input.GetAxisRaw("Horizontal");
            bool handbrake = Input.GetKey(KeyCode.Space);
            bool nitro = Input.GetKey(KeyCode.LeftShift) && throttle > 0.1f;

            float topSpeed = MaxForwardSpeed * (nitro ? NitroMultiplier : 1f);
            float accel = Acceleration * (nitro ? 1.45f : 1f);

            float forwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            if (handbrake)
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, BrakeDeceleration * 1.3f * Time.fixedDeltaTime);
            }
            else if (throttle > 0.05f)
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, topSpeed, accel * Time.fixedDeltaTime);
            }
            else if (throttle < -0.05f)
            {
                float target = forwardSpeed > 1f ? 0f : -MaxReverseSpeed;
                float rate = forwardSpeed > 1f ? BrakeDeceleration : Acceleration * 0.7f;
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, target, rate * Time.fixedDeltaTime);
            }
            else
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, 9f * Time.fixedDeltaTime);
            }

            float lateralSpeed = Vector3.Dot(_rb.linearVelocity, transform.right);
            float grip = handbrake ? 2.5f : 11f;
            lateralSpeed = Mathf.MoveTowards(lateralSpeed, 0f, grip * Time.fixedDeltaTime);

            Vector3 newVel = transform.forward * forwardSpeed + transform.right * lateralSpeed;
            newVel.y = _rb.linearVelocity.y;
            _rb.linearVelocity = newVel;
            _currentForwardSpeed = forwardSpeed;

            float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 7f);
            float dirSign = forwardSpeed >= -0.2f ? 1f : -1f;
            float turnDeg = steerInput * SteerSpeed * speedFactor * dirSign * Time.fixedDeltaTime;
            if (handbrake) turnDeg *= 1.35f;

            _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, turnDeg, 0f));
            _steerAngle = Mathf.Lerp(_steerAngle, steerInput * 28f, Time.fixedDeltaTime * 10f);

            if (ViceAudioSynthesizer.Instance != null)
            {
                ViceAudioSynthesizer.Instance.SetDrivingAudio(true, Mathf.Clamp01(Mathf.Abs(forwardSpeed) / MaxForwardSpeed));
            }
        }

        private void DriveTrafficAI()
        {
            if (Waypoints == null || Waypoints.Length == 0) return;

            Vector3 target = Waypoints[_waypointIndex];
            target.y = transform.position.y;
            Vector3 toTarget = target - transform.position;
            if (toTarget.magnitude < 5.5f)
            {
                _waypointIndex = (_waypointIndex + 1) % Waypoints.Length;
                target = Waypoints[_waypointIndex];
                target.y = transform.position.y;
                toTarget = target - transform.position;
            }

            SteerAndDriveToward(toTarget, 12.5f);
        }

        private void DrivePoliceAI()
        {
            if (TommyPlayerController.Instance == null) return;
            Vector3 target = TommyPlayerController.Instance.transform.position;
            target.y = transform.position.y;
            Vector3 toTarget = target - transform.position;
            float dist = toTarget.magnitude;

            if (dist < 8.5f)
            {
                // Brake near player so police units surround instead of endlessly ramming
                Vector3 v = _rb.linearVelocity;
                v.x = Mathf.Lerp(v.x, 0f, Time.fixedDeltaTime * 4f);
                v.z = Mathf.Lerp(v.z, 0f, Time.fixedDeltaTime * 4f);
                _rb.linearVelocity = v;
                _currentForwardSpeed = Vector3.Dot(v, transform.forward);
                return;
            }

            SteerAndDriveToward(toTarget, 21f);
        }

        private void SteerAndDriveToward(Vector3 toTarget, float cruiseSpeed)
        {
            Vector3 dir = toTarget.normalized;
            float signedAngle = Vector3.SignedAngle(transform.forward, dir, Vector3.up);
            float steerNorm = Mathf.Clamp(signedAngle / 35f, -1f, 1f);

            // Detect obstacle ahead
            if (Physics.Raycast(transform.position + Vector3.up * 0.7f, transform.forward, out RaycastHit hit, 5.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.root != transform)
                {
                    cruiseSpeed *= 0.25f;
                    _stuckTimer += Time.fixedDeltaTime;
                    if (_stuckTimer > 1.2f)
                    {
                        cruiseSpeed = -6f;
                        steerNorm = -1f;
                        if (_stuckTimer > 2.2f) _stuckTimer = 0f;
                    }
                }
            }
            else
            {
                _stuckTimer = 0f;
            }

            _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, steerNorm * 85f * Time.fixedDeltaTime, 0f));
            _steerAngle = Mathf.Lerp(_steerAngle, steerNorm * 24f, Time.fixedDeltaTime * 8f);

            float fwd = Vector3.Dot(_rb.linearVelocity, transform.forward);
            fwd = Mathf.MoveTowards(fwd, cruiseSpeed, 16f * Time.fixedDeltaTime);
            Vector3 newVel = transform.forward * fwd;
            newVel.y = _rb.linearVelocity.y;
            _rb.linearVelocity = newVel;
            _currentForwardSpeed = fwd;
        }

        private void UpdateWheelVisuals()
        {
            _wheelSpinAngle += (_currentForwardSpeed / 0.35f) * Mathf.Rad2Deg * Time.fixedDeltaTime;
            Quaternion rootRot = transform.rotation;

            if (_wheelFL != null) _wheelFL.rotation = rootRot * Quaternion.Euler(_wheelSpinAngle, _steerAngle, 0f) * _flBase;
            if (_wheelFR != null) _wheelFR.rotation = rootRot * Quaternion.Euler(_wheelSpinAngle, _steerAngle, 0f) * _frBase;
            if (_wheelRL != null) _wheelRL.rotation = rootRot * Quaternion.Euler(_wheelSpinAngle, 0f, 0f) * _rlBase;
            if (_wheelRR != null) _wheelRR.rotation = rootRot * Quaternion.Euler(_wheelSpinAngle, 0f, 0f) * _rrBase;
        }

        private void UpdateSirenVisuals()
        {
            if (!IsPoliceCar || _policeLightbar == null || !_policeLightbar.activeSelf) return;

            bool sirenOn = Mode == VehicleControlMode.AIPolicePursuit ||
                           (Mode == VehicleControlMode.PlayerDriven && Input.GetKey(KeyCode.H));
            _sirenFlashTimer += Time.fixedDeltaTime * 8f;
            bool redPhase = Mathf.Sin(_sirenFlashTimer) > 0f;

            if (_beaconRedRenderer != null && _beaconRedRenderer.material != null)
            {
                _beaconRedRenderer.material.SetColor("_EmissionColor", (sirenOn && redPhase) ? Color.red * 4f : Color.red * 0.5f);
            }
            if (_beaconBlueRenderer != null && _beaconBlueRenderer.material != null)
            {
                _beaconBlueRenderer.material.SetColor("_EmissionColor", (sirenOn && !redPhase) ? new Color(0.15f, 0.5f, 1f) * 4f : new Color(0.1f, 0.25f, 0.6f) * 0.5f);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Mode != VehicleControlMode.PlayerDriven) return;

            float impact = collision.relativeVelocity.magnitude;
            if (impact < 6f) return;

            NPCController npc = collision.collider.GetComponentInParent<NPCController>();
            if (npc != null)
            {
                DamageableEntity dmg = npc.GetComponent<DamageableEntity>();
                if (dmg != null && !dmg.IsDead)
                {
                    dmg.TakeDamage(impact * 8f, collision.GetContact(0).point, Driver != null ? Driver.gameObject : gameObject);
                    if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlayHit();
                }
            }
        }
    }
}

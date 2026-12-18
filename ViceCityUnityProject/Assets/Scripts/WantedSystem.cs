using System.Collections.Generic;
using UnityEngine;

namespace ViceCity
{
    public class WantedSystem : MonoBehaviour
    {
        public static WantedSystem Instance { get; private set; }

        public GameObject NPCPrefab;
        public GameObject PoliceCruiserPrefab;
        public Vector3[] PoliceSpawnPoints;

        public int WantedStars { get; private set; }
        public float Heat { get; private set; }

        private float _cooldownTimer;
        private float _spawnTimer;
        private readonly List<NPCController> _activeOfficers = new List<NPCController>();
        private readonly List<ViceVehicleController> _activeCruisers = new List<ViceVehicleController>();

        private void Awake()
        {
            Instance = this;
        }

        public void AddHeat(float amount)
        {
            Heat = Mathf.Clamp(Heat + amount, 0f, 5.5f);
            WantedStars = Mathf.Clamp(Mathf.CeilToInt(Heat), 0, 5);
            _cooldownTimer = 24f;
        }

        public void SetWantedStars(int stars)
        {
            WantedStars = Mathf.Clamp(stars, 0, 5);
            Heat = stars;
            _cooldownTimer = 28f;
        }

        public void ClearWanted()
        {
            Heat = 0f;
            WantedStars = 0;
            DespawnAllPolice();
            if (ViceAudioSynthesizer.Instance != null)
            {
                ViceAudioSynthesizer.Instance.SetSirenActive(false);
            }
        }

        private void DespawnAllPolice()
        {
            foreach (NPCController cop in _activeOfficers)
            {
                if (cop != null) Destroy(cop.gameObject);
            }
            _activeOfficers.Clear();

            foreach (ViceVehicleController car in _activeCruisers)
            {
                if (car != null && car.Mode == VehicleControlMode.AIPolicePursuit)
                {
                    Destroy(car.gameObject);
                }
            }
            _activeCruisers.Clear();
        }

        private void Update()
        {
            _activeOfficers.RemoveAll(c => c == null || c.GetComponent<DamageableEntity>().IsDead);
            _activeCruisers.RemoveAll(c => c == null || c.Mode != VehicleControlMode.AIPolicePursuit);

            if (WantedStars == 0)
            {
                if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.SetSirenActive(false);
                return;
            }

            if (ViceAudioSynthesizer.Instance != null)
            {
                ViceAudioSynthesizer.Instance.SetSirenActive(true);
            }

            _cooldownTimer -= Time.deltaTime;
            if (_cooldownTimer <= 0f)
            {
                Heat = Mathf.Max(0f, Heat - 1f);
                WantedStars = Mathf.Clamp(Mathf.CeilToInt(Heat), 0, 5);
                _cooldownTimer = 18f;
                if (WantedStars == 0)
                {
                    ClearWanted();
                    return;
                }
            }

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = 5f;
                MaintainPoliceForce();
            }
        }

        private void MaintainPoliceForce()
        {
            if (TommyPlayerController.Instance == null || PoliceSpawnPoints == null || PoliceSpawnPoints.Length == 0) return;

            int desiredOfficers = Mathf.Min(5, WantedStars + 1);
            int desiredCruisers = WantedStars >= 2 ? Mathf.Min(2, WantedStars - 1) : 0;

            if (NPCPrefab != null && _activeOfficers.Count < desiredOfficers)
            {
                Vector3 sp = PickSpawnPointAwayFromPlayer(28f);
                GameObject copGo = Instantiate(NPCPrefab, sp, Quaternion.identity);
                copGo.name = "VCPD_Officer";
                NPCController cop = copGo.AddComponent<NPCController>();
                cop.Configure(NPCRole.PoliceOfficer, new Color(0.10f, 0.18f, 0.42f), 85f);
                AttachPoliceBlip(copGo);
                _activeOfficers.Add(cop);
            }

            if (PoliceCruiserPrefab != null && _activeCruisers.Count < desiredCruisers)
            {
                Vector3 sp = PickSpawnPointAwayFromPlayer(42f);
                GameObject carGo = Instantiate(PoliceCruiserPrefab, sp, Quaternion.identity);
                carGo.name = "VCPD_PursuitCruiser";
                ViceVehicleController car = carGo.AddComponent<ViceVehicleController>();
                car.VehicleName = "VCPD Cruiser";
                car.SetPoliceMode(true);
                car.Mode = VehicleControlMode.AIPolicePursuit;
                car.MaxForwardSpeed = 28f;
                _activeCruisers.Add(car);
            }
        }

        private Vector3 PickSpawnPointAwayFromPlayer(float minRange)
        {
            Vector3 pPos = TommyPlayerController.Instance.transform.position;
            Vector3 best = PoliceSpawnPoints[Random.Range(0, PoliceSpawnPoints.Length)];
            for (int i = 0; i < PoliceSpawnPoints.Length; i++)
            {
                Vector3 cand = PoliceSpawnPoints[Random.Range(0, PoliceSpawnPoints.Length)];
                float d = Vector3.Distance(cand, pPos);
                if (d >= minRange && d <= 90f)
                {
                    best = cand;
                    break;
                }
            }
            best.y = 0.25f;
            return best;
        }

        private void AttachPoliceBlip(GameObject go)
        {
            GameObject blip = GameObject.CreatePrimitive(PrimitiveType.Quad);
            blip.name = "MinimapBlip";
            Destroy(blip.GetComponent<Collider>());
            blip.transform.SetParent(go.transform);
            blip.transform.localPosition = new Vector3(0f, 26f, 0f);
            blip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            blip.transform.localScale = new Vector3(3.2f, 3.2f, 1f);
            Material m = new Material(Shader.Find("Unlit/Color"));
            m.color = new Color(0.2f, 0.55f, 1f);
            blip.GetComponent<Renderer>().material = m;
        }
    }
}

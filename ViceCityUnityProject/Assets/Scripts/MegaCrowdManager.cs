using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ViceCity
{
    public class MegaCrowdManager : MonoBehaviour
    {
        public static MegaCrowdManager Instance { get; private set; }

        public const int TotalNPCs = 10000;
        public const int ActivePoolSize = 45;
        public const float PoolEnterRadius = 50f;
        public const float PoolExitRadius = 62f;
        public const float CrowdDrawRadius = 460f;

        public GameObject ArticulatedNPCPrefab;
        public Material[] CrowdOutfitMaterials;
        public Material CrowdSkinMaterial;

        private struct CrowdSlot
        {
            public Vector3 Pos;
            public float Yaw;
            public float Speed;
            public float Phase;
            public byte OutfitIdx;
            public byte RegionIdx; // 0=Metropolis, 1=OceanDrive/Beach, 2=Forest, 3=Mountain
            public float FleeTimer;
            public bool Alive;
            public bool Pooled;
        }

        private CrowdSlot[] _slots;
        private readonly List<NPCController> _pool = new List<NPCController>();
        private Mesh _bodyMesh;
        private Mesh _headMesh;

        private readonly Matrix4x4[][] _outfitMatrices = new Matrix4x4[6][];
        private readonly int[] _outfitCounts = new int[6];
        private readonly Matrix4x4[] _headMatrices = new Matrix4x4[1023];
        private int _headCount;
        private int _scanOffset;

        private static readonly Color[] OutfitPalette =
        {
            new Color(0.98f, 0.28f, 0.62f), // Miami Pink
            new Color(0.08f, 0.85f, 0.94f), // Vice Cyan
            new Color(0.98f, 0.80f, 0.25f), // Sunset Gold
            new Color(0.35f, 0.92f, 0.65f), // Mint Pastel
            new Color(0.95f, 0.94f, 0.96f), // Linen White
            new Color(0.55f, 0.42f, 0.96f)  // Retro Violet
        };

        public int AliveCount { get; private set; } = TotalNPCs;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            EnsurePrimitivesAndMaterials();
            Initialize10kSlots();
            InitializePool();
        }

        private void EnsurePrimitivesAndMaterials()
        {
            GameObject tempCap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _bodyMesh = tempCap.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempCap);

            GameObject tempSph = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _headMesh = tempSph.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempSph);

            for (int i = 0; i < 6; i++)
            {
                _outfitMatrices[i] = new Matrix4x4[1023];
            }

            if (CrowdOutfitMaterials == null || CrowdOutfitMaterials.Length < 6)
            {
                CrowdOutfitMaterials = new Material[6];
                Shader std = Shader.Find("Standard");
                for (int i = 0; i < 6; i++)
                {
                    Material m = new Material(std);
                    m.color = OutfitPalette[i];
                    m.enableInstancing = true;
                    CrowdOutfitMaterials[i] = m;
                }
            }
            else
            {
                for (int i = 0; i < CrowdOutfitMaterials.Length; i++)
                {
                    if (CrowdOutfitMaterials[i] != null) CrowdOutfitMaterials[i].enableInstancing = true;
                }
            }

            if (CrowdSkinMaterial == null)
            {
                CrowdSkinMaterial = new Material(Shader.Find("Standard"));
                CrowdSkinMaterial.color = new Color(0.86f, 0.64f, 0.48f);
                CrowdSkinMaterial.enableInstancing = true;
            }
            else
            {
                CrowdSkinMaterial.enableInstancing = true;
            }
        }

        private void Initialize10kSlots()
        {
            _slots = new CrowdSlot[TotalNPCs];
            System.Random rng = new System.Random(1986);

            for (int i = 0; i < TotalNPCs; i++)
            {
                float x, z;
                byte region;

                if (i < 5200)
                {
                    // Big Cities (Downtown Metropolis & Uptown sidewalks)
                    region = 0;
                    x = Mathf.Lerp(-320f, 340f, (float)rng.NextDouble());
                    z = Mathf.Lerp(-560f, 560f, (float)rng.NextDouble());
                }
                else if (i < 7600)
                {
                    // Vice Beach & Ocean Drive Promenade
                    region = 1;
                    x = Mathf.Lerp(340f, 485f, (float)rng.NextDouble());
                    z = Mathf.Lerp(-540f, 540f, (float)rng.NextDouble());
                }
                else if (i < 9000)
                {
                    // Emerald Pine Forest
                    region = 2;
                    x = Mathf.Lerp(-620f, -350f, (float)rng.NextDouble());
                    z = Mathf.Lerp(-540f, 540f, (float)rng.NextDouble());
                }
                else
                {
                    // Vice Ridge Mountains & Trails
                    region = 3;
                    x = Mathf.Lerp(-760f, -490f, (float)rng.NextDouble());
                    z = Mathf.Lerp(-420f, 620f, (float)rng.NextDouble());
                }

                float y = SampleTerrainHeight(x, z);
                _slots[i] = new CrowdSlot
                {
                    Pos = new Vector3(x, y, z),
                    Yaw = (float)(rng.NextDouble() * 360.0),
                    Speed = 1.6f + (float)rng.NextDouble() * 1.4f,
                    Phase = (float)(rng.NextDouble() * 6.28),
                    OutfitIdx = (byte)(i % 6),
                    RegionIdx = region,
                    FleeTimer = 0f,
                    Alive = true,
                    Pooled = false
                };
            }
            AliveCount = TotalNPCs;
        }

        public static float SampleTerrainHeight(float x, float z)
        {
            // Keep road/summit ramp plateau & city flat; elevate western mountain ridge smoothly
            if (x > -470f) return 0f;

            // Mountain summit plateau around (-640, 260)
            float dxP = x - (-640f);
            float dzP = z - 260f;
            float distPlateau = Mathf.Sqrt(dxP * dxP + dzP * dzP);
            if (distPlateau < 44f) return 52f;

            // Ramp corridor from (-470, 160) to (-640, 260)
            Vector2 p = new Vector2(x, z);
            Vector2 a = new Vector2(-470f, 160f);
            Vector2 b = new Vector2(-640f, 260f);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            Vector2 proj = a + ab * t;
            if (Vector2.Distance(p, proj) < 16f)
            {
                return Mathf.Lerp(0f, 52f, t);
            }

            // Natural undulating peaks west of x = -470
            float ridge = Mathf.Clamp01((-470f - x) / 300f);
            float wave = (Mathf.Sin(x * 0.018f) * Mathf.Cos(z * 0.016f) + 1.0f) * 0.5f;
            float peak = (Mathf.Sin(x * 0.008f + 1.2f) * Mathf.Sin(z * 0.009f) + 1.0f) * 0.5f;
            return ridge * (28f + wave * 42f + peak * 58f);
        }

        private void InitializePool()
        {
            if (ArticulatedNPCPrefab == null) return;
            for (int i = 0; i < ActivePoolSize; i++)
            {
                GameObject go = Instantiate(ArticulatedNPCPrefab, Vector3.down * 50f, Quaternion.identity, transform);
                go.name = $"CrowdNPC_Pool_{i}";
                NPCController npc = go.AddComponent<NPCController>();
                npc.IsPooledCrowdUnit = true;
                npc.CrowdSlotIndex = -1;
                go.SetActive(false);
                _pool.Add(npc);
            }
        }

        public void AlertGunfire(Vector3 origin, float radius)
        {
            float r2 = radius * radius;
            for (int i = 0; i < TotalNPCs; i++)
            {
                if (!_slots[i].Alive) continue;
                float dx = _slots[i].Pos.x - origin.x;
                float dz = _slots[i].Pos.z - origin.z;
                if (dx * dx + dz * dz < r2)
                {
                    _slots[i].FleeTimer = 5f;
                    _slots[i].Yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                }
            }
        }

        public void MarkSlotDead(int slotIdx)
        {
            if (slotIdx >= 0 && slotIdx < TotalNPCs && _slots[slotIdx].Alive)
            {
                _slots[slotIdx].Alive = false;
                _slots[slotIdx].Pooled = false;
                AliveCount = Mathf.Max(0, AliveCount - 1);
            }
        }

        private void Update()
        {
            if (_slots == null) return;

            TommyPlayerController player = TommyPlayerController.Instance;
            Vector3 playerPos = player != null ? player.transform.position : Vector3.zero;
            Camera cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : playerPos;

            float dt = Time.deltaTime;
            float exitR2 = PoolExitRadius * PoolExitRadius;
            float enterR2 = PoolEnterRadius * PoolEnterRadius;
            float drawR2 = CrowdDrawRadius * CrowdDrawRadius;

            // Release pooled NPCs that moved far from player
            for (int p = 0; p < _pool.Count; p++)
            {
                NPCController npc = _pool[p];
                if (!npc.gameObject.activeSelf) continue;
                int sIdx = npc.CrowdSlotIndex;
                if (sIdx < 0 || sIdx >= TotalNPCs || !_slots[sIdx].Alive)
                {
                    npc.gameObject.SetActive(false);
                    continue;
                }

                _slots[sIdx].Pos = npc.transform.position;
                Vector3 diff = _slots[sIdx].Pos - playerPos;
                if (diff.x * diff.x + diff.z * diff.z > exitR2)
                {
                    _slots[sIdx].Pooled = false;
                    npc.CrowdSlotIndex = -1;
                    npc.gameObject.SetActive(false);
                }
            }

            // Simulate a rolling slice of the 10,000 NPCs every frame (2,500 per frame = 15 Hz full sim at 60 FPS!)
            int sliceCount = 2500;
            float simDt = dt * (TotalNPCs / (float)sliceCount);
            for (int k = 0; k < sliceCount; k++)
            {
                int i = (_scanOffset + k) % TotalNPCs;
                if (!_slots[i].Alive || _slots[i].Pooled) continue;

                float spd = _slots[i].Speed;
                if (_slots[i].FleeTimer > 0f)
                {
                    _slots[i].FleeTimer -= simDt;
                    spd *= 2.4f;
                }
                else
                {
                    _slots[i].Yaw += Mathf.Sin(Time.time * 0.4f + _slots[i].Phase) * 18f * simDt;
                }

                float rad = _slots[i].Yaw * Mathf.Deg2Rad;
                Vector3 nextPos = _slots[i].Pos;
                nextPos.x += Mathf.Sin(rad) * spd * simDt;
                nextPos.z += Mathf.Cos(rad) * spd * simDt;

                // Keep within world bounds
                if (nextPos.x < -760f || nextPos.x > 485f) { _slots[i].Yaw += 180f; nextPos.x = Mathf.Clamp(nextPos.x, -760f, 485f); }
                if (nextPos.z < -600f || nextPos.z > 620f) { _slots[i].Yaw += 180f; nextPos.z = Mathf.Clamp(nextPos.z, -600f, 620f); }

                nextPos.y = SampleTerrainHeight(nextPos.x, nextPos.z);
                _slots[i].Pos = nextPos;
            }
            _scanOffset = (_scanOffset + sliceCount) % TotalNPCs;

            // Bind nearby slots to articulated pool + render visible mid/far crowd via GPU instancing
            for (int m = 0; m < 6; m++) _outfitCounts[m] = 0;
            _headCount = 0;

            for (int i = 0; i < TotalNPCs; i++)
            {
                if (!_slots[i].Alive || _slots[i].Pooled) continue;

                Vector3 p = _slots[i].Pos;
                float dxP = p.x - playerPos.x;
                float dzP = p.z - playerPos.z;
                float d2P = dxP * dxP + dzP * dzP;

                if (d2P < enterR2)
                {
                    NPCController freeNpc = FindFreePoolSlot();
                    if (freeNpc != null)
                    {
                        _slots[i].Pooled = true;
                        freeNpc.ReviveForPool(p + Vector3.up * 0.1f, _slots[i].Yaw, OutfitPalette[_slots[i].OutfitIdx], i);
                        continue;
                    }
                }

                float dxC = p.x - camPos.x;
                float dzC = p.z - camPos.z;
                if (dxC * dxC + dzC * dzC > drawR2) continue;

                int oIdx = _slots[i].OutfitIdx;
                int cnt = _outfitCounts[oIdx];
                if (cnt < 1023)
                {
                    float bob = Mathf.Abs(Mathf.Sin(Time.time * 4.5f + _slots[i].Phase)) * 0.06f;
                    Quaternion rot = Quaternion.Euler(0f, _slots[i].Yaw, 0f);
                    _outfitMatrices[oIdx][cnt] = Matrix4x4.TRS(p + new Vector3(0f, 0.78f + bob, 0f), rot, new Vector3(0.45f, 0.72f, 0.34f));
                    _outfitCounts[oIdx] = cnt + 1;

                    if (_headCount < 1023)
                    {
                        _headMatrices[_headCount++] = Matrix4x4.TRS(p + new Vector3(0f, 1.62f + bob, 0f), rot, new Vector3(0.28f, 0.30f, 0.28f));
                    }
                }
            }

            for (int m = 0; m < 6; m++)
            {
                if (_outfitCounts[m] > 0 && _bodyMesh != null && CrowdOutfitMaterials[m] != null)
                {
                    Graphics.DrawMeshInstanced(_bodyMesh, 0, CrowdOutfitMaterials[m], _outfitMatrices[m], _outfitCounts[m], null, ShadowCastingMode.Off, false);
                }
            }
            if (_headCount > 0 && _headMesh != null && CrowdSkinMaterial != null)
            {
                Graphics.DrawMeshInstanced(_headMesh, 0, CrowdSkinMaterial, _headMatrices, _headCount, null, ShadowCastingMode.Off, false);
            }
        }

        private NPCController FindFreePoolSlot()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].gameObject.activeSelf) return _pool[i];
            }
            return null;
        }
    }
}

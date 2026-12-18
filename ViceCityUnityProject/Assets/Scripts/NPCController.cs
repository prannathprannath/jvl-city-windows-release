using System.Collections;
using UnityEngine;

namespace ViceCity
{
    public enum NPCRole
    {
        Pedestrian,
        CartelEnemy,
        CartelBoss,
        PoliceOfficer
    }

    [RequireComponent(typeof(CharacterController))]
    public class NPCController : MonoBehaviour
    {
        public NPCRole Role = NPCRole.Pedestrian;
        public Vector3 HomePosition { get; set; }
        public bool IsMissionUnit { get; set; }
        public bool IsPooledCrowdUnit { get; set; }
        public int CrowdSlotIndex { get; set; } = -1;

        private CharacterController _cc;
        private CharacterAnimatorProcedural _anim;
        private DamageableEntity _damageable;

        private Vector3 _wanderTarget;
        private float _wanderTimer;
        private float _fireCooldown;
        private float _fleeTimer;
        private Vector3 _fleeSource;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (_cc == null) _cc = gameObject.AddComponent<CharacterController>();
            _cc.height = 1.8f;
            _cc.center = new Vector3(0f, 0.9f, 0f);
            _cc.radius = 0.34f;

            _anim = GetComponent<CharacterAnimatorProcedural>();
            if (_anim == null) _anim = gameObject.AddComponent<CharacterAnimatorProcedural>();

            _damageable = GetComponent<DamageableEntity>();
            if (_damageable == null) _damageable = gameObject.AddComponent<DamageableEntity>();
            _damageable.OnDied += HandleDied;

            HomePosition = transform.position;
        }

        public void Configure(NPCRole role, Color suitColor, float health)
        {
            Role = role;
            _damageable.MaxHealth = health;
            _damageable.Health = health;
            _damageable.Faction = role == NPCRole.PoliceOfficer
                ? EntityFaction.Police
                : (role == NPCRole.Pedestrian ? EntityFaction.Civilian : EntityFaction.Cartel);

            _anim.CacheParts();
            _anim.HasGun = role != NPCRole.Pedestrian;

            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name.Contains("SuitMain"))
                    {
                        mats[i].color = suitColor;
                    }
                }
                r.materials = mats;
            }
            PickNewWanderPoint();
        }

        public void OnHearGunfire(Vector3 source)
        {
            if (Role == NPCRole.Pedestrian)
            {
                _fleeTimer = 5f;
                _fleeSource = source;
            }
        }

        private void PickNewWanderPoint()
        {
            Vector2 rnd = Random.insideUnitCircle * 14f;
            _wanderTarget = HomePosition + new Vector3(rnd.x, 0f, rnd.y);
            _wanderTimer = Random.Range(2.5f, 5.5f);
        }

        private void Update()
        {
            if (_damageable.IsDead) return;

            if (_fireCooldown > 0f) _fireCooldown -= Time.deltaTime;
            if (_fleeTimer > 0f) _fleeTimer -= Time.deltaTime;

            if (Role == NPCRole.Pedestrian)
            {
                UpdatePedestrian();
            }
            else
            {
                UpdateHostileAI();
            }
        }

        private void UpdatePedestrian()
        {
            Vector3 moveDir = Vector3.zero;
            float speed = 2.4f;

            if (_fleeTimer > 0f)
            {
                Vector3 away = transform.position - _fleeSource;
                away.y = 0f;
                moveDir = away.sqrMagnitude > 0.1f ? away.normalized : transform.forward;
                speed = 5.4f;
            }
            else
            {
                _wanderTimer -= Time.deltaTime;
                Vector3 toTarget = _wanderTarget - transform.position;
                toTarget.y = 0f;
                if (toTarget.magnitude < 1.2f || _wanderTimer <= 0f)
                {
                    PickNewWanderPoint();
                }
                else
                {
                    moveDir = toTarget.normalized;
                }
            }

            MoveCharacter(moveDir, speed);
        }

        private void UpdateHostileAI()
        {
            TommyPlayerController player = TommyPlayerController.Instance;
            if (player == null || player.Damageable.IsDead)
            {
                MoveCharacter(Vector3.zero, 0f);
                return;
            }

            if (Role == NPCRole.PoliceOfficer && (WantedSystem.Instance == null || WantedSystem.Instance.WantedStars == 0))
            {
                MoveCharacter(Vector3.zero, 0f);
                return;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            float engageRange = Role == NPCRole.CartelBoss ? 38f : 30f;
            float stopRange = Role == NPCRole.PoliceOfficer ? 11f : 13f;

            if (dist < engageRange)
            {
                Vector3 aimDir = toPlayer.normalized;
                if (aimDir.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(aimDir), Time.deltaTime * 10f);
                }

                _anim.IsAiming = true;

                if (dist > stopRange)
                {
                    float chaseSpeed = Role == NPCRole.PoliceOfficer ? 5.2f : 4.3f;
                    MoveCharacter(aimDir, chaseSpeed);
                }
                else
                {
                    MoveCharacter(Vector3.zero, 0f);
                }

                if (_fireCooldown <= 0f && dist < 28f)
                {
                    FireAtPlayer(player);
                }
            }
            else
            {
                _anim.IsAiming = false;
                MoveCharacter(Vector3.zero, 0f);
            }
        }

        private void MoveCharacter(Vector3 dir, float speed)
        {
            Vector3 vel = dir * speed;
            vel.y = _cc.isGrounded ? -2f : -12f;
            _cc.Move(vel * Time.deltaTime);

            _anim.MoveSpeed = dir.magnitude * speed;
            if (dir.sqrMagnitude > 0.01f && !_anim.IsAiming)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
            }
        }

        private void FireAtPlayer(TommyPlayerController player)
        {
            _fireCooldown = Role == NPCRole.CartelBoss ? 0.25f : (Role == NPCRole.PoliceOfficer ? 0.65f : 0.75f);
            _anim.TriggerRecoil();

            Vector3 start = transform.position + Vector3.up * 1.4f + transform.forward * 0.4f;
            Vector3 targetPos = player.transform.position + Vector3.up * 1.15f;
            Vector3 jitter = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(-0.35f, 0.45f), Random.Range(-0.9f, 0.9f));
            Vector3 shotDir = (targetPos + jitter - start).normalized;

            Vector3 end = start + shotDir * 30f;
            if (Physics.Raycast(start, shotDir, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.root != transform)
                {
                    end = hit.point;
                    DamageableEntity hitDmg = hit.collider.GetComponentInParent<DamageableEntity>();
                    if (hitDmg != null && hitDmg.Faction == EntityFaction.Player)
                    {
                        float dmg = Role == NPCRole.CartelBoss ? 9f : 6f;
                        hitDmg.TakeDamage(dmg, hit.point, gameObject);
                    }
                    else if (player.CurrentVehicle != null && hit.collider.transform.root == player.CurrentVehicle.transform)
                    {
                        player.Damageable.TakeDamage(3f, hit.point, gameObject);
                    }
                }
            }

            StartCoroutine(SpawnTracer(start, end));
        }

        private IEnumerator SpawnTracer(Vector3 start, Vector3 end)
        {
            GameObject go = new GameObject("NPCTracer");
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = 0.035f;
            lr.endWidth = 0.015f;
            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = Role == NPCRole.PoliceOfficer ? new Color(0.35f, 0.75f, 1f) : new Color(1f, 0.35f, 0.25f);
            lr.material = mat;
            yield return new WaitForSeconds(0.06f);
            Destroy(go);
            Destroy(mat);
        }

        private void HandleDied(GameObject attacker)
        {
            if (TommyPlayerController.Instance != null)
            {
                int reward = Role == NPCRole.CartelBoss ? 1500 : (Role == NPCRole.CartelEnemy ? 150 : 60);
                TommyPlayerController.Instance.AddCash(reward);
                if (Role == NPCRole.CartelEnemy || Role == NPCRole.CartelBoss)
                {
                    TommyPlayerController.Instance.AddSMGAmmo(25);
                }
            }

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.NotifyNPCDied(this);
            }
            if (IsPooledCrowdUnit && MegaCrowdManager.Instance != null)
            {
                MegaCrowdManager.Instance.MarkSlotDead(CrowdSlotIndex);
            }

            _cc.enabled = false;
            StartCoroutine(FallAndDespawn());
        }

        public void ReviveForPool(Vector3 pos, float yaw, Color suitColor, int slotIndex)
        {
            StopAllCoroutines();
            IsPooledCrowdUnit = true;
            CrowdSlotIndex = slotIndex;
            _cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            HomePosition = pos;
            _damageable.RestoreFull();
            Configure(NPCRole.Pedestrian, suitColor, 65f);
            _cc.enabled = true;
            gameObject.SetActive(true);
        }

        private IEnumerator FallAndDespawn()
        {
            Quaternion startRot = transform.rotation;
            Quaternion endRot = startRot * Quaternion.Euler(85f, 0f, 0f);
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(startRot, endRot, t / 0.35f);
                yield return null;
            }
            yield return new WaitForSeconds(2.5f);
            if (IsPooledCrowdUnit)
            {
                CrowdSlotIndex = -1;
                gameObject.SetActive(false);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}

using UnityEngine;

namespace ViceCity
{
    public class CharacterAnimatorProcedural : MonoBehaviour
    {
        public Transform Torso { get; private set; }
        public Transform Head { get; private set; }
        public Transform ArmL { get; private set; }
        public Transform ArmR { get; private set; }
        public Transform LegL { get; private set; }
        public Transform LegR { get; private set; }
        public Transform Hips { get; private set; }
        public Transform WeaponSocket { get; private set; }

        private Quaternion _hipsBaseOffset = Quaternion.identity;
        private Quaternion _torsoBaseOffset = Quaternion.identity;
        private Quaternion _headBaseOffset = Quaternion.identity;
        private Quaternion _armLBaseOffset = Quaternion.identity;
        private Quaternion _armRBaseOffset = Quaternion.identity;
        private Quaternion _legLBaseOffset = Quaternion.identity;
        private Quaternion _legRBaseOffset = Quaternion.identity;

        private Vector3 _hipsBaseLocalPos;
        private float _walkCycle;
        private float _punchTimer;
        private bool _punchLeftNext;
        private float _kickTimer;
        private float _recoilTimer;
        private bool _initialized;

        public float MoveSpeed { get; set; }
        public bool IsAiming { get; set; }
        public bool HasGun { get; set; }
        public bool HasTwoHandGun { get; set; }
        public bool IsSeated { get; set; }

        private void Awake()
        {
            CacheParts();
        }

        public void CacheParts()
        {
            if (_initialized) return;

            Hips = FindPart("Hips");
            Torso = FindPart("Torso");
            Head = FindPart("Head");
            ArmL = FindPart("Arm_L");
            ArmR = FindPart("Arm_R");
            LegL = FindPart("Leg_L");
            LegR = FindPart("Leg_R");
            WeaponSocket = FindPart("WeaponSocket");
            if (WeaponSocket == null && ArmR != null)
            {
                GameObject ws = new GameObject("WeaponSocket");
                ws.transform.SetParent(ArmR, false);
                ws.transform.localPosition = new Vector3(0f, -0.50f, 0.06f);
                ws.transform.localRotation = Quaternion.identity;
                WeaponSocket = ws.transform;
            }

            Quaternion invRoot = Quaternion.Inverse(transform.rotation);
            if (Hips != null)
            {
                _hipsBaseOffset = invRoot * Hips.rotation;
                _hipsBaseLocalPos = Hips.localPosition;
            }
            if (Torso != null) _torsoBaseOffset = invRoot * Torso.rotation;
            if (Head != null) _headBaseOffset = invRoot * Head.rotation;
            if (ArmL != null) _armLBaseOffset = invRoot * ArmL.rotation;
            if (ArmR != null) _armRBaseOffset = invRoot * ArmR.rotation;
            if (LegL != null) _legLBaseOffset = invRoot * LegL.rotation;
            if (LegR != null) _legRBaseOffset = invRoot * LegR.rotation;

            _initialized = true;
        }

        private Transform FindPart(string nameContains)
        {
            Transform[] all = GetComponentsInChildren<Transform>(true);
            foreach (Transform t in all)
            {
                if (t == transform) continue;
                if (t.name.Equals(nameContains, System.StringComparison.OrdinalIgnoreCase) ||
                    t.name.IndexOf(nameContains, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return t;
                }
            }
            return null;
        }

        public void TriggerPunch()
        {
            _punchTimer = 0.28f;
            _punchLeftNext = !_punchLeftNext;
        }

        public void TriggerKick()
        {
            _kickTimer = 0.36f;
        }

        public void TriggerRecoil()
        {
            _recoilTimer = 0.12f;
        }

        private void LateUpdate()
        {
            if (!_initialized) CacheParts();

            if (_punchTimer > 0f) _punchTimer = Mathf.Max(0f, _punchTimer - Time.deltaTime);
            if (_kickTimer > 0f) _kickTimer = Mathf.Max(0f, _kickTimer - Time.deltaTime);
            if (_recoilTimer > 0f) _recoilTimer = Mathf.Max(0f, _recoilTimer - Time.deltaTime);

            Quaternion rootRot = transform.rotation;

            if (IsSeated)
            {
                if (LegL != null) LegL.rotation = rootRot * Quaternion.Euler(-75f, 0f, 0f) * _legLBaseOffset;
                if (LegR != null) LegR.rotation = rootRot * Quaternion.Euler(-75f, 0f, 0f) * _legRBaseOffset;
                if (ArmL != null) ArmL.rotation = rootRot * Quaternion.Euler(-55f, 12f, 0f) * _armLBaseOffset;
                if (ArmR != null) ArmR.rotation = rootRot * Quaternion.Euler(-55f, -12f, 0f) * _armRBaseOffset;
                return;
            }

            float speedNorm = Mathf.Clamp01(MoveSpeed / 9f);
            float cycleRate = Mathf.Lerp(2.0f, 11.5f, speedNorm);
            if (MoveSpeed > 0.15f)
            {
                _walkCycle += Time.deltaTime * cycleRate;
            }
            else
            {
                _walkCycle = Mathf.Lerp(_walkCycle, Mathf.Round(_walkCycle / Mathf.PI) * Mathf.PI, Time.deltaTime * 8f);
            }

            float swing = Mathf.Sin(_walkCycle) * 42f * speedNorm;
            float bob = Mathf.Abs(Mathf.Sin(_walkCycle)) * 0.04f * speedNorm;

            float kickFrac = _kickTimer > 0f ? Mathf.Sin((_kickTimer / 0.36f) * Mathf.PI) : 0f;
            float punchFrac = _punchTimer > 0f ? Mathf.Sin((_punchTimer / 0.28f) * Mathf.PI) : 0f;

            if (Hips != null)
            {
                Hips.localPosition = _hipsBaseLocalPos + new Vector3(0f, bob, 0f);
                Hips.rotation = rootRot * Quaternion.Euler(0f, swing * 0.12f, 0f) * _hipsBaseOffset;
            }

            if (Torso != null)
            {
                float lean = speedNorm * 7f - kickFrac * 18f;
                float twist = -swing * 0.16f + punchFrac * (_punchLeftNext ? -20f : 20f);
                Torso.rotation = rootRot * Quaternion.Euler(lean, twist, 0f) * _torsoBaseOffset;
            }

            if (Head != null)
            {
                float idleLook = MoveSpeed < 0.2f ? Mathf.Sin(Time.time * 1.4f) * 6f : 0f;
                Head.rotation = rootRot * Quaternion.Euler(0f, idleLook, 0f) * _headBaseOffset;
            }

            if (LegL != null)
            {
                float legLPitch = swing + kickFrac * 14f;
                LegL.rotation = rootRot * Quaternion.Euler(legLPitch, 0f, 0f) * _legLBaseOffset;
            }

            if (LegR != null)
            {
                float legRPitch = kickFrac > 0.01f ? -102f * kickFrac : -swing;
                LegR.rotation = rootRot * Quaternion.Euler(legRPitch, 0f, 0f) * _legRBaseOffset;
            }

            if (ArmL != null)
            {
                float armLPitch = -swing * 0.85f;
                float armLYaw = 0f;
                if (punchFrac > 0.01f && _punchLeftNext)
                {
                    armLPitch = -96f * punchFrac;
                }
                else if (HasGun && HasTwoHandGun)
                {
                    armLPitch = -58f;
                    armLYaw = 28f;
                }
                else if (IsAiming && HasGun)
                {
                    armLPitch = -35f;
                }
                else if (kickFrac > 0.01f)
                {
                    armLPitch = -40f * kickFrac;
                }
                ArmL.rotation = rootRot * Quaternion.Euler(armLPitch, armLYaw, 6f) * _armLBaseOffset;
            }

            if (ArmR != null)
            {
                float armRPitch = swing * 0.85f;
                if (punchFrac > 0.01f && !_punchLeftNext)
                {
                    armRPitch = -96f * punchFrac;
                }
                else if (HasGun)
                {
                    float recoilKick = (_recoilTimer / 0.12f) * 14f;
                    armRPitch = (IsAiming || HasTwoHandGun ? -88f : -62f) - recoilKick;
                }
                else if (kickFrac > 0.01f)
                {
                    armRPitch = 28f * kickFrac;
                }
                ArmR.rotation = rootRot * Quaternion.Euler(armRPitch, 0f, -6f) * _armRBaseOffset;
            }
        }
    }
}

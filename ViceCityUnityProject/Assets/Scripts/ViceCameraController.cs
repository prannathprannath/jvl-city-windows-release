using UnityEngine;

namespace ViceCity
{
    public class ViceCameraController : MonoBehaviour
    {
        public static ViceCameraController Instance { get; private set; }

        public Transform PlayerTarget;
        public float MouseSensitivity = 2.4f;
        public float OnFootDistance = 4.3f;
        public float OnFootHeight = 1.65f;
        public float CarDistance = 7.2f;
        public float CarHeight = 2.65f;

        private Camera _cam;
        private float _yaw = 180f;
        private float _pitch = 16f;
        private bool _isCursorLocked = true;

        public float Yaw => _yaw;
        public Vector3 FlatForward => Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
        public Vector3 FlatRight => Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
        public bool IsPaused { get; private set; }

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = gameObject.AddComponent<Camera>();
            LockCursor(true);
        }

        public void SetInitialYaw(float yawDeg)
        {
            _yaw = yawDeg;
        }

        public void LockCursor(bool locked)
        {
            _isCursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void TogglePause()
        {
            IsPaused = !IsPaused;
            Time.timeScale = IsPaused ? 0f : 1f;
            LockCursor(!IsPaused);
            if (ViceHUDManager.Instance != null)
            {
                ViceHUDManager.Instance.SetPauseVisible(IsPaused);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
            }

            if (IsPaused) return;

            if (!_isCursorLocked && Input.GetMouseButtonDown(0))
            {
                LockCursor(true);
            }

            if (_isCursorLocked)
            {
                _yaw += Input.GetAxis("Mouse X") * MouseSensitivity;
                _pitch -= Input.GetAxis("Mouse Y") * MouseSensitivity;
                _pitch = Mathf.Clamp(_pitch, -14f, 52f);
            }
        }

        private void LateUpdate()
        {
            if (PlayerTarget == null) return;

            TommyPlayerController player = PlayerTarget.GetComponent<TommyPlayerController>();
            bool inCar = player != null && player.CurrentVehicle != null;
            bool isAiming = player != null && !inCar && Input.GetMouseButton(1);

            Transform pivotTarget = inCar ? player.CurrentVehicle.transform : PlayerTarget;
            float height = inCar ? CarHeight : OnFootHeight;
            float dist = inCar ? CarDistance : (isAiming ? 2.65f : OnFootDistance);

            if (inCar)
            {
                float speed = player.CurrentVehicle.CurrentSpeed;
                float targetFov = Mathf.Lerp(62f, 75f, Mathf.Clamp01(Mathf.Abs(speed) / 36f));
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 6f);
                // Gently align yaw behind vehicle when driving forward
                if (Mathf.Abs(Input.GetAxis("Mouse X")) < 0.05f && speed > 4f)
                {
                    float carYaw = pivotTarget.eulerAngles.y;
                    _yaw = Mathf.LerpAngle(_yaw, carYaw, Time.deltaTime * 2.1f);
                }
            }
            else
            {
                float targetFov = isAiming ? 46f : 60f;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 10f);
            }

            Quaternion orbitRot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 shoulderOffset = (!inCar && isAiming) ? (orbitRot * Vector3.right * 0.55f) : Vector3.zero;
            Vector3 focusPoint = pivotTarget.position + Vector3.up * height + shoulderOffset;
            Vector3 desiredPos = focusPoint - (orbitRot * Vector3.forward * dist);

            // Prevent camera clipping inside buildings
            Vector3 dir = desiredPos - focusPoint;
            float rayDist = dir.magnitude;
            if (rayDist > 0.1f && Physics.SphereCast(focusPoint, 0.25f, dir.normalized, out RaycastHit hit, rayDist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.root != pivotTarget.root)
                {
                    desiredPos = focusPoint + dir.normalized * Mathf.Max(0.8f, hit.distance - 0.15f);
                }
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 16f);
            transform.LookAt(focusPoint + orbitRot * Vector3.forward * 4f);
        }
    }
}

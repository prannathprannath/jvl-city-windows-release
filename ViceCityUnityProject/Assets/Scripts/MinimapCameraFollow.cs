using UnityEngine;

namespace ViceCity
{
    public class MinimapCameraFollow : MonoBehaviour
    {
        public Transform Target;

        private void LateUpdate()
        {
            if (Target == null && TommyPlayerController.Instance != null)
            {
                Target = TommyPlayerController.Instance.transform;
            }
            if (Target == null) return;

            Vector3 p = Target.position;
            transform.position = new Vector3(p.x, p.y + 110f, p.z);
        }
    }
}

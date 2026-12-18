using UnityEngine;

namespace ViceCity
{
    public class PayNSprayZone : MonoBehaviour
    {
        public float TriggerRadius = 5.2f;
        private float _cooldown;

        private static readonly Color[] ViceColors =
        {
            new Color(1.0f, 0.22f, 0.62f), // Hot Vice Pink
            new Color(0.05f, 0.88f, 0.96f), // Electric Cyan
            new Color(0.98f, 0.82f, 0.22f), // Sunset Gold
            new Color(0.96f, 0.96f, 0.98f), // Miami White
            new Color(0.32f, 0.92f, 0.68f), // Mint Deco
            new Color(0.95f, 0.35f, 0.20f)  // Coral Red
        };

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;

            TommyPlayerController player = TommyPlayerController.Instance;
            if (player == null || player.CurrentVehicle == null || _cooldown > 0f) return;

            float dist = Vector3.Distance(player.CurrentVehicle.transform.position, transform.position);
            if (dist <= TriggerRadius)
            {
                _cooldown = 4f;
                Color newCol = ViceColors[Random.Range(0, ViceColors.Length)];
                player.CurrentVehicle.RepaintCar(newCol);

                if (player.Cash >= 100) player.AddCash(-100);
                if (WantedSystem.Instance != null) WantedSystem.Instance.ClearWanted();
                if (ViceAudioSynthesizer.Instance != null) ViceAudioSynthesizer.Instance.PlayPickup();

                if (ViceHUDManager.Instance != null)
                {
                    ViceHUDManager.Instance.ShowDialogue("PAY 'N' SPRAY: Fresh Vice coat! Cops won't recognize this ride now.", 4.5f);
                }
                if (MissionManager.Instance != null)
                {
                    MissionManager.Instance.NotifyPayNSprayUsed();
                }
            }
        }
    }
}

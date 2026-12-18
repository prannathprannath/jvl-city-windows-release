using System;
using UnityEngine;

namespace ViceCity
{
    public enum EntityFaction
    {
        Player,
        Civilian,
        Cartel,
        Police,
        Vehicle
    }

    public class DamageableEntity : MonoBehaviour
    {
        public EntityFaction Faction = EntityFaction.Civilian;
        public float MaxHealth = 100f;
        public float Health = 100f;
        public float MaxArmor = 100f;
        public float Armor = 0f;

        public bool IsDead { get; private set; }

        public event Action<float, GameObject> OnDamaged;
        public event Action<GameObject> OnDied;

        private Renderer[] _renderers;
        private Color[] _origColors;
        private float _flashTimer;

        private void Awake()
        {
            Health = Mathf.Clamp(Health, 1f, MaxHealth);
            _renderers = GetComponentsInChildren<Renderer>(true);
            _origColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i].sharedMaterial != null && _renderers[i].sharedMaterial.HasProperty("_Color"))
                {
                    _origColors[i] = _renderers[i].sharedMaterial.color;
                }
            }
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f)
                {
                    RestoreTint();
                }
            }
        }

        public void TakeDamage(float amount, Vector3 hitPoint, GameObject attacker)
        {
            if (IsDead || amount <= 0f) return;

            float remaining = amount;
            if (Armor > 0f)
            {
                float absorbed = Mathf.Min(Armor, remaining * 0.7f);
                Armor -= absorbed;
                remaining -= absorbed;
            }

            Health = Mathf.Max(0f, Health - remaining);
            TriggerHitFlash();
            OnDamaged?.Invoke(amount, attacker);

            if (Health <= 0f)
            {
                IsDead = true;
                OnDied?.Invoke(attacker);
            }
        }

        public void Heal(float healthAmount, float armorAmount = 0f)
        {
            if (IsDead) return;
            Health = Mathf.Min(MaxHealth, Health + healthAmount);
            Armor = Mathf.Min(MaxArmor, Armor + armorAmount);
        }

        public void RestoreFull()
        {
            IsDead = false;
            Health = MaxHealth;
        }

        private void TriggerHitFlash()
        {
            _flashTimer = 0.08f;
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null || r.material == null || !r.material.HasProperty("_Color")) continue;
                r.material.color = Color.Lerp(_origColors[i], Color.red, 0.5f);
            }
        }

        private void RestoreTint()
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null || r.material == null || !r.material.HasProperty("_Color")) continue;
                r.material.color = _origColors[i];
            }
        }
    }
}

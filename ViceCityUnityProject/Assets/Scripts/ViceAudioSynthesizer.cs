using System;
using UnityEngine;

namespace ViceCity
{
    public class ViceAudioSynthesizer : MonoBehaviour
    {
        public static ViceAudioSynthesizer Instance { get; private set; }

        private AudioSource _sfxSource;
        private AudioSource _engineSource;
        private AudioSource _radioSource;
        private AudioSource _sirenSource;

        private AudioClip _pistolClip;
        private AudioClip _smgClip;
        private AudioClip _shotgunClip;
        private AudioClip _rifleClip;
        private AudioClip _punchClip;
        private AudioClip _kickClip;
        private AudioClip _hitClip;
        private AudioClip _explosionClip;
        private AudioClip _bankAlarmClip;
        private AudioClip _pickupClip;
        private AudioClip _carDoorClip;
        private AudioClip _missionPassedClip;
        private AudioClip _wastedClip;
        private AudioClip _engineClip;
        private AudioClip _radioClip;
        private AudioClip _sirenClip;

        public bool IsRadioEnabled { get; private set; } = true;

        private const int SampleRate = 44100;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 0.68f;

            _engineSource = gameObject.AddComponent<AudioSource>();
            _engineSource.playOnAwake = false;
            _engineSource.loop = true;
            _engineSource.spatialBlend = 0f;
            _engineSource.volume = 0f;

            _radioSource = gameObject.AddComponent<AudioSource>();
            _radioSource.playOnAwake = false;
            _radioSource.loop = true;
            _radioSource.spatialBlend = 0f;
            _radioSource.volume = 0f;

            _sirenSource = gameObject.AddComponent<AudioSource>();
            _sirenSource.playOnAwake = false;
            _sirenSource.loop = true;
            _sirenSource.spatialBlend = 0f;
            _sirenSource.volume = 0f;

            BuildClips();

            _engineSource.clip = _engineClip;
            _engineSource.Play();

            _radioSource.clip = _radioClip;
            _radioSource.Play();

            _sirenSource.clip = _sirenClip;
            _sirenSource.Play();
        }

        private void BuildClips()
        {
            _pistolClip = CreateNoiseBurst("PistolShot", 0.16f, 220f, 65f, 0.7f);
            _smgClip = CreateNoiseBurst("SMGShot", 0.09f, 310f, 95f, 0.55f);
            _shotgunClip = CreateNoiseBurst("ShotgunShot", 0.34f, 165f, 38f, 0.92f);
            _rifleClip = CreateNoiseBurst("RifleShot", 0.12f, 360f, 82f, 0.72f);
            _punchClip = CreateNoiseBurst("Punch", 0.11f, 140f, 45f, 0.68f);
            _kickClip = CreateNoiseBurst("Kick", 0.19f, 115f, 32f, 0.85f);
            _hitClip = CreateNoiseBurst("Hit", 0.08f, 480f, 180f, 0.4f);
            _explosionClip = CreateNoiseBurst("Explosion", 0.58f, 95f, 24f, 0.95f);
            _bankAlarmClip = CreateToneSequence("BankAlarm", new[] { 980f, 640f, 980f, 640f, 980f }, 0.16f, 0.52f, false);
            _pickupClip = CreateToneSequence("Pickup", new[] { 587.33f, 880f }, 0.07f, 0.4f, true);
            _carDoorClip = CreateNoiseBurst("CarDoor", 0.13f, 110f, 55f, 0.45f);
            _missionPassedClip = CreateToneSequence(
                "MissionPassed",
                new[] { 440f, 554.37f, 659.25f, 830.61f, 880f },
                0.15f,
                0.5f,
                true
            );
            _wastedClip = CreateToneSequence("Wasted", new[] { 220f, 196f, 164.81f, 110f }, 0.28f, 0.55f, false);
            _engineClip = CreateEngineLoop();
            _radioClip = CreateSynthwaveRadioLoop();
            _sirenClip = CreateSirenLoop();
        }

        private AudioClip CreateNoiseBurst(string name, float duration, float startFreq, float endFreq, float volume)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode());
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Pow(1f - t, 2.0f);
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float tone = Mathf.Sin(phase);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Clamp((tone * 0.52f + noise * 0.48f) * env * volume, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateToneSequence(string name, float[] freqs, float noteDur, float volume, bool bright)
        {
            int perNote = Mathf.RoundToInt(SampleRate * noteDur);
            int total = perNote * freqs.Length;
            float[] data = new float[total];
            float phase = 0f;
            for (int n = 0; n < freqs.Length; n++)
            {
                float f = freqs[n];
                for (int i = 0; i < perNote; i++)
                {
                    float localT = (float)i / perNote;
                    float env = Mathf.Sin(Mathf.Min(1f, localT * 8f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - localT, 0.8f);
                    phase += (2f * Mathf.PI * f) / SampleRate;
                    float wave = Mathf.Sin(phase) + (bright ? 0.35f * Mathf.Sin(phase * 2f) + 0.15f * Mathf.Sin(phase * 3f) : 0f);
                    data[n * perNote + i] = wave * env * volume * 0.65f;
                }
            }
            AudioClip clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateEngineLoop()
        {
            float dur = 0.5f;
            int samples = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float s1 = Mathf.Sin(2f * Mathf.PI * 56f * t);
                float s2 = Mathf.Sin(2f * Mathf.PI * 112f * t) * 0.55f;
                float s3 = Mathf.Sin(2f * Mathf.PI * 168f * t) * 0.25f;
                data[i] = (s1 + s2 + s3) * 0.18f;
            }
            AudioClip clip = AudioClip.Create("EngineLoop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateSynthwaveRadioLoop()
        {
            float beatDur = 60f / 110f;
            float eighth = beatDur * 0.5f;
            float[] bassNotes =
            {
                110f, 110f, 110f, 110f, 110f, 110f, 110f, 110f,
                87.31f, 87.31f, 87.31f, 87.31f, 87.31f, 87.31f, 87.31f, 87.31f,
                130.81f, 130.81f, 130.81f, 130.81f, 130.81f, 130.81f, 130.81f, 130.81f,
                98.00f, 98.00f, 98.00f, 98.00f, 98.00f, 98.00f, 98.00f, 98.00f
            };
            float[] leadArp =
            {
                440f, 523.25f, 659.25f, 523.25f, 440f, 523.25f, 659.25f, 783.99f,
                349.23f, 440f, 523.25f, 440f, 349.23f, 440f, 523.25f, 659.25f,
                523.25f, 659.25f, 783.99f, 659.25f, 523.25f, 659.25f, 783.99f, 880f,
                392.00f, 493.88f, 587.33f, 493.88f, 392.00f, 493.88f, 587.33f, 783.99f
            };

            int perStep = Mathf.RoundToInt(SampleRate * eighth);
            int total = perStep * bassNotes.Length;
            float[] data = new float[total];

            float bassPhase = 0f;
            float leadPhase = 0f;
            for (int step = 0; step < bassNotes.Length; step++)
            {
                float bf = bassNotes[step];
                float lf = leadArp[step];
                for (int i = 0; i < perStep; i++)
                {
                    float localT = (float)i / perStep;
                    float bassEnv = Mathf.Pow(1f - localT * 0.6f, 1.4f);
                    float leadEnv = Mathf.Pow(1f - localT, 1.5f);

                    bassPhase += (2f * Mathf.PI * bf) / SampleRate;
                    leadPhase += (2f * Mathf.PI * lf) / SampleRate;

                    float bass = (Mathf.Sin(bassPhase) + 0.4f * Mathf.Sin(bassPhase * 2f)) * bassEnv * 0.25f;
                    float lead = (Mathf.Sin(leadPhase) + 0.25f * Mathf.Sin(leadPhase * 3f)) * leadEnv * 0.14f;
                    float kick = (step % 2 == 0 && localT < 0.22f)
                        ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 48f, localT / 0.22f) * (localT * eighth)) * (1f - localT / 0.22f) * 0.25f
                        : 0f;

                    data[step * perStep + i] = Mathf.Clamp(bass + lead + kick, -0.8f, 0.8f);
                }
            }

            AudioClip clip = AudioClip.Create("ViceFMRadio", total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateSirenLoop()
        {
            float dur = 1.2f;
            int samples = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = 620f + Mathf.Sin(2f * Mathf.PI * t) * 240f;
                phase += (2f * Mathf.PI * freq) / SampleRate;
                data[i] = Mathf.Sin(phase) * 0.14f;
            }
            AudioClip clip = AudioClip.Create("SirenLoop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void PlayPistolShot() => _sfxSource.PlayOneShot(_pistolClip, 0.7f);
        public void PlaySMGShot() => _sfxSource.PlayOneShot(_smgClip, 0.55f);
        public void PlayShotgunShot() => _sfxSource.PlayOneShot(_shotgunClip, 0.85f);
        public void PlayRifleShot() => _sfxSource.PlayOneShot(_rifleClip, 0.68f);
        public void PlayPunch() => _sfxSource.PlayOneShot(_punchClip, 0.7f);
        public void PlayKick() => _sfxSource.PlayOneShot(_kickClip, 0.82f);
        public void PlayHit() => _sfxSource.PlayOneShot(_hitClip, 0.5f);
        public void PlayExplosion() => _sfxSource.PlayOneShot(_explosionClip, 0.95f);
        public void PlayBankAlarm() => _sfxSource.PlayOneShot(_bankAlarmClip, 0.7f);
        public void PlayPickup() => _sfxSource.PlayOneShot(_pickupClip, 0.6f);
        public void PlayCarDoor() => _sfxSource.PlayOneShot(_carDoorClip, 0.6f);
        public void PlayMissionPassed() => _sfxSource.PlayOneShot(_missionPassedClip, 0.85f);
        public void PlayWasted() => _sfxSource.PlayOneShot(_wastedClip, 0.85f);

        public void ToggleRadio()
        {
            IsRadioEnabled = !IsRadioEnabled;
        }

        public void SetDrivingAudio(bool isDriving, float normalizedSpeed)
        {
            if (_engineSource == null || _radioSource == null) return;
            _engineSource.volume = isDriving ? Mathf.Lerp(0.16f, 0.34f, normalizedSpeed) : 0f;
            _engineSource.pitch = Mathf.Lerp(0.75f, 2.05f, normalizedSpeed);
            _radioSource.volume = (isDriving && IsRadioEnabled) ? 0.24f : 0f;
        }

        public void SetSirenActive(bool active)
        {
            if (_sirenSource == null) return;
            _sirenSource.volume = active ? 0.16f : 0f;
        }
    }
}

using UnityEngine;
using NextCrime.Vehicles;

namespace NextCrime.Audio
{
    /// <summary>
    /// Central audio routing for the mobile client. Authored clips can be assigned
    /// later; deterministic procedural fallbacks keep gameplay feedback audible.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class NextCrimeAudioSystem : MonoBehaviour
    {
        public static NextCrimeAudioSystem Instance { get; private set; }
        [Header("Optional authored assets")]
        [SerializeField] private AudioClip cityAmbience;
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip storyMusic;
        [SerializeField] private AudioClip uiClick;
        [SerializeField] private AudioClip collisionClip;
        [SerializeField] private AudioClip engineLoop;
        [SerializeField] private AudioClip tyreSkidLoop;
        [Header("Mix")]
        [Range(0f,1f)][SerializeField] private float masterVolume = 1f;
        [Range(0f,1f)][SerializeField] private float musicVolume = .58f;
        [Range(0f,1f)][SerializeField] private float effectsVolume = .9f;
        [Range(0f,1f)][SerializeField] private float ambienceVolume = .42f;
        private AudioSource musicSource;
        private AudioSource ambienceSource;
        private AudioSource uiSource;
        private AudioSource[] effects;
        private int nextEffect;
        private AudioClip fallbackClick, fallbackCollision, fallbackEngine, fallbackSkid, fallbackCity, fallbackGunshot, fallbackReload, fallbackMenuMusic, fallbackStoryMusic, fallbackFootstep, fallbackPoliceSiren;
        private const int EffectVoices = 12;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if(cityAmbience==null)cityAmbience=Resources.Load<AudioClip>("Audio/city-ambience");
            if(menuMusic==null)menuMusic=Resources.Load<AudioClip>("Audio/menu-score");
            if(storyMusic==null)storyMusic=Resources.Load<AudioClip>("Audio/story-score");
            if(uiClick==null)uiClick=Resources.Load<AudioClip>("Audio/ui-click");
            if(collisionClip==null)collisionClip=Resources.Load<AudioClip>("Audio/collision");
            if(engineLoop==null)engineLoop=Resources.Load<AudioClip>("Audio/engine-loop");
            if(tyreSkidLoop==null)tyreSkidLoop=Resources.Load<AudioClip>("Audio/tyre-skid");
            masterVolume = PlayerPrefs.GetFloat("NextCrime.Audio.Master", PlayerPrefs.GetFloat("NextCrime.Audio.Volume", 1f));
            musicVolume = PlayerPrefs.GetFloat("NextCrime.Audio.Music", .58f);
            effectsVolume = PlayerPrefs.GetFloat("NextCrime.Audio.Effects", .9f);
            ambienceVolume = PlayerPrefs.GetFloat("NextCrime.Audio.Ambience", .42f);
            fallbackClick = MakeTone("NC UI Click", .075f, 760f, 0f, .22f);
            fallbackCollision = MakeNoise("NC Collision", .34f, 95f, .18f);
            fallbackEngine = MakeEngineLoop();
            fallbackSkid = MakeNoise("NC Tyre Skid", 1.2f, 1450f, .035f);
            fallbackCity = MakeCityLoop();
            fallbackGunshot = MakeNoise("NC Procedural Gunshot", .19f, 5200f, .34f);
            fallbackReload = MakeTone("NC Procedural Reload", .14f, 1250f, 420f, .22f);
            fallbackMenuMusic = MakeMusicLoop(false);
            fallbackStoryMusic = MakeMusicLoop(true);
            fallbackPoliceSiren = MakeSirenLoop();
            fallbackFootstep = MakeNoise("NC Procedural Footstep", .075f, 620f, .20f);
            musicSource = MakeSource("Music", false, 0f);
            ambienceSource = MakeSource("City Ambience", true, 0f);
            uiSource = MakeSource("UI", false, 0f);
            effects = new AudioSource[EffectVoices];
            for (int i = 0; i < effects.Length; i++) effects[i] = MakeSource("SFX " + i, false, 0f);
            ApplyMix();
            var ambient = cityAmbience != null ? cityAmbience : fallbackCity;
            ambienceSource.clip = ambient;
            ambienceSource.volume = ambienceVolume;
            ambienceSource.loop = true;
            ambienceSource.Play();
            PlayMusic(menuMusic);
        }

        private AudioSource MakeSource(string sourceName, bool spatial, float spatialBlend)
        {
            var go = new GameObject("NextCrime Audio | " + sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 4f;
            source.maxDistance = 65f;
            source.dopplerLevel = 0f;
            return source;
        }

        private static AudioClip MakeTone(string clipName, float seconds, float frequency, float endFrequency, float gain)
        {
            const int rate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float p = seconds <= 0f ? 0f : t / seconds;
                float f = Mathf.Lerp(frequency, endFrequency <= 0f ? frequency : endFrequency, p);
                float envelope = Mathf.Sin(Mathf.PI * p);
                data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * envelope * gain;
            }
            var clip = AudioClip.Create(clipName, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeNoise(string clipName, float seconds, float cutoff, float gain)
        {
            const int rate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            var data = new float[count];
            float low = 0f;
            uint seed = 0x9E3779B9u;
            float alpha = Mathf.Clamp01(cutoff / rate * 6f);
            for (int i = 0; i < count; i++)
            {
                seed = 1664525u * seed + 1013904223u;
                float white = ((seed >> 8) / 8388608f) - 1f;
                low += alpha * (white - low);
                float fade = Mathf.Min(1f, i / 500f, (count - i) / 1800f);
                data[i] = low * gain * fade;
            }
            var clip = AudioClip.Create(clipName, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeEngineLoop()
        {
            const int rate = 22050;
            const float seconds = 2f;
            int count = rate * 2;
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float phase = 2f * Mathf.PI * t;
                float rumble = Mathf.Sin(phase * 48f) * .42f + Mathf.Sin(phase * 96f) * .18f
                    + Mathf.Sin(phase * 144f) * .09f + Mathf.Sin(phase * 11f) * .12f;
                float pulse = .78f + .22f * Mathf.Sin(phase * 3f);
                data[i] = rumble * pulse * .28f;
            }
            var clip = AudioClip.Create("NC Procedural Engine Loop", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeMusicLoop(bool driving)
        {
            // Original locally synthesized 8-second score; no external asset is required.
            const int rate = 22050;
            const int seconds = 8;
            const int channels = 2;
            int frames = rate * seconds;
            var samples = new float[frames * channels];
            float[] roots = { 73.416f, 58.270f, 87.307f, 65.406f };
            float[] thirds = { 174.614f, 146.832f, 220f, 164.814f };
            float[] fifths = { 220f, 174.614f, 261.626f, 196f };
            uint noise = 0x51A7C3D9u;

            for (int i = 0; i < frames; i++)
            {
                float time = i / (float)rate;
                int bar = Mathf.Min(3, (int)(time * .5f));
                float beatPhase = time - Mathf.Floor(time * 2f) * .5f;
                float root = roots[bar];
                float pad = Mathf.Sin(2f * Mathf.PI * root * 2f * time) * .075f
                    + Mathf.Sin(2f * Mathf.PI * thirds[bar] * time) * .052f
                    + Mathf.Sin(2f * Mathf.PI * fifths[bar] * time) * .045f;
                float bass = Mathf.Sin(2f * Mathf.PI * root * time) * (driving ? .13f : .075f);
                float beat = 0f;
                if (driving)
                {
                    float kickEnvelope = Mathf.Exp(-beatPhase * 15f);
                    float kickFrequency = 48f + 42f * Mathf.Exp(-beatPhase * 24f);
                    beat += Mathf.Sin(2f * Mathf.PI * kickFrequency * beatPhase) * kickEnvelope * .18f;
                    float halfBeat = time - Mathf.Floor(time * 4f) * .25f;
                    if (halfBeat < .055f)
                    {
                        noise = 1664525u * noise + 1013904223u;
                        float white = ((noise >> 8) / 8388608f) - 1f;
                        beat += white * Mathf.Exp(-halfBeat * 72f) * .045f;
                    }
                }
                else
                {
                    float swell = .82f + .18f * Mathf.Sin(2f * Mathf.PI * time * .25f);
                    pad *= swell;
                }

                float arpeggio = 0f;
                float step = time - Mathf.Floor(time * 4f) * .25f;
                if (driving || step < .11f)
                {
                    int note = ((int)(time * 4f)) % 4;
                    float frequency = note == 0 ? root * 4f :
                        (note == 1 ? thirds[bar] * 2f : (note == 2 ? fifths[bar] * 2f : root * 6f));
                    arpeggio = Mathf.Sin(2f * Mathf.PI * frequency * time) *
                        Mathf.Exp(-step * (driving ? 9f : 14f)) * (driving ? .045f : .018f);
                }

                float edge = Mathf.Min(1f, i / 700f, (frames - 1 - i) / 700f);
                float mono = (pad + bass + beat + arpeggio) * edge;
                float pan = .025f * Mathf.Sin(time * 1.7f);
                samples[i * 2] = Mathf.Clamp(mono * (1f + pan), -.8f, .8f);
                samples[i * 2 + 1] = Mathf.Clamp(mono * (1f - pan), -.8f, .8f);
            }

            var clip = AudioClip.Create(
                driving ? "NextCrime Original Story Score" : "NextCrime Original Menu Score",
                frames, channels, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip MakeSirenLoop()
        {
            const int rate = 22050;
            const int count = rate * 2;
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float time = i / (float)rate;
                float sweep = .5f + .5f * Mathf.Sin(2f * Mathf.PI * time * .72f);
                float frequency = Mathf.Lerp(620f, 1040f, sweep);
                float pulse = .72f + .28f * Mathf.Sin(2f * Mathf.PI * time * 1.44f);
                float edge = Mathf.Min(1f, i / 500f, (count - 1 - i) / 500f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * time) * pulse * edge * .22f;
            }
            var clip = AudioClip.Create("NextCrime Procedural Police Siren", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip MakeCityLoop()
        {
            const int rate = 22050;
            const int count = rate * 4;
            var data = new float[count];
            uint seed = 0xA341316Cu;
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                seed = 22695477u * seed + 1u;
                float white = ((seed >> 8) / 8388608f) - 1f;
                low += .018f * (white - low);
                float distantTraffic = Mathf.Sin(2f * Mathf.PI * 54f * i / rate) * .018f;
                data[i] = (low * .16f + distantTraffic) * .8f;
            }
            var clip = AudioClip.Create("NC Procedural City Bed", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void SetMasterVolume(float value)
        {
            masterVolume=Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("NextCrime.Audio.Master",masterVolume);
            PlayerPrefs.SetFloat("NextCrime.Audio.Volume",masterVolume);
            PlayerPrefs.Save();
            ApplyMix();
        }

        public void SetMix(float master, float music, float effectsLevel, float ambience)
        {
            masterVolume = Mathf.Clamp01(master);
            musicVolume = Mathf.Clamp01(music);
            effectsVolume = Mathf.Clamp01(effectsLevel);
            ambienceVolume = Mathf.Clamp01(ambience);
            PlayerPrefs.SetFloat("NextCrime.Audio.Master", masterVolume);
            PlayerPrefs.SetFloat("NextCrime.Audio.Music", musicVolume);
            PlayerPrefs.SetFloat("NextCrime.Audio.Effects", effectsVolume);
            PlayerPrefs.SetFloat("NextCrime.Audio.Ambience", ambienceVolume);
            PlayerPrefs.SetFloat("NextCrime.Audio.Volume", masterVolume);
            PlayerPrefs.Save();
            ApplyMix();
        }

        private void ApplyMix()
        {
            AudioListener.volume = masterVolume;
            if (musicSource != null) musicSource.volume = musicVolume;
            if (ambienceSource != null) ambienceSource.volume = ambienceVolume;
            if (uiSource != null) uiSource.volume = effectsVolume;
        }

        public void PlayMusic(AudioClip clip)
        {
            if (musicSource == null) return;
            var selected = clip != null ? clip : fallbackMenuMusic;
            if (selected == null) { musicSource.Stop(); return; }
            if (musicSource.clip == selected && musicSource.isPlaying) return;
            musicSource.Stop();
            musicSource.clip = selected;
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        public void PlayStoryMusic() { PlayMusic(storyMusic != null ? storyMusic : fallbackStoryMusic); }
        public void PlayMenuMusic() { PlayMusic(menuMusic != null ? menuMusic : fallbackMenuMusic); }

        public void PlayUiClick()
        {
            if (uiSource == null) return;
            uiSource.PlayOneShot(uiClick != null ? uiClick : fallbackClick, .7f);
        }

        public void PlayOneShot(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || effects == null) return;
            var source = effects[nextEffect++ % effects.Length];
            source.transform.position = position;
            source.pitch = Mathf.Clamp(pitch, .5f, 2f);
            source.volume = effectsVolume * Mathf.Clamp01(volume);
            source.spatialBlend = .85f;
            source.PlayOneShot(clip);
        }

        public void PlayGunshot(Vector3 position,float volume=1f){PlayOneShot(fallbackGunshot,position,volume,Random.Range(.94f,1.06f));}
        public void PlayReload(Vector3 position){PlayOneShot(fallbackReload,position,.55f,1f);}
        public void PlayFootstep(Vector3 position,float volume=.22f){PlayOneShot(fallbackFootstep,position,volume,Random.Range(.88f,1.08f));}

        public void PlayCollision(Vector3 position, float impact)
        {
            var clip = collisionClip != null ? collisionClip : fallbackCollision;
            PlayOneShot(clip, position, Mathf.Clamp01(impact / 18f), Random.Range(.86f, 1.12f));
        }

        public AudioClip EngineClip => engineLoop != null ? engineLoop : fallbackEngine;
        public AudioClip SkidClip => tyreSkidLoop != null ? tyreSkidLoop : fallbackSkid;
        public AudioClip PoliceSirenClip => fallbackPoliceSiren;
        public float EffectsGain => effectsVolume;

        public static void Ensure()
        {
            if (Instance != null) return;
            new GameObject("NextCrime Audio System").AddComponent<NextCrimeAudioSystem>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }

    /// <summary>Per-vehicle 3D engine, tyre and impact feedback.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class NextCrimeVehicleAudio : MonoBehaviour
    {
        private Rigidbody body;
        private AudioSource engine;
        private AudioSource tyres;
        private float collisionCooldown;
        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            NextCrimeAudioSystem.Ensure();
            var manager = NextCrimeAudioSystem.Instance;
            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = manager.EngineClip;
            engine.loop = true;
            engine.playOnAwake = false;
            engine.spatialBlend = 1f;
            engine.minDistance = 5f;
            engine.maxDistance = 90f;
            engine.volume = .0f;
            engine.Play();
            tyres = gameObject.AddComponent<AudioSource>();
            tyres.clip = manager.SkidClip;
            tyres.loop = true;
            tyres.playOnAwake = false;
            tyres.spatialBlend = 1f;
            tyres.minDistance = 4f;
            tyres.maxDistance = 45f;
            tyres.volume = 0f;
            tyres.Play();
        }
        private void Update()
        {
            if (body == null || engine == null) return;
            float speed = body.velocity.magnitude;
            float throttle = Mathf.Clamp01(Mathf.Abs(body.angularVelocity.y) * .25f + speed / 34f);
            engine.pitch = Mathf.Lerp(.72f, 1.75f, throttle);
            engine.volume = Mathf.Clamp01(.12f + throttle * .48f) * NextCrimeAudioSystem.Instance.EffectsGain;
            float lateral = Vector3.Dot(body.velocity, transform.right);
            tyres.volume = Mathf.Clamp01(Mathf.Abs(lateral) / 8f) * .48f * NextCrimeAudioSystem.Instance.EffectsGain;
            tyres.pitch = Mathf.Lerp(.78f, 1.25f, Mathf.Clamp01(speed / 35f));
            collisionCooldown -= Time.deltaTime;
        }
        private void OnCollisionEnter(Collision collision)
        {
            if (collisionCooldown > 0f || collision.relativeVelocity.magnitude < 3f) return;
            collisionCooldown = .22f;
            var manager = NextCrimeAudioSystem.Instance;
            if (manager != null) manager.PlayCollision(collision.GetContact(0).point, collision.relativeVelocity.magnitude);
        }
    }

    public static class NextCrimeAudioBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install() { NextCrimeAudioSystem.Ensure(); }
    }
}
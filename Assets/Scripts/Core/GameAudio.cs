using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using AnutoTD.Data;

namespace AnutoTD.Core
{
    public sealed class GameAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip normalMusic;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private AudioClip[] effects;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.3f;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.5f;
        private static GameAudio instance;
        private readonly AudioSource[] music = new AudioSource[2];
        private readonly AudioSource[] voices = new AudioSource[16];
        private readonly float[] voiceLevels = new float[16];
        private float[] lastPlayed;
        private int activeMusic;
        private Coroutine transition;
        private AudioListener fallbackListener;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() { instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            GameObject prefab = Resources.Load<GameObject>("GameAudio");
            if (prefab != null) Instantiate(prefab);
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            for (int i = 0; i < music.Length; i++)
            {
                music[i] = NewSource();
                music[i].loop = true;
                music[i].volume = 0f;
                music[i].ignoreListenerPause = true;
            }
            for (int i = 0; i < voices.Length; i++) voices[i] = NewSource();
            lastPlayed = new float[effects.Length];
            musicVolume = GamePreferences.MusicVolume;
            effectsVolume = GamePreferences.EffectsVolume;
            for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = -100f;
            WaveSpawner.OnWaveStarted += OnWaveStarted;
            GameManager.OnGameStateChanged += OnStateChanged;
            SceneManager.sceneLoaded += OnSceneLoaded;
            GamePreferences.Changed += ApplySettings;
            PlayMusic(normalMusic);
        }

        private AudioSource NewSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private void OnWaveStarted(bool hasBoss)
        {
            PlayMusic(hasBoss ? bossMusic : normalMusic);
            PlayEffect(hasBoss ? 5 : 3, 0.35f, 0.7f);
        }

        private void OnStateChanged(GameState state)
        {
            if (state != GameState.Won && state != GameState.Lost) return;
            foreach (AudioSource voice in voices) voice.Stop();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (AudioSource voice in voices) voice.Stop();
            if (fallbackListener != null) fallbackListener.enabled = false;
            bool hasListener = false;
            foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                hasListener |= listener.enabled && listener.gameObject.activeInHierarchy;
            if (!hasListener)
            {
                if (fallbackListener == null) fallbackListener = gameObject.AddComponent<AudioListener>();
                fallbackListener.enabled = true;
            }
            PlayMusic(normalMusic);
            StartCoroutine(WireButtonSounds());
        }

        private IEnumerator WireButtonSounds()
        {
            yield return null;
            foreach (UnityEngine.UI.Button button in FindObjectsByType<UnityEngine.UI.Button>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                button.onClick.AddListener(() => PlayEffect(0, 0.15f, 1.7f));
        }

        private void PlayMusic(AudioClip clip)
        {
            if (clip == null || music[activeMusic].clip == clip && music[activeMusic].isPlaying) return;
            if (transition != null) StopCoroutine(transition);
            int incoming = 1 - activeMusic;
            music[incoming].Stop();
            music[incoming].clip = clip;
            music[incoming].volume = 0f;
            music[incoming].Play();
            transition = StartCoroutine(Crossfade(activeMusic, incoming));
            activeMusic = incoming;
        }

        private IEnumerator Crossfade(int outgoing, int incoming)
        {
            float startLevel = musicVolume > 0f ? music[outgoing].volume / musicVolume : 0f;
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                float progress = t / 0.8f;
                music[outgoing].volume = Mathf.Lerp(startLevel, 0f, progress) * musicVolume;
                music[incoming].volume = Mathf.Lerp(0f, musicVolume, progress);
                yield return null;
            }
            music[outgoing].Stop();
            music[outgoing].volume = 0f;
            music[incoming].volume = musicVolume;
            transition = null;
        }

        public static void PlayShot(TowerType type)
        {
            int index = (int)type;
            // SFX array follows gun, laser, gas and explosive branches, three tiers each.
            PlayEffect(index, index == 2 ? 0.22f : 0.35f);
        }

        private void ApplySettings()
        {
            float previous = musicVolume;
            musicVolume = GamePreferences.MusicVolume;
            effectsVolume = GamePreferences.EffectsVolume;
            for (int i = 0; i < music.Length; i++)
                music[i].volume = previous > 0f ? music[i].volume * musicVolume / previous
                    : (i == activeMusic ? musicVolume : 0f);
            for (int i = 0; i < voices.Length; i++) voices[i].volume = voiceLevels[i] * effectsVolume;
        }

        public static void StopEffects()
        {
            if (instance == null) return;
            foreach (AudioSource voice in instance.voices) voice.Stop();
        }

        public static void PlayEffect(int index, float volume = 0.5f, float pitch = 1f)
        {
            if (instance == null || index < 0 || index >= instance.effects.Length) return;
            AudioClip clip = instance.effects[index];
            if (clip == null || Time.unscaledTime - instance.lastPlayed[index] < 0.06f) return;
            for (int i = 0; i < instance.voices.Length; i++)
            {
                AudioSource voice = instance.voices[i];
                if (voice.isPlaying) continue;
                instance.lastPlayed[index] = Time.unscaledTime;
                voice.clip = clip;
                voice.pitch = pitch;
                instance.voiceLevels[i] = volume;
                voice.volume = volume * instance.effectsVolume;
                voice.Play();
                return;
            }
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            WaveSpawner.OnWaveStarted -= OnWaveStarted;
            GameManager.OnGameStateChanged -= OnStateChanged;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            GamePreferences.Changed -= ApplySettings;
            instance = null;
        }
    }
}

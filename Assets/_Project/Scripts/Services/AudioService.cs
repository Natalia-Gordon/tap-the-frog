using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace TapTheFrog.Services
{
    public class AudioService
    {
        const string HubMusicFile = "Lilypad_Leap.mp3";
        const string WaterSplashFile = "sfx_water_splash.mp3";
        public const float DefaultMusicVolume = 0.45f;
        public const float DefaultSplashVolume = 0.85f;

        readonly SaveService _save;
        readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();

        AudioSource _sfx;
        AudioSource _music;
        MonoBehaviour _host;
        bool _musicRequested;
        bool _splashLoadStarted;
        bool _sessionMusicMuted;

        /// <summary>Fires whenever session music mute changes (not persisted).</summary>
        public event Action OnMusicMuteChanged;

        /// <summary>Fires when a persisted volume preference changes.</summary>
        public event Action OnVolumeChanged;

        /// <summary>Session-only mute for background music. Cleared on next app launch.</summary>
        public bool MusicMuted
        {
            get => _sessionMusicMuted;
            set
            {
                if (_sessionMusicMuted == value)
                    return;
                _sessionMusicMuted = value;
                ApplyMusicOutput();
                OnMusicMuteChanged?.Invoke();
            }
        }

        /// <summary>Legacy alias — session music mute.</summary>
        public bool Muted
        {
            get => MusicMuted;
            set => MusicMuted = value;
        }

        /// <summary>Persisted background music volume (0–1).</summary>
        public float MusicVolume
        {
            get => Mathf.Clamp01(_save.Data.musicVolume);
            set
            {
                var v = Mathf.Clamp01(value);
                if (Mathf.Abs(_save.Data.musicVolume - v) < 0.0005f && _save.Data.audioPrefsVersion >= 1)
                    return;
                _save.Data.musicVolume = v;
                _save.Data.audioPrefsVersion = 1;
                _save.Save();
                ApplyMusicOutput();
                OnVolumeChanged?.Invoke();
            }
        }

        /// <summary>Persisted water-splash SFX volume (0–1).</summary>
        public float SplashVolume
        {
            get => Mathf.Clamp01(_save.Data.splashVolume);
            set
            {
                var v = Mathf.Clamp01(value);
                if (Mathf.Abs(_save.Data.splashVolume - v) < 0.0005f && _save.Data.audioPrefsVersion >= 1)
                    return;
                _save.Data.splashVolume = v;
                _save.Data.audioPrefsVersion = 1;
                _save.Save();
                OnVolumeChanged?.Invoke();
            }
        }

        public AudioService(SaveService save)
        {
            _save = save;
            EnsureAudioDefaults();
        }

        public void Bind(AudioSource sfx, AudioSource music, MonoBehaviour host)
        {
            _sfx = sfx;
            _music = music;
            _host = host;
            ApplyMusicOutput();
        }

        /// <summary>Start looping hub BGM once; keeps playing across screens.</summary>
        public void EnsureBackgroundMusic()
        {
            if (_musicRequested || _music == null || _host == null)
                return;

            _musicRequested = true;
            if (_music.isPlaying)
            {
                ApplyMusicOutput();
                return;
            }

            _host.StartCoroutine(LoadAndLoopMusic());
            PrefetchWaterSplash();
        }

        public void ToggleMusicMute()
        {
            MusicMuted = !MusicMuted;
        }

        /// <summary>Warm splash clip so first water fall is not silent.</summary>
        public void PrefetchWaterSplash()
        {
            if (_splashLoadStarted || _host == null)
                return;
            _splashLoadStarted = true;
            _host.StartCoroutine(LoadClip(WaterSplashFile, "WaterSplash"));
        }

        public void PlayClick()
        {
            if (_sfx == null)
                return;
            _sfx.PlayOneShot(CreateBlip(880f, 0.05f));
        }

        public void PlaySuccess()
        {
            if (_sfx == null)
                return;
            _sfx.PlayOneShot(CreateBlip(660f, 0.12f));
        }

        /// <summary>Frog splash into water — returns clip length (fallback if not loaded yet).</summary>
        public float PlayWaterSplash()
        {
            const float fallbackDuration = 1.15f;
            if (_clipCache.TryGetValue(WaterSplashFile, out var clip) && clip != null)
            {
                if (_sfx != null)
                    _sfx.PlayOneShot(clip, SplashVolume);
                return Mathf.Max(0.35f, clip.length);
            }

            PrefetchWaterSplash();
            if (_host != null)
                _host.StartCoroutine(PlaySplashWhenReady());
            return fallbackDuration;
        }

        public float WaterSplashDurationSeconds
        {
            get
            {
                if (_clipCache.TryGetValue(WaterSplashFile, out var clip) && clip != null)
                    return Mathf.Max(0.35f, clip.length);
                return 1.15f;
            }
        }

        void EnsureAudioDefaults()
        {
            if (_save.Data.audioPrefsVersion >= 1)
            {
                _save.Data.musicVolume = Mathf.Clamp01(_save.Data.musicVolume);
                _save.Data.splashVolume = Mathf.Clamp01(_save.Data.splashVolume);
                return;
            }

            // Older saves had no volume fields (JsonUtility → 0). Apply defaults once.
            _save.Data.musicVolume = DefaultMusicVolume;
            _save.Data.splashVolume = DefaultSplashVolume;
            _save.Data.audioPrefsVersion = 1;
            _save.Save();
        }

        void ApplyMusicOutput()
        {
            if (_music == null)
                return;
            _music.mute = _sessionMusicMuted;
            _music.volume = _sessionMusicMuted ? 0f : MusicVolume;
        }

        IEnumerator PlaySplashWhenReady()
        {
            var guard = 0f;
            while (guard < 1.5f)
            {
                if (_clipCache.TryGetValue(WaterSplashFile, out var clip) && clip != null)
                {
                    if (_sfx != null)
                        _sfx.PlayOneShot(clip, SplashVolume);
                    yield break;
                }

                guard += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        IEnumerator LoadAndLoopMusic()
        {
            yield return LoadClip(HubMusicFile, "HubMusic");
            if (!_clipCache.TryGetValue(HubMusicFile, out var clip) || clip == null || _music == null)
                yield break;

            _music.clip = clip;
            _music.loop = true;
            _music.playOnAwake = false;
            ApplyMusicOutput();
            _music.Play();
        }

        IEnumerator LoadClip(string fileName, string label)
        {
            if (_clipCache.ContainsKey(fileName) && _clipCache[fileName] != null)
                yield break;

            foreach (var url in ClipUrls(fileName))
            {
                using (var req = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.MPEG))
                {
                    yield return req.SendWebRequest();
                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogWarning(label + " load failed (" + url + "): " + req.error);
                        continue;
                    }

                    var clip = DownloadHandlerAudioClip.GetContent(req);
                    if (clip == null)
                        continue;
                    clip.name = label;
                    _clipCache[fileName] = clip;
                    yield break;
                }
            }

            Debug.LogWarning(label + " clip missing: " + fileName);
        }

        static string[] ClipUrls(string fileName)
        {
            var paths = new[]
            {
                Path.Combine(Application.streamingAssetsPath, fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "StreamingAssets", fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "docs", "music", "jump-the-frog", fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "docs", "jump-the-frog", "music",
                    fileName == WaterSplashFile
                        ? "zapsplat_cartoon_slime_big_squelch_splash_48194.mp3"
                        : fileName == HubMusicFile
                            ? "Lilypad_Leap.mp3"
                            : fileName),
            };

            var urls = new List<string>(paths.Length + 1);
            foreach (var path in paths)
            {
                if (string.IsNullOrEmpty(path))
                    continue;

                if (path.Contains("://"))
                {
                    urls.Add(path.Replace("\\", "/"));
                    continue;
                }

                if (!File.Exists(path) && !Application.streamingAssetsPath.Contains("://"))
                    continue;

                try
                {
                    urls.Add(new System.Uri(path).AbsoluteUri);
                }
                catch
                {
                    urls.Add("file:///" + path.Replace("\\", "/"));
                }
            }

            var stream = Path.Combine(Application.streamingAssetsPath, fileName).Replace("\\", "/");
            if (stream.Contains("://") && !urls.Contains(stream))
                urls.Insert(0, stream);

            return urls.ToArray();
        }

        static AudioClip CreateBlip(float freq, float duration)
        {
            var sampleRate = 44100;
            var samples = Mathf.CeilToInt(sampleRate * duration);
            var clip = AudioClip.Create("blip", samples, 1, sampleRate, false);
            var data = new float[samples];
            for (var i = 0; i < samples; i++)
            {
                var t = i / (float)sampleRate;
                var envelope = 1f - t / duration;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * envelope * 0.25f;
            }

            clip.SetData(data, 0);
            return clip;
        }
    }
}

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
        const float MusicVolume = 0.45f;
        const float SplashVolume = 0.85f;

        readonly SaveService _save;
        readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();

        AudioSource _sfx;
        AudioSource _music;
        MonoBehaviour _host;
        bool _musicRequested;
        bool _splashLoadStarted;

        public bool Muted
        {
            get => _save.Data.muted;
            set
            {
                _save.Data.muted = value;
                _save.Save();
                AudioListener.volume = value ? 0f : 1f;
            }
        }

        public AudioService(SaveService save)
        {
            _save = save;
            AudioListener.volume = Muted ? 0f : 1f;
        }

        public void Bind(AudioSource sfx, AudioSource music, MonoBehaviour host)
        {
            _sfx = sfx;
            _music = music;
            _host = host;
        }

        /// <summary>Start looping hub BGM once; keeps playing across screens.</summary>
        public void EnsureBackgroundMusic()
        {
            if (_musicRequested || _music == null || _host == null)
                return;

            _musicRequested = true;
            if (_music.isPlaying)
                return;

            _host.StartCoroutine(LoadAndLoopMusic());
            PrefetchWaterSplash();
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
            if (Muted || _sfx == null)
                return;
            _sfx.PlayOneShot(CreateBlip(880f, 0.05f));
        }

        public void PlaySuccess()
        {
            if (Muted || _sfx == null)
                return;
            _sfx.PlayOneShot(CreateBlip(660f, 0.12f));
        }

        /// <summary>Frog splash into water — returns clip length (fallback if not loaded yet).</summary>
        public float PlayWaterSplash()
        {
            const float fallbackDuration = 1.15f;
            if (_clipCache.TryGetValue(WaterSplashFile, out var clip) && clip != null)
            {
                if (!Muted && _sfx != null)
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

        IEnumerator PlaySplashWhenReady()
        {
            var guard = 0f;
            while (guard < 1.5f)
            {
                if (_clipCache.TryGetValue(WaterSplashFile, out var clip) && clip != null)
                {
                    if (!Muted && _sfx != null)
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
            _music.volume = MusicVolume;
            _music.playOnAwake = false;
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

using UnityEngine;

namespace TapTheFrog.Services
{
    public class AudioService
    {
        readonly SaveService _save;
        AudioSource _sfx;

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

        public void Bind(AudioSource sfx)
        {
            _sfx = sfx;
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

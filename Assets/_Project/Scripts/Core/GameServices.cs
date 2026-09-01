using TapTheFrog.Services;
using UnityEngine;

namespace TapTheFrog.Core
{
    public class GameServices : MonoBehaviour
    {
        public static GameServices Instance { get; private set; }

        public SaveService Save { get; private set; }
        public ClocksService Clocks { get; private set; }
        public ProgressService Progress { get; private set; }
        public AudioService Audio { get; private set; }

        public static GameServices Ensure()
        {
            if (Instance != null)
                return Instance;

            var go = new GameObject("GameServices");
            DontDestroyOnLoad(go);
            return go.AddComponent<GameServices>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Save = new SaveService();
            Save.Load();
            Clocks = new ClocksService(Save);
            Progress = new ProgressService(Save);
            Audio = new AudioService(Save);

            var audioGo = new GameObject("Audio");
            audioGo.transform.SetParent(transform);

            var sfx = audioGo.AddComponent<AudioSource>();
            sfx.playOnAwake = false;

            var musicGo = new GameObject("Music");
            musicGo.transform.SetParent(audioGo.transform);
            var music = musicGo.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;

            Audio.Bind(sfx, music, this);
        }
    }
}

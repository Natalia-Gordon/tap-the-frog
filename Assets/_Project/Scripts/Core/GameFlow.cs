using System;
using TapTheFrog.Core;
using TapTheFrog.Data;
using UnityEngine;

namespace TapTheFrog.Core
{
    public enum AppScreen
    {
        Splash,
        Hub,
        Carousel,
        JumpTheFrog
    }

    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        public AppScreen Current { get; private set; } = AppScreen.Splash;
        public MiniGameDef SelectedGame { get; private set; }
        public bool PendingNoClocksFlash { get; set; }
        public event Action<AppScreen> OnScreenChanged;

        GameObject _activeRoot;

        public static GameFlow Ensure()
        {
            if (Instance != null)
                return Instance;
            var go = new GameObject("GameFlow");
            DontDestroyOnLoad(go);
            return go.AddComponent<GameFlow>();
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
        }

        public void ShowSplash() => Switch(AppScreen.Splash);
        public void ShowHub() => Switch(AppScreen.Hub);
        public void ShowCarousel() => Switch(AppScreen.Carousel);

        /// <summary>Carousel card tap — enter the mini-game (rules popup lives on the game screen).</summary>
        public void RequestPlay(MiniGameDef def)
        {
            PlaySelected(def);
        }

        public void PlaySelected(MiniGameDef def)
        {
            SelectedGame = def;
            if (def == null || !def.isAvailable)
                return;

            var services = GameServices.Instance;
            if (Debug.isDebugBuild && services.Clocks.Clocks < 1)
                services.Clocks.Add(15);

            if (!services.Clocks.TrySpend(1))
            {
                Debug.Log("Not enough clocks.");
                PendingNoClocksFlash = true;
                return;
            }

            Switch(AppScreen.JumpTheFrog);
        }

        public void RetryJumpTheFrog()
        {
            if (SelectedGame == null || !SelectedGame.isAvailable)
            {
                ShowCarousel();
                return;
            }

            var clocks = GameServices.Instance.Clocks;
            if (Debug.isDebugBuild && clocks.Clocks < 1)
                clocks.Add(15);

            if (!clocks.TrySpend(1))
            {
                ShowCarousel();
                return;
            }

            Switch(AppScreen.JumpTheFrog);
        }

        void Switch(AppScreen screen)
        {
            if (_activeRoot != null)
                Destroy(_activeRoot);

            Current = screen;
            _activeRoot = new GameObject($"Screen_{screen}");
            DontDestroyOnLoad(_activeRoot);

            switch (screen)
            {
                case AppScreen.Splash:
                    _activeRoot.AddComponent<UI.SplashScreen>();
                    break;
                case AppScreen.Hub:
                    _activeRoot.AddComponent<UI.HubScreen>();
                    break;
                case AppScreen.Carousel:
                    _activeRoot.AddComponent<UI.CarouselScreen>();
                    break;
                case AppScreen.JumpTheFrog:
                    _activeRoot.AddComponent<MiniGames.JumpTheFrog.JumpTheFrogGame>();
                    break;
            }

            OnScreenChanged?.Invoke(screen);
        }
    }
}

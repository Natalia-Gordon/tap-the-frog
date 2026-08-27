namespace TapTheFrog.MiniGames
{
    public interface IMiniGame
    {
        string GameId { get; }
        void StartGame();
        void PauseGame(bool paused);
        void FailGame();
        void CompleteGame(float timeOrScore);
    }
}

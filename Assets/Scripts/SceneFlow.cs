namespace MetroKapisi
{
    /// <summary>Scene names in build order and the small bit of state that travels between scenes.</summary>
    public static class SceneFlow
    {
        public const string Splash = "Splash";
        public const string MainMenu = "MainMenu";
        public const string Game = "Game";

        /// <summary>Set by the main menu so the Game scene starts the shift without its own start prompt.</summary>
        public static bool StartGameImmediately;
    }
}

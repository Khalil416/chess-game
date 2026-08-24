using ChessGame.UI;

namespace ChessGame;

// Application entry point — launches the main menu.
internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LauncherForm());
    }
}

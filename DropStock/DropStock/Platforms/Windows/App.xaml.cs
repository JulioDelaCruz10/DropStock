namespace DropStock.WinUI;

// Clase de arranque propia de Windows (WinUI 3). Solo delega en MauiProgram.
public partial class App : MauiWinUIApplication
{
    public App()
    {
        this.InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

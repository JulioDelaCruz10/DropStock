namespace DropStock;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        // Forzamos el tema claro para que los colores definidos en App.xaml se vean igual
        // en todos los dispositivos (si el sistema estuviera en modo oscuro, los textos se perderían).
        UserAppTheme = AppTheme.Light;
    }

    // En las versiones actuales de MAUI la ventana inicial se define aquí (no con MainPage).
    // Usamos NavigationPage para poder abrir pantallas con Navigation.PushAsync().
    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new NavigationPage(new LoginPage()))
        {
            Title = "DropStock"
        };
    }
}

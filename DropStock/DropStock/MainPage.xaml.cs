namespace DropStock;

public partial class MainPage : ContentPage
{
    // Recibimos el nombre del usuario desde el login para poder saludarlo
    public MainPage(string nombreUsuario)
    {
        InitializeComponent();
        EtiquetaSaludo.Text = $"Hola, {nombreUsuario} 👋";
    }

    // Cada botón abre su módulo apilando una nueva página en la navegación
    private async void BotonProductos_Clicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new ProductosPage());
    }

    private async void BotonPedidos_Clicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new PedidosPage());
    }

    private async void BotonReservas_Clicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new ReservasPage());
    }

    private async void BotonResumen_Clicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new ResumenPage());
    }

    private async void BotonCerrarSesion_Clicked(object? sender, EventArgs e)
    {
        bool confirmar = await DisplayAlertAsync("Cerrar sesión", "¿Seguro que quieres salir?", "Sí, salir", "Cancelar");
        if (!confirmar)
        {
            return;
        }

        // Volvemos al login reemplazando la página raíz, así no queda historial hacia atrás
        var ventana = Application.Current?.Windows.FirstOrDefault();
        if (ventana is not null)
        {
            ventana.Page = new NavigationPage(new LoginPage());
        }
    }
}

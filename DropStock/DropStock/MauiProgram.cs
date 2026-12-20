using Microsoft.Extensions.Logging;

namespace DropStock;

public static class MauiProgram
{
    // Aquí se construye y configura la aplicación. No usamos inyección de dependencias:
    // cada pantalla crea lo que necesita, así el flujo es más fácil de seguir para quien aprende.
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

#if DEBUG
        // Muestra mensajes de diagnóstico en la ventana de Salida de Visual Studio (solo en Debug)
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}

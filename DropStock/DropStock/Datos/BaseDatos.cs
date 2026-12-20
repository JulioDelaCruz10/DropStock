using DropStock.Modelos;
using SQLite;

namespace DropStock.Datos;

// Esta clase SOLO hace dos cosas: abrir la conexión a SQLite y crear las tablas.
// Las consultas (CRUD) viven en el .xaml.cs de cada pantalla.
public static class BaseDatos
{
    // Nombre del archivo de la base de datos
    private const string NombreArchivo = "dropstock.db3";

    // Banderas: leer/escribir, crear si no existe y compartir caché entre conexiones
    private const SQLiteOpenFlags Banderas =
        SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache;

    private static SQLiteAsyncConnection? _conexion;

    // Candado para que dos pantallas no intenten crear la conexión al mismo tiempo
    private static readonly SemaphoreSlim _candado = new(1, 1);

    // Devuelve la conexión lista para usar. La primera vez la abre y crea las tablas,
    // así garantizamos que las tablas existan ANTES de la primera consulta.
    public static async Task<SQLiteAsyncConnection> ObtenerConexionAsync()
    {
        if (_conexion is not null)
        {
            return _conexion;
        }

        await _candado.WaitAsync();
        try
        {
            if (_conexion is null)
            {
                // AppDataDirectory es la carpeta privada de datos de la app en cada plataforma
                string ruta = Path.Combine(FileSystem.AppDataDirectory, NombreArchivo);
                var nuevaConexion = new SQLiteAsyncConnection(ruta, Banderas);

                await nuevaConexion.CreateTableAsync<Usuario>();
                await nuevaConexion.CreateTableAsync<ProductosModel>();
                await nuevaConexion.CreateTableAsync<PedidosModel>();
                await nuevaConexion.CreateTableAsync<ReservasModel>();
                await nuevaConexion.CreateTableAsync<ResumenModel>();

                // Solo guardamos la conexión cuando todo salió bien
                _conexion = nuevaConexion;
            }
        }
        finally
        {
            _candado.Release();
        }

        return _conexion;
    }
}

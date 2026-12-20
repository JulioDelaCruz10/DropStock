using System.Security.Cryptography;
using DropStock.Datos;
using DropStock.Modelos;

namespace DropStock;

public partial class LoginPage : ContentPage
{
    // Parámetros del hash de contraseñas (PBKDF2). Más iteraciones = más difícil de adivinar por fuerza bruta.
    private const int Iteraciones = 100_000;
    private const int TamanoSal = 16;
    private const int TamanoHash = 32;

    // Evita sembrar los datos de ejemplo más de una vez por ejecución
    private static bool _datosPreparados;

    public LoginPage()
    {
        InitializeComponent();
    }

    // Se ejecuta cada vez que la pantalla aparece. Aquí preparamos la base de datos.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await PrepararDatosAsync();
    }

    // Crea el usuario admin y los datos de ejemplo SOLO si todavía no existen (primera ejecución).
    private async Task PrepararDatosAsync()
    {
        try
        {
            if (!_datosPreparados)
            {
                var con = await BaseDatos.ObtenerConexionAsync();

                // --- Usuario administrador ---
                int admins = await con.Table<Usuario>().Where(u => u.NombreUsuario == "admin").CountAsync();
                if (admins == 0)
                {
                    byte[] sal = RandomNumberGenerator.GetBytes(TamanoSal);
                    await con.InsertAsync(new Usuario
                    {
                        NombreUsuario = "admin",
                        Sal = Convert.ToBase64String(sal),
                        HashContrasena = Convert.ToBase64String(CalcularHash("Admin123", sal))
                    });
                }

                // --- 3 productos de ejemplo ---
                if (await con.Table<ProductosModel>().CountAsync() == 0)
                {
                    await con.InsertAllAsync(new[]
                    {
                        new ProductosModel { Nombre = "Camiseta Oversize Negra", Categoria = "Camisetas", Talla = "M",  Precio = 22.00m, Stock = 30, Activo = true },
                        new ProductosModel { Nombre = "Hoodie Edición Limitada", Categoria = "Buzos",     Talla = "L",  Precio = 45.50m, Stock = 15, Activo = true },
                        new ProductosModel { Nombre = "Gorra Drop 01",           Categoria = "Accesorios", Talla = "Única", Precio = 14.99m, Stock = 40, Activo = true }
                    });
                }

                // --- 3 pedidos de ejemplo ---
                if (await con.Table<PedidosModel>().CountAsync() == 0)
                {
                    await con.InsertAllAsync(new[]
                    {
                        new PedidosModel { Cliente = "María Torres",  Producto = "Camiseta Oversize Negra", Cantidad = 2, Total = 44.00m, Fecha = DateTime.Today.AddDays(-2), Pagado = true },
                        new PedidosModel { Cliente = "Carlos Vera",   Producto = "Hoodie Edición Limitada", Cantidad = 1, Total = 45.50m, Fecha = DateTime.Today.AddDays(-1), Pagado = false },
                        new PedidosModel { Cliente = "Ana Salazar",   Producto = "Gorra Drop 01",           Cantidad = 3, Total = 44.97m, Fecha = DateTime.Today,              Pagado = true }
                    });
                }

                // --- 3 reservas de ejemplo ---
                if (await con.Table<ReservasModel>().CountAsync() == 0)
                {
                    await con.InsertAllAsync(new[]
                    {
                        new ReservasModel { Contacto = "0991234567",       Producto = "Hoodie Edición Limitada", Unidades = 2, Vence = DateTime.Today.AddDays(3), Confirmada = false },
                        new ReservasModel { Contacto = "luis@correo.com",  Producto = "Camiseta Oversize Negra", Unidades = 1, Vence = DateTime.Today.AddDays(5), Confirmada = true },
                        new ReservasModel { Contacto = "0987654321",       Producto = "Gorra Drop 01",           Unidades = 4, Vence = DateTime.Today.AddDays(7), Confirmada = false }
                    });
                }

                // --- 3 cortes de resumen de ejemplo ---
                if (await con.Table<ResumenModel>().CountAsync() == 0)
                {
                    await con.InsertAllAsync(new[]
                    {
                        new ResumenModel { UnidadesRestantes = 85, PedidosTotal = 0, IngresoEstimado = 0m,      FechaCorte = DateTime.Today.AddDays(-3) },
                        new ResumenModel { UnidadesRestantes = 78, PedidosTotal = 2, IngresoEstimado = 89.50m,  FechaCorte = DateTime.Today.AddDays(-1) },
                        new ResumenModel { UnidadesRestantes = 85, PedidosTotal = 3, IngresoEstimado = 134.47m, FechaCorte = DateTime.Today }
                    });
                }

                _datosPreparados = true;
            }

            EtiquetaEstado.Text = "Usuario de prueba: admin / Admin123";
            BotonIngresar.IsEnabled = true;
        }
        catch (Exception ex)
        {
            EtiquetaEstado.Text = "No se pudo preparar la base de datos.";
            await DisplayAlertAsync("Error de base de datos", $"No se pudo preparar la base de datos: {ex.Message}", "OK");
        }
    }

    // Calcula el hash PBKDF2 (SHA-256) de una contraseña con una sal dada
    private static byte[] CalcularHash(string contrasena, byte[] sal)
    {
        return Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);
    }

    // Permite iniciar sesión con la tecla Enter en el campo de contraseña
    private void EntryContrasena_Completed(object? sender, EventArgs e)
    {
        BotonIngresar_Clicked(sender, e);
    }

    private async void BotonIngresar_Clicked(object? sender, EventArgs e)
    {
        string nombre = (EntryUsuario.Text ?? string.Empty).Trim();
        string contrasena = EntryContrasena.Text ?? string.Empty;

        // Validación de campos obligatorios antes de consultar la base de datos
        if (nombre.Length == 0 || contrasena.Length == 0)
        {
            await DisplayAlertAsync("Datos incompletos", "Escribe tu usuario y tu contraseña.", "OK");
            return;
        }

        BotonIngresar.IsEnabled = false;
        try
        {
            var con = await BaseDatos.ObtenerConexionAsync();
            Usuario? usuario = await con.Table<Usuario>().Where(u => u.NombreUsuario == nombre).FirstOrDefaultAsync();

            bool valido = false;
            if (usuario is not null)
            {
                // Recalculamos el hash con la sal guardada y lo comparamos en tiempo constante
                byte[] sal = Convert.FromBase64String(usuario.Sal);
                byte[] esperado = Convert.FromBase64String(usuario.HashContrasena);
                byte[] calculado = CalcularHash(contrasena, sal);
                valido = CryptographicOperations.FixedTimeEquals(esperado, calculado);
            }

            if (!valido)
            {
                await DisplayAlertAsync("Credenciales incorrectas", "El usuario o la contraseña no son correctos.", "OK");
                EntryContrasena.Text = string.Empty;
                return;
            }

            // Reemplazamos la página raíz de la ventana: así el botón "atrás" no puede volver al login
            var ventana = Application.Current?.Windows.FirstOrDefault();
            if (ventana is not null)
            {
                ventana.Page = new NavigationPage(new MainPage(usuario!.NombreUsuario));
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"No se pudo iniciar sesión: {ex.Message}", "OK");
        }
        finally
        {
            BotonIngresar.IsEnabled = true;
        }
    }
}

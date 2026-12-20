using System.Globalization;
using DropStock.Datos;
using DropStock.Modelos;

namespace DropStock;

public partial class ProductosPage : ContentPage
{
    // Lista completa traída de la base de datos; el buscador filtra sobre esta lista en memoria
    private List<ProductosModel> _todos = new();

    // Producto que se está editando. Si es null, el formulario está en modo "agregar".
    private ProductosModel? _enEdicion;

    public ProductosPage()
    {
        InitializeComponent();
    }

    // Recargamos la lista cada vez que la pantalla aparece
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarAsync();
    }

    // ---------- LISTAR ----------
    private async Task CargarAsync()
    {
        try
        {
            var con = await BaseDatos.ObtenerConexionAsync();
            _todos = await con.Table<ProductosModel>().OrderBy(p => p.Nombre).ToListAsync();
            AplicarFiltro();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudieron cargar los productos: {ex.Message}", "OK");
        }
    }

    // ---------- BUSCAR ----------
    // Filtra la lista en memoria por nombre, categoría o talla (sin distinguir mayúsculas)
    private void AplicarFiltro()
    {
        string texto = (BarraBusqueda.Text ?? string.Empty).Trim();
        IEnumerable<ProductosModel> resultado = _todos;

        if (texto.Length > 0)
        {
            resultado = _todos.Where(p =>
                p.Nombre.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                p.Categoria.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                p.Talla.Contains(texto, StringComparison.OrdinalIgnoreCase));
        }

        var lista = resultado.ToList();
        ListaProductos.ItemsSource = lista;
        EtiquetaVacio.IsVisible = lista.Count == 0;
        ListaProductos.IsVisible = lista.Count > 0;
    }

    private void BarraBusqueda_TextChanged(object? sender, TextChangedEventArgs e)
    {
        AplicarFiltro();
    }

    // ---------- Mostrar / ocultar formulario ----------
    private void MostrarFormulario(bool mostrar)
    {
        PanelFormulario.IsVisible = mostrar;
        PanelLista.IsVisible = !mostrar;
    }

    // ---------- AGREGAR ----------
    private void BotonNuevo_Clicked(object? sender, EventArgs e)
    {
        _enEdicion = null;
        TituloFormulario.Text = "Nuevo producto";
        EntryNombre.Text = string.Empty;
        EntryCategoria.Text = string.Empty;
        EntryTalla.Text = string.Empty;
        EntryPrecio.Text = string.Empty;
        EntryStock.Text = string.Empty;
        SwitchActivo.IsToggled = true;
        MostrarFormulario(true);
    }

    // ---------- EDITAR ----------
    private void BotonEditar_Clicked(object? sender, EventArgs e)
    {
        // El BindingContext del botón es el producto de esa fila de la lista
        if ((sender as Button)?.BindingContext is not ProductosModel producto)
        {
            return;
        }

        _enEdicion = producto;
        TituloFormulario.Text = "Editar producto";
        EntryNombre.Text = producto.Nombre;
        EntryCategoria.Text = producto.Categoria;
        EntryTalla.Text = producto.Talla;
        EntryPrecio.Text = producto.Precio.ToString("0.00", CultureInfo.InvariantCulture);
        EntryStock.Text = producto.Stock.ToString(CultureInfo.InvariantCulture);
        SwitchActivo.IsToggled = producto.Activo;
        MostrarFormulario(true);
    }

    // ---------- GUARDAR (insertar o actualizar) ----------
    private async void BotonGuardar_Clicked(object? sender, EventArgs e)
    {
        // 1) Validaciones: campos obligatorios y formatos numéricos
        string nombre = (EntryNombre.Text ?? string.Empty).Trim();
        string categoria = (EntryCategoria.Text ?? string.Empty).Trim();
        string talla = (EntryTalla.Text ?? string.Empty).Trim();

        if (nombre.Length == 0 || categoria.Length == 0 || talla.Length == 0)
        {
            await DisplayAlertAsync("Datos incompletos", "Nombre, categoría y talla son obligatorios.", "OK");
            return;
        }

        if (!TryLeerDecimal(EntryPrecio.Text, out decimal precio) || precio < 0)
        {
            await DisplayAlertAsync("Precio no válido", "Escribe un precio numérico mayor o igual a 0 (ejemplo: 22.50).", "OK");
            return;
        }

        if (!int.TryParse((EntryStock.Text ?? string.Empty).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int stock))
        {
            await DisplayAlertAsync("Stock no válido", "Escribe un stock entero mayor o igual a 0 (ejemplo: 30).", "OK");
            return;
        }

        // 2) Guardar en la base de datos
        BotonGuardar.IsEnabled = false;
        try
        {
            var con = await BaseDatos.ObtenerConexionAsync();

            if (_enEdicion is null)
            {
                await con.InsertAsync(new ProductosModel
                {
                    Nombre = nombre,
                    Categoria = categoria,
                    Talla = talla,
                    Precio = precio,
                    Stock = stock,
                    Activo = SwitchActivo.IsToggled
                });
            }
            else
            {
                _enEdicion.Nombre = nombre;
                _enEdicion.Categoria = categoria;
                _enEdicion.Talla = talla;
                _enEdicion.Precio = precio;
                _enEdicion.Stock = stock;
                _enEdicion.Activo = SwitchActivo.IsToggled;
                await con.UpdateAsync(_enEdicion);
            }

            MostrarFormulario(false);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudo guardar el producto: {ex.Message}", "OK");
        }
        finally
        {
            BotonGuardar.IsEnabled = true;
        }
    }

    private void BotonCancelar_Clicked(object? sender, EventArgs e)
    {
        MostrarFormulario(false);
    }

    // ---------- ELIMINAR (con confirmación) ----------
    private async void BotonEliminar_Clicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.BindingContext is not ProductosModel producto)
        {
            return;
        }

        bool confirmar = await DisplayAlertAsync("Eliminar producto",
            $"¿Seguro que quieres eliminar \"{producto.Nombre}\"? Esta acción no se puede deshacer.",
            "Sí, eliminar", "Cancelar");
        if (!confirmar)
        {
            return;
        }

        try
        {
            var con = await BaseDatos.ObtenerConexionAsync();
            await con.DeleteAsync(producto);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudo eliminar el producto: {ex.Message}", "OK");
        }
    }

    // Convierte texto a decimal aceptando punto o coma como separador decimal.
    // Usamos la cultura invariante para que "22.50" nunca se interprete como 2250 según el idioma del equipo.
    private static bool TryLeerDecimal(string? texto, out decimal valor)
    {
        string limpio = (texto ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(limpio, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor);
    }
}

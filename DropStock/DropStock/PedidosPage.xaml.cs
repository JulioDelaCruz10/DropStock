using System.Globalization;
using DropStock.Datos;
using DropStock.Modelos;

namespace DropStock;

public partial class PedidosPage : ContentPage
{
    // Lista completa de pedidos; el buscador filtra sobre ella en memoria
    private List<PedidosModel> _todos = new();

    // Productos disponibles para el Picker y para calcular el total (precio × cantidad)
    private List<ProductosModel> _productos = new();

    // Pedido en edición. Si es null, el formulario está en modo "agregar".
    private PedidosModel? _enEdicion;

    public PedidosPage()
    {
        InitializeComponent();
    }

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
            _todos = await con.Table<PedidosModel>().OrderByDescending(p => p.Fecha).ToListAsync();
            _productos = await con.Table<ProductosModel>().OrderBy(p => p.Nombre).ToListAsync();
            AplicarFiltro();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudieron cargar los pedidos: {ex.Message}", "OK");
        }
    }

    // ---------- BUSCAR ----------
    // Busca por cliente, producto o fecha (dd/MM/yyyy), sin distinguir mayúsculas
    private void AplicarFiltro()
    {
        string texto = (BarraBusqueda.Text ?? string.Empty).Trim();
        IEnumerable<PedidosModel> resultado = _todos;

        if (texto.Length > 0)
        {
            resultado = _todos.Where(p =>
                p.Cliente.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                p.Producto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                p.Fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture).Contains(texto));
        }

        var lista = resultado.ToList();
        ListaPedidos.ItemsSource = lista;
        EtiquetaVacio.IsVisible = lista.Count == 0;
        ListaPedidos.IsVisible = lista.Count > 0;
    }

    private void BarraBusqueda_TextChanged(object? sender, TextChangedEventArgs e)
    {
        AplicarFiltro();
    }

    private void MostrarFormulario(bool mostrar)
    {
        PanelFormulario.IsVisible = mostrar;
        PanelLista.IsVisible = !mostrar;
    }

    // Llena el Picker con los nombres de producto. Si el pedido usa un producto que ya no existe,
    // lo agregamos igualmente para no perder el dato al editar.
    private void LlenarPicker(string? productoSeleccionado)
    {
        var nombres = _productos.Select(p => p.Nombre).ToList();
        if (!string.IsNullOrEmpty(productoSeleccionado) && !nombres.Contains(productoSeleccionado))
        {
            nombres.Insert(0, productoSeleccionado);
        }

        PickerProducto.ItemsSource = nombres;
        PickerProducto.SelectedItem = string.IsNullOrEmpty(productoSeleccionado) ? null : productoSeleccionado;
    }

    // ---------- AGREGAR ----------
    private async void BotonNuevo_Clicked(object? sender, EventArgs e)
    {
        if (_productos.Count == 0)
        {
            await DisplayAlertAsync("Sin productos", "Primero crea al menos un producto en el módulo Productos.", "OK");
            return;
        }

        _enEdicion = null;
        TituloFormulario.Text = "Nuevo pedido";
        EntryCliente.Text = string.Empty;
        LlenarPicker(null);
        EntryCantidad.Text = string.Empty;
        EntryTotal.Text = string.Empty;
        SelectorFecha.Date = DateTime.Today;
        SwitchPagado.IsToggled = false;
        MostrarFormulario(true);
    }

    // ---------- EDITAR ----------
    private void BotonEditar_Clicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.BindingContext is not PedidosModel pedido)
        {
            return;
        }

        _enEdicion = pedido;
        TituloFormulario.Text = "Editar pedido";
        EntryCliente.Text = pedido.Cliente;
        LlenarPicker(pedido.Producto);
        EntryCantidad.Text = pedido.Cantidad.ToString(CultureInfo.InvariantCulture);
        EntryTotal.Text = pedido.Total.ToString("0.00", CultureInfo.InvariantCulture);
        SelectorFecha.Date = pedido.Fecha;
        SwitchPagado.IsToggled = pedido.Pagado;
        MostrarFormulario(true);
    }

    // Busca el precio del producto elegido y calcula precio × cantidad
    private bool TryCalcularTotal(out decimal total)
    {
        total = 0m;
        string? nombre = PickerProducto.SelectedItem as string;
        var producto = _productos.FirstOrDefault(p => p.Nombre == nombre);

        if (producto is null ||
            !int.TryParse((EntryCantidad.Text ?? string.Empty).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int cantidad) ||
            cantidad <= 0)
        {
            return false;
        }

        total = producto.Precio * cantidad;
        return true;
    }

    private async void BotonCalcular_Clicked(object? sender, EventArgs e)
    {
        if (TryCalcularTotal(out decimal total))
        {
            EntryTotal.Text = total.ToString("0.00", CultureInfo.InvariantCulture);
        }
        else
        {
            await DisplayAlertAsync("No se puede calcular", "Elige un producto del catálogo e indica una cantidad entera mayor a 0.", "OK");
        }
    }

    // ---------- GUARDAR ----------
    private async void BotonGuardar_Clicked(object? sender, EventArgs e)
    {
        string cliente = (EntryCliente.Text ?? string.Empty).Trim();
        string? producto = PickerProducto.SelectedItem as string;

        if (cliente.Length == 0)
        {
            await DisplayAlertAsync("Datos incompletos", "El nombre del cliente es obligatorio.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(producto))
        {
            await DisplayAlertAsync("Datos incompletos", "Selecciona un producto.", "OK");
            return;
        }

        if (!int.TryParse((EntryCantidad.Text ?? string.Empty).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int cantidad) || cantidad <= 0)
        {
            await DisplayAlertAsync("Cantidad no válida", "Escribe una cantidad entera mayor a 0.", "OK");
            return;
        }

        // Si el total está vacío lo calculamos; si tiene texto, debe ser un número válido
        decimal total;
        string textoTotal = (EntryTotal.Text ?? string.Empty).Trim();
        if (textoTotal.Length == 0)
        {
            if (!TryCalcularTotal(out total))
            {
                await DisplayAlertAsync("Total no válido", "Escribe el total (ejemplo: 44.00) o elige un producto del catálogo para calcularlo.", "OK");
                return;
            }
        }
        else if (!TryLeerDecimal(textoTotal, out total) || total < 0)
        {
            await DisplayAlertAsync("Total no válido", "Escribe un total numérico mayor o igual a 0 (ejemplo: 44.00).", "OK");
            return;
        }

        // Convert.ToDateTime funciona igual si DatePicker.Date es DateTime o DateTime? según la versión
        DateTime fecha = Convert.ToDateTime(SelectorFecha.Date);
        if (fecha == DateTime.MinValue)
        {
            fecha = DateTime.Today;
        }

        BotonGuardar.IsEnabled = false;
        try
        {
            var con = await BaseDatos.ObtenerConexionAsync();

            if (_enEdicion is null)
            {
                await con.InsertAsync(new PedidosModel
                {
                    Cliente = cliente,
                    Producto = producto,
                    Cantidad = cantidad,
                    Total = total,
                    Fecha = fecha,
                    Pagado = SwitchPagado.IsToggled
                });
            }
            else
            {
                _enEdicion.Cliente = cliente;
                _enEdicion.Producto = producto;
                _enEdicion.Cantidad = cantidad;
                _enEdicion.Total = total;
                _enEdicion.Fecha = fecha;
                _enEdicion.Pagado = SwitchPagado.IsToggled;
                await con.UpdateAsync(_enEdicion);
            }

            MostrarFormulario(false);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudo guardar el pedido: {ex.Message}", "OK");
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
        if ((sender as Button)?.BindingContext is not PedidosModel pedido)
        {
            return;
        }

        bool confirmar = await DisplayAlertAsync("Eliminar pedido",
            $"¿Seguro que quieres eliminar el pedido de \"{pedido.Cliente}\"? Esta acción no se puede deshacer.",
            "Sí, eliminar", "Cancelar");
        if (!confirmar)
        {
            return;
        }

        try
        {
            var con = await BaseDatos.ObtenerConexionAsync();
            await con.DeleteAsync(pedido);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudo eliminar el pedido: {ex.Message}", "OK");
        }
    }

    // Acepta punto o coma como separador decimal usando cultura invariante
    private static bool TryLeerDecimal(string? texto, out decimal valor)
    {
        string limpio = (texto ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(limpio, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor);
    }
}

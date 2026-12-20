using System.Globalization;
using DropStock.Datos;
using DropStock.Modelos;

namespace DropStock;

public partial class ReservasPage : ContentPage
{
    // Lista completa de reservas; el buscador filtra sobre ella en memoria
    private List<ReservasModel> _todos = new();

    // Productos para llenar el Picker
    private List<ProductosModel> _productos = new();

    // Reserva en edición. Si es null, el formulario está en modo "agregar".
    private ReservasModel? _enEdicion;

    public ReservasPage()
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
            _todos = await con.Table<ReservasModel>().OrderBy(r => r.Vence).ToListAsync();
            _productos = await con.Table<ProductosModel>().OrderBy(p => p.Nombre).ToListAsync();
            AplicarFiltro();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudieron cargar las reservas: {ex.Message}", "OK");
        }
    }

    // ---------- BUSCAR ----------
    // Busca por contacto, producto o fecha de vencimiento (dd/MM/yyyy)
    private void AplicarFiltro()
    {
        string texto = (BarraBusqueda.Text ?? string.Empty).Trim();
        IEnumerable<ReservasModel> resultado = _todos;

        if (texto.Length > 0)
        {
            resultado = _todos.Where(r =>
                r.Contacto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                r.Producto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                r.Vence.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture).Contains(texto));
        }

        var lista = resultado.ToList();
        ListaReservas.ItemsSource = lista;
        EtiquetaVacio.IsVisible = lista.Count == 0;
        ListaReservas.IsVisible = lista.Count > 0;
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

    // Llena el Picker; si la reserva usa un producto que ya no existe, lo conservamos en la lista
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
        TituloFormulario.Text = "Nueva reserva";
        EntryContacto.Text = string.Empty;
        LlenarPicker(null);
        EntryUnidades.Text = string.Empty;
        SelectorVence.Date = DateTime.Today.AddDays(3);
        SwitchConfirmada.IsToggled = false;
        MostrarFormulario(true);
    }

    // ---------- EDITAR ----------
    private void BotonEditar_Clicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.BindingContext is not ReservasModel reserva)
        {
            return;
        }

        _enEdicion = reserva;
        TituloFormulario.Text = "Editar reserva";
        EntryContacto.Text = reserva.Contacto;
        LlenarPicker(reserva.Producto);
        EntryUnidades.Text = reserva.Unidades.ToString(CultureInfo.InvariantCulture);
        SelectorVence.Date = reserva.Vence;
        SwitchConfirmada.IsToggled = reserva.Confirmada;
        MostrarFormulario(true);
    }

    // ---------- GUARDAR ----------
    private async void BotonGuardar_Clicked(object? sender, EventArgs e)
    {
        string contacto = (EntryContacto.Text ?? string.Empty).Trim();
        string? producto = PickerProducto.SelectedItem as string;

        if (contacto.Length == 0)
        {
            await DisplayAlertAsync("Datos incompletos", "El contacto es obligatorio.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(producto))
        {
            await DisplayAlertAsync("Datos incompletos", "Selecciona un producto.", "OK");
            return;
        }

        if (!int.TryParse((EntryUnidades.Text ?? string.Empty).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int unidades) || unidades <= 0)
        {
            await DisplayAlertAsync("Unidades no válidas", "Escribe un número entero de unidades mayor a 0.", "OK");
            return;
        }

        // Convert.ToDateTime funciona igual si DatePicker.Date es DateTime o DateTime? según la versión
        DateTime vence = Convert.ToDateTime(SelectorVence.Date);
        if (vence == DateTime.MinValue)
        {
            vence = DateTime.Today;
        }

        BotonGuardar.IsEnabled = false;
        try
        {
            var con = await BaseDatos.ObtenerConexionAsync();

            if (_enEdicion is null)
            {
                await con.InsertAsync(new ReservasModel
                {
                    Contacto = contacto,
                    Producto = producto,
                    Unidades = unidades,
                    Vence = vence,
                    Confirmada = SwitchConfirmada.IsToggled
                });
            }
            else
            {
                _enEdicion.Contacto = contacto;
                _enEdicion.Producto = producto;
                _enEdicion.Unidades = unidades;
                _enEdicion.Vence = vence;
                _enEdicion.Confirmada = SwitchConfirmada.IsToggled;
                await con.UpdateAsync(_enEdicion);
            }

            MostrarFormulario(false);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudo guardar la reserva: {ex.Message}", "OK");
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
        if ((sender as Button)?.BindingContext is not ReservasModel reserva)
        {
            return;
        }

        bool confirmar = await DisplayAlertAsync("Eliminar reserva",
            $"¿Seguro que quieres eliminar la reserva de \"{reserva.Contacto}\"? Esta acción no se puede deshacer.",
            "Sí, eliminar", "Cancelar");
        if (!confirmar)
        {
            return;
        }

        try
        {
            var con = await BaseDatos.ObtenerConexionAsync();
            await con.DeleteAsync(reserva);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudo eliminar la reserva: {ex.Message}", "OK");
        }
    }
}

using System.Globalization;
using DropStock.Datos;
using DropStock.Modelos;

namespace DropStock;

public partial class ResumenPage : ContentPage
{
    // Lista completa de cortes; el buscador filtra sobre ella en memoria
    private List<ResumenModel> _todos = new();

    // Corte en edición. Si es null, el formulario está en modo "agregar".
    private ResumenModel? _enEdicion;

    public ResumenPage()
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
            _todos = await con.Table<ResumenModel>().OrderByDescending(r => r.FechaCorte).ToListAsync();
            AplicarFiltro();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudieron cargar los cortes: {ex.Message}", "OK");
        }
    }

    // ---------- BUSCAR ----------
    // Busca por fecha (dd/MM/yyyy) o por las cifras del corte, tratadas como texto
    private void AplicarFiltro()
    {
        string texto = (BarraBusqueda.Text ?? string.Empty).Trim();
        IEnumerable<ResumenModel> resultado = _todos;

        if (texto.Length > 0)
        {
            resultado = _todos.Where(r =>
                r.FechaCorte.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture).Contains(texto) ||
                r.UnidadesRestantes.ToString(CultureInfo.InvariantCulture).Contains(texto) ||
                r.PedidosTotal.ToString(CultureInfo.InvariantCulture).Contains(texto) ||
                r.IngresoEstimado.ToString("0.00", CultureInfo.InvariantCulture).Contains(texto));
        }

        var lista = resultado.ToList();
        ListaResumen.ItemsSource = lista;
        EtiquetaVacio.IsVisible = lista.Count == 0;
        ListaResumen.IsVisible = lista.Count > 0;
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

    // ---------- AGREGAR (manual) ----------
    private void BotonNuevo_Clicked(object? sender, EventArgs e)
    {
        _enEdicion = null;
        TituloFormulario.Text = "Nuevo corte";
        EntryUnidades.Text = string.Empty;
        EntryPedidos.Text = string.Empty;
        EntryIngreso.Text = string.Empty;
        SelectorCorte.Date = DateTime.Today;
        MostrarFormulario(true);
    }

    // ---------- AGREGAR (automático) ----------
    // Calcula el corte a partir de los datos reales de Productos y Pedidos
    private async void BotonAutomatico_Clicked(object? sender, EventArgs e)
    {
        try
        {
            var con = await BaseDatos.ObtenerConexionAsync();
            var productos = await con.Table<ProductosModel>().Where(p => p.Activo).ToListAsync();
            var pedidos = await con.Table<PedidosModel>().ToListAsync();

            var corte = new ResumenModel
            {
                UnidadesRestantes = productos.Sum(p => p.Stock),
                PedidosTotal = pedidos.Count,
                IngresoEstimado = pedidos.Sum(p => p.Total),
                FechaCorte = DateTime.Today
            };

            bool confirmar = await DisplayAlertAsync("Generar corte automático",
                $"Se guardará un corte con {corte.UnidadesRestantes} unidades restantes, " +
                $"{corte.PedidosTotal} pedidos e ingreso estimado de ${corte.IngresoEstimado:N2}. ¿Continuar?",
                "Sí, guardar", "Cancelar");
            if (!confirmar)
            {
                return;
            }

            await con.InsertAsync(corte);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudo generar el corte: {ex.Message}", "OK");
        }
    }

    // ---------- EDITAR ----------
    private void BotonEditar_Clicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.BindingContext is not ResumenModel corte)
        {
            return;
        }

        _enEdicion = corte;
        TituloFormulario.Text = "Editar corte";
        EntryUnidades.Text = corte.UnidadesRestantes.ToString(CultureInfo.InvariantCulture);
        EntryPedidos.Text = corte.PedidosTotal.ToString(CultureInfo.InvariantCulture);
        EntryIngreso.Text = corte.IngresoEstimado.ToString("0.00", CultureInfo.InvariantCulture);
        SelectorCorte.Date = corte.FechaCorte;
        MostrarFormulario(true);
    }

    // ---------- GUARDAR ----------
    private async void BotonGuardar_Clicked(object? sender, EventArgs e)
    {
        if (!int.TryParse((EntryUnidades.Text ?? string.Empty).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int unidades))
        {
            await DisplayAlertAsync("Unidades no válidas", "Escribe un número entero mayor o igual a 0.", "OK");
            return;
        }

        if (!int.TryParse((EntryPedidos.Text ?? string.Empty).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int pedidos))
        {
            await DisplayAlertAsync("Pedidos no válidos", "Escribe un número entero mayor o igual a 0.", "OK");
            return;
        }

        if (!TryLeerDecimal(EntryIngreso.Text, out decimal ingreso) || ingreso < 0)
        {
            await DisplayAlertAsync("Ingreso no válido", "Escribe un ingreso numérico mayor o igual a 0 (ejemplo: 134.47).", "OK");
            return;
        }

        // Convert.ToDateTime funciona igual si DatePicker.Date es DateTime o DateTime? según la versión
        DateTime fecha = Convert.ToDateTime(SelectorCorte.Date);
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
                await con.InsertAsync(new ResumenModel
                {
                    UnidadesRestantes = unidades,
                    PedidosTotal = pedidos,
                    IngresoEstimado = ingreso,
                    FechaCorte = fecha
                });
            }
            else
            {
                _enEdicion.UnidadesRestantes = unidades;
                _enEdicion.PedidosTotal = pedidos;
                _enEdicion.IngresoEstimado = ingreso;
                _enEdicion.FechaCorte = fecha;
                await con.UpdateAsync(_enEdicion);
            }

            MostrarFormulario(false);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudo guardar el corte: {ex.Message}", "OK");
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
        if ((sender as Button)?.BindingContext is not ResumenModel corte)
        {
            return;
        }

        bool confirmar = await DisplayAlertAsync("Eliminar corte",
            $"¿Seguro que quieres eliminar el corte del {corte.FechaCorte:dd/MM/yyyy}? Esta acción no se puede deshacer.",
            "Sí, eliminar", "Cancelar");
        if (!confirmar)
        {
            return;
        }

        try
        {
            var con = await BaseDatos.ObtenerConexionAsync();
            await con.DeleteAsync(corte);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de base de datos", $"No se pudo eliminar el corte: {ex.Message}", "OK");
        }
    }

    // Acepta punto o coma como separador decimal usando cultura invariante
    private static bool TryLeerDecimal(string? texto, out decimal valor)
    {
        string limpio = (texto ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(limpio, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor);
    }
}

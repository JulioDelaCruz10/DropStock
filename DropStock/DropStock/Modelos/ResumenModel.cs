using SQLite;

namespace DropStock.Modelos;

// Un "corte" del drop: foto del inventario y los ingresos en una fecha
public class ResumenModel
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int UnidadesRestantes { get; set; }
    public int PedidosTotal { get; set; }
    public decimal IngresoEstimado { get; set; }
    public DateTime FechaCorte { get; set; }
}

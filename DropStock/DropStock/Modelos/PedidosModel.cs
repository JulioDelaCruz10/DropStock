using SQLite;

namespace DropStock.Modelos;

// Un pedido realizado por un cliente
public class PedidosModel
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Cliente { get; set; } = string.Empty;
    public string Producto { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal Total { get; set; }
    public DateTime Fecha { get; set; }
    public bool Pagado { get; set; }
}

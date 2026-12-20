using SQLite;

namespace DropStock.Modelos;

// Una reserva de unidades que vence en una fecha
public class ReservasModel
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Contacto { get; set; } = string.Empty;
    public string Producto { get; set; } = string.Empty;
    public int Unidades { get; set; }
    public DateTime Vence { get; set; }
    public bool Confirmada { get; set; }
}

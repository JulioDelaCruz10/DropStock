using SQLite;

namespace DropStock.Modelos;

// Tabla de usuarios para el inicio de sesión.
// La contraseña NUNCA se guarda en texto plano: se guarda su hash y la sal usada.
public class Usuario
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string NombreUsuario { get; set; } = string.Empty;

    // Hash PBKDF2 de la contraseña, codificado en Base64
    public string HashContrasena { get; set; } = string.Empty;

    // Sal aleatoria única por usuario, codificada en Base64
    public string Sal { get; set; } = string.Empty;
}

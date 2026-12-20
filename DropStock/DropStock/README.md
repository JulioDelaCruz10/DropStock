# DropStock

Aplicación .NET 10 MAUI (C# + XAML) para gestionar lanzamientos limitados (*drops*): inventario por talla o variante, pedidos, reservas y cortes de ingresos estimados, con persistencia local en SQLite.

Proyecto académico desarrollado con asistencia de inteligencia artificial (Claude, de Anthropic) a partir de un prompt creado con el Generador de Prompts de la Semana 12. El prompt completo está en [`docs/prompt-generado.md`](docs/prompt-generado.md).

## Características

- Inicio de sesión contra la tabla `Usuario` (contraseñas con hash y sal, PBKDF2-SHA256).
- Cuatro módulos con **Listar, Agregar, Editar, Eliminar (con confirmación) y Buscar**: Productos, Pedidos, Reservas y Resumen.
- El módulo Resumen puede generar un **corte automático** (unidades restantes, pedidos e ingreso estimado) a partir de los datos reales.
- Datos de ejemplo en la primera ejecución (3 por módulo) sin duplicarse después.
- Arquitectura simple y pensada para estudiantes: sin MVVM, sin DI y sin Shell. La lógica de cada pantalla está en su `.xaml.cs`.

## Credenciales de prueba

| Usuario | Contraseña |
|---------|-----------|
| `admin` | `Admin123` |

## Requisitos

- Windows 10/11 con **Visual Studio 2026** (o 2022 con .NET 10) y la carga de trabajo **Desarrollo de la interfaz de usuario multiplataforma con .NET (MAUI)**.
- SDK de .NET 10.
- Para Android: un emulador o dispositivo; para iOS/Mac Catalyst se necesita un Mac.

## Cómo ejecutar

1. Clona el repositorio o descarga el ZIP y abre `DropStock.csproj` (o la carpeta) en Visual Studio.
2. Espera a que se restauren los paquetes NuGet.
3. En la barra superior elige **Windows Machine** (o un emulador Android) y pulsa **F5**.

Desde la terminal:

```bash
dotnet workload install maui
dotnet restore
dotnet build -f net10.0-windows10.0.19041.0     # Windows
dotnet build -f net10.0-android                 # Android
dotnet run  -f net10.0-windows10.0.19041.0
```

## Estructura

```
DropStock/
├── DropStock.csproj
├── MauiProgram.cs
├── App.xaml / App.xaml.cs          (estilos y ventana inicial con CreateWindow)
├── Datos/BaseDatos.cs              (conexión SQLite y creación de tablas)
├── Modelos/                        (Usuario, ProductosModel, PedidosModel, ReservasModel, ResumenModel)
├── LoginPage / MainPage
├── ProductosPage / PedidosPage / ReservasPage / ResumenPage
├── Platforms/                      (Android, iOS, MacCatalyst, Windows)
├── Resources/                      (icono y pantalla de bienvenida)
└── docs/prompt-generado.md
```

## Pruebas manuales sugeridas

1. Login con credenciales incorrectas muestra un mensaje; con `admin` / `Admin123` entra y el botón atrás no vuelve al login.
2. La pantalla principal saluda al usuario y abre los cuatro módulos.
3. En cada módulo: agregar, editar, buscar y eliminar (confirmando y cancelando).
4. Dejar un campo obligatorio vacío o escribir letras en Precio/Stock/Cantidad muestra un mensaje claro.
5. Pedidos: elegir producto y cantidad, dejar el total vacío y guardar → se calcula precio × cantidad.
6. Resumen: "Generar corte automático" crea un corte con las cifras reales.
7. Cerrar la app y volver a abrirla: los datos siguen ahí y los de ejemplo no se duplican.
8. Cerrar sesión regresa al login.

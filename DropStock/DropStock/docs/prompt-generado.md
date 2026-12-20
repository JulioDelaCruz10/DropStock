# Rol
Actúa como desarrollador senior de .NET MAUI y docente. Genera una aplicación completa, sencilla y que compile sin errores.

# Aplicación
- **Nombre visible:** DropStock
- **Proyecto y namespace:** `DropStock`
- **Propósito:** Gestionar lanzamientos limitados (drops), controlar el inventario por talla o variante, registrar pedidos y calcular ingresos estimados con persistencia local.
- **Tecnología:** .NET 10 MAUI, C# y XAML
- **Plataformas:** Windows, Android, iOS, Mac Catalyst

# Requisitos

## 1. Arquitectura (obligatoria)
- Sin MVVM, sin capas, sin inyección de dependencias y sin Shell.
- La lógica de cada pantalla, incluido el CRUD, va en su archivo `.xaml.cs`.
- `Datos/BaseDatos.cs` solo abre la conexión y crea las tablas; las clases de `Modelos/` solo definen datos.

## 2. Login (`LoginPage`)
- Entry de usuario, Entry de contraseña (`IsPassword="True"`) y botón "Iniciar sesión".
- Validar contra la tabla `Usuario` de SQLite y mostrar un mensaje si las credenciales fallan.
- Al ingresar, reemplazar la página raíz de la ventana para que no se pueda volver al login con "atrás".

## 3. Pantalla principal (`MainPage`)
- Saludo al usuario autenticado, un botón por módulo y un botón "Cerrar sesión".

## 4. Módulos
Cada módulo debe permitir: Listar, Agregar, Editar, Eliminar (con confirmación), Buscar por texto.

### 4.1 Productos
- Página: `ProductosPage` · Modelo y tabla: `ProductosModel`
- Campos: `Id` (int, clave primaria autoincremental), Nombre (string), Categoria (string), Talla (string), Precio (decimal), Stock (int), Activo (bool)

### 4.2 Pedidos
- Página: `PedidosPage` · Modelo y tabla: `PedidosModel`
- Campos: `Id` (int, clave primaria autoincremental), Cliente (string), Producto (string), Cantidad (int), Total (decimal), Fecha (DateTime), Pagado (bool)

### 4.3 Reservas
- Página: `ReservasPage` · Modelo y tabla: `ReservasModel`
- Campos: `Id` (int, clave primaria autoincremental), Contacto (string), Producto (string), Unidades (int), Vence (DateTime), Confirmada (bool)

### 4.4 Resumen
- Página: `ResumenPage` · Modelo y tabla: `ResumenModel`
- Campos: `Id` (int, clave primaria autoincremental), UnidadesRestantes (int), PedidosTotal (int), IngresoEstimado (decimal), FechaCorte (DateTime)

## 5. Datos
- Paquete `sqlite-net-pcl` (y las dependencias de SQLitePCLRaw que requiera), en versiones estables sin avisos de vulnerabilidad.
- Usar `SQLiteAsyncConnection` con `async/await`.
- Ubicar la base en `FileSystem.AppDataDirectory`.
- Crear las tablas antes de la primera consulta.

## 6. Navegación e interfaz
- Definir la ventana inicial con `CreateWindow` en `App.xaml.cs` (no asignar `Application.MainPage`), usando `NavigationPage`.
- Abrir los módulos con `Navigation.PushAsync()`.
- Usar `CollectionView` (no `ListView` ni `TableView`) y `DisplayAlertAsync` (no `DisplayAlert`).
- Diseño limpio, legible en teléfono y escritorio, con estilos reutilizables.

## 7. Calidad
- Validar campos obligatorios y formatos numéricos antes de guardar, con mensajes claros para el usuario.
- Guardar las contraseñas con hash y sal (`Rfc2898DeriveBytes.Pbkdf2`), nunca en texto plano.
- En la primera ejecución, crear el usuario `admin` / `Admin123` y 3 registros de ejemplo por módulo, sin duplicarlos después.
- Comentar el código en español, explicando el porqué de cada bloque a estudiantes principiantes.
- Manejar con `try/catch` los errores de base de datos.
- Sin APIs obsoletas, sin `TODO` y sin fragmentos del tipo "el resto es igual".

# Archivos a entregar
- MauiProgram.cs
- App.xaml / App.xaml.cs
- Datos/BaseDatos.cs
- Modelos/Usuario.cs
- LoginPage.xaml / LoginPage.xaml.cs
- MainPage.xaml / MainPage.xaml.cs
- Modelos/ProductosModel.cs
- ProductosPage.xaml / ProductosPage.xaml.cs
- Modelos/PedidosModel.cs
- PedidosPage.xaml / PedidosPage.xaml.cs
- Modelos/ReservasModel.cs
- ReservasPage.xaml / ReservasPage.xaml.cs
- Modelos/ResumenModel.cs
- ResumenPage.xaml / ResumenPage.xaml.cs

# Formato de la respuesta
- Primero, los comandos para crear el proyecto e instalar los paquetes.
- Cada archivo completo, en su propio bloque de código y precedido por su ruta.
- Al final, cómo ejecutar en Visual Studio y una lista corta de pruebas manuales.

Entrega en etapas y espera a que yo escriba "continuar" entre una y otra:
1. Creación del proyecto, paquetes NuGet, modelos y base de datos.
2. App, Login y pantalla principal.
3. Un módulo por etapa.
4. Instrucciones de ejecución y lista de pruebas.

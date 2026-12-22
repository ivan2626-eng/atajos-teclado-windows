# atajos-teclado-windows

Aplicación de escritorio para Windows que permite abrir programas con atajos **Ctrl+Alt+A** hasta **Ctrl+Alt+Z**.

## Descargar

Cuando se publique una versión, el instalador estará disponible en **[Releases](https://github.com/ivan2626-eng/atajos-teclado-windows/releases/latest)**.

1. Ejecuta `AtajosTeclado-Setup.exe`.
2. Abre **Atajos Teclado** desde el menú Inicio.
3. Selecciona una letra y agrega la ruta de una aplicación `.exe`.
4. Pulsa **Guardar y activar**.

La aplicación permanece en la bandeja del sistema. Para cerrarla, usa el botón derecho del icono y selecciona **Salir**.

## Desarrollo

Requisitos: Windows 10/11 y .NET 8 SDK.

```powershell
dotnet restore AtajosTeclado.sln
dotnet run --project src/AtajosTeclado/AtajosTeclado.csproj
```

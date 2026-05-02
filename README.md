# TankTrayGame

Mini juego retro estilo LCD que vive en la bandeja del sistema (system tray) de Windows.

## Descripción

Un juego de esquivar obstáculos con estética pixel-art tipo Game Boy, pensado para controlarse con un mando **8BitDo** (o cualquier control que pueda mapear botones a teclas).

## Requisitos

- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Compilar y ejecutar

### Scripts incluidos (recomendado)

Desde la raíz del repositorio, ejecutar uno de los siguientes scripts. Usan rutas relativas y funcionan desde cualquier ubicación.

**PowerShell:**

```powershell
.\run.ps1
```

**CMD / Símbolo del sistema:**

```cmd
run.cmd
```

Ambos scripts compilan el proyecto y lanzan el `.exe` automáticamente.

### Manualmente desde consola

```powershell
# Desde la raíz del repo
dotnet build .\TankTrayGame
Start-Process .\TankTrayGame\bin\Debug\net10.0-windows\TankTrayGame.exe
```

### Desde Visual Studio

Abrir `GaimeINNBit.sln` y presionar **F5**.

## Controles

| Acción                     | Tecla / Botón             |
| -------------------------- | ------------------------- |
| Mover izquierda            | `F13` (botón A del mando) |
| Mover derecha              | `F14` (botón B del mando) |
| Abrir juego (sostener 3 s) | `F13` + `F14` simultáneo  |
| Reiniciar (en game over)   | `F13` + `F14` sostenido   |

> **Configurar 8BitDo:** mapear el botón A → `F13` y el botón B → `F14` en el software del mando. Esas teclas no existen en teclados convencionales, por lo que nunca interfieren con otras aplicaciones.

El ícono en la bandeja del sistema también permite abrir el juego y salir con clic derecho.

## Mecánica

- El jugador circula por **3 carriles** esquivando obstáculos.
- La velocidad aumenta progresivamente cada 5 obstáculos esquivados.
- Velocidad inicial: `4`, máxima: `18`.

## Estructura del proyecto

```
GaimeINNBit.sln
TankTrayGame/
├── Program.cs            # Punto de entrada
├── TrayAppContext.cs     # Lógica del system tray y hook de teclado global
├── GameForm.cs           # Formulario del juego (render + lógica)
├── GlobalKeyboardHook.cs # Hook de bajo nivel para capturar teclas globalmente
└── TankTrayGame.csproj
```

## Licencia

Uso personal / privado.

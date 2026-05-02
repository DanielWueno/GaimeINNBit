# Compila y lanza TankTrayGame desde cualquier ubicación
$projectDir = Join-Path $PSScriptRoot "TankTrayGame"
$exe = Join-Path $projectDir "bin\Debug\net10.0-windows\TankTrayGame.exe"

Write-Host "Compilando..." -ForegroundColor Cyan
dotnet build $projectDir

if ($LASTEXITCODE -eq 0) {
    Write-Host "Lanzando TankTrayGame..." -ForegroundColor Green
    Start-Process $exe
} else {
    Write-Host "Error en la compilacion. Revisa los mensajes anteriores." -ForegroundColor Red
}

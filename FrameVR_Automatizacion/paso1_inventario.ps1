# PASO 1 (solo lectura): descarga la configuración del Frame y la escena activa con todos sus objetos.
# No cambia nada en el Frame. Guarda los resultados en la carpeta "salida".
. (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "config.ps1")
$sal = $Salida
Write-Host "Leyendo Frame '$FrameRef'..."
$f = Llamar GET "frame/$FrameRef"
if ($f) { $f | ConvertTo-Json -Depth 30 | Set-Content (Join-Path $sal "frame.json") -Encoding UTF8; Write-Host "  frame.json OK" -ForegroundColor Green }
$e = Llamar GET "scene/$FrameRef"
if ($e) { $e | ConvertTo-Json -Depth 40 | Set-Content (Join-Path $sal "escena.json") -Encoding UTF8; Write-Host "  escena.json OK" -ForegroundColor Green }
else { Write-Host "  No se pudo leer la escena (requiere clave del DUEÑO del Frame)." -ForegroundColor Yellow }
$a = Llamar GET "admin/$FrameRef"; if ($a) { Write-Host "  Admins: $($a | ConvertTo-Json -Compress)" }
Write-Host "Listo. Avísale a Claude para que revise la carpeta 'salida'."

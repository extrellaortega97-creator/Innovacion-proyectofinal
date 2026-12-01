# PASO 2: crea 2 textos de prueba (AUTO_PRUEBA_A y AUTO_PRUEBA_B) para calibrar la posición en la Sala de Pitch.
# Solo crea objetos con prefijo AUTO_ ; no toca lo que hicieron tus compañeros. Se borran con paso2b_borrar_pruebas.ps1
. (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "config.ps1")
$sal = $Salida
# Dentro de la Sala de Pitch (Blender x=-80, y=-70, z=2.2) en dos convenciones posibles de ejes
$pruebas = @(
  @{ nombre = "AUTO_PRUEBA_A"; pos = @{ x = -80; y = 2.2; z = 70 } },
  @{ nombre = "AUTO_PRUEBA_B"; pos = @{ x = 80;  y = 2.2; z = 70 } }
)
$creados = @()
foreach ($p in $pruebas) {
  $cuerpo = @{ value = $p.nombre + " (prueba de posición)"; name = $p.nombre; position = $p.pos; rotation = @{ x = 0; y = 0; z = 0 }; scale = @{ x = 2; y = 2; z = 2 } }
  $r = Llamar POST "asset/$FrameRef/texts" $cuerpo
  if ($r -and $r.data.assetId) { Llamar PATCH "asset/$FrameRef/texts/$($r.data.assetId)" @{ value = $p.nombre; position = $p.pos; scale = @{ x = 3; y = 3; z = 3 } } | Out-Null }
  if ($r) { Write-Host "  Creado $($p.nombre): $($r | ConvertTo-Json -Compress -Depth 5)" -ForegroundColor Green; $creados += @{ nombre = $p.nombre; respuesta = $r } }
}
$creados | ConvertTo-Json -Depth 10 | Set-Content (Join-Path $sal "pruebas_creadas.json") -Encoding UTF8
Write-Host "Entra al Frame y busca los textos AUTO_PRUEBA_A / B cerca de la entrada de la Sala de Pitch. Dile a Claude cuál aparece ahí."

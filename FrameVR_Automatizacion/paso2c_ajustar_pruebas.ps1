# El POST de Frame crea el objeto vacío en (0,0,0); hay que completarlo con PATCH (texto, posición, escala).
. (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "config.ps1")
$lista = Get-Content (Join-Path $Carpeta "salida\pruebas_creadas.json") -Raw | ConvertFrom-Json
$pos = @{ "AUTO_PRUEBA_A" = @{ x = -78; y = 2.2; z = 70 }; "AUTO_PRUEBA_B" = @{ x = 78; y = 2.2; z = 70 } }
foreach ($o in @($lista)) {
  $id = $o.respuesta.data.assetId
  $cuerpo = @{ value = $o.nombre; position = $pos[$o.nombre]; rotation = @{ x = 0; y = 1.5708; z = 0 }; scale = @{ x = 4; y = 4; z = 4 } }
  $r = Llamar PATCH "asset/$FrameRef/texts/$id" $cuerpo
  if ($r) { Write-Host "  $($o.nombre): $($r | ConvertTo-Json -Compress -Depth 6)" -ForegroundColor Green }
  $l = Llamar GET "asset/$FrameRef/texts/$id"
  if ($l) { Write-Host "  leído: $($l | ConvertTo-Json -Compress -Depth 6)" }
}
Write-Host "Busca los textos AUTO_PRUEBA_A / B (grandes) cerca de la entrada de la Sala de Pitch."

# Borra SOLO los textos de prueba que creó paso2 (lee salida\pruebas_creadas.json). No toca objetos de otras personas.
. (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "config.ps1")
$arch = Join-Path $Carpeta "salida\pruebas_creadas.json"
if (-not (Test-Path $arch)) { Write-Host "No hay pruebas registradas."; exit }
$lista = Get-Content $arch -Raw | ConvertFrom-Json
foreach ($o in @($lista)) {
  $r = $o.respuesta; $id = $null
  foreach ($c in @($r.id, $r.assetId, $r.data.id, $r.data.assetId, $r.data.docId)) { if ($c) { $id = $c; break } }
  if (-not $id) { Write-Host "  No encontré el ID de $($o.nombre); bórralo a mano en Frame." -ForegroundColor Yellow; continue }
  if ($o.nombre -like "AUTO_PRUEBA*") { Llamar DELETE "asset/$FrameRef/texts/$id" | Out-Null; Write-Host "  Borrado $($o.nombre) ($id)" -ForegroundColor Green }
}

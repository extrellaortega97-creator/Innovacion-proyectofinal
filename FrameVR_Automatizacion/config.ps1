# Configuración común (no pongas la clave aquí: va en clave_api.txt)
# PROTECCIONES (para no tocar lo que pusieron los compañeros):
#  1) Nunca se usa "Write Active Scene" (PUT scene), que reemplazaría la escena completa.
#  2) Solo se pueden modificar o borrar objetos creados por estos scripts (registrados en salida\registro_auto.json, nombre AUTO_...).
#  3) Solo se pueden crear objetos dentro de la Sala de Pitch.
#  4) No se cambian ajustes del Frame, miembros ni admins.
$FrameRef = "tecsuriafinal"
$Base     = "https://api.framevr.io/automate/v1"
$Carpeta  = Split-Path -Parent $MyInvocation.MyCommand.Path
$Salida   = Join-Path $Carpeta "salida"; New-Item -ItemType Directory -Force $Salida | Out-Null
$ArchReg  = Join-Path $Salida "registro_auto.json"
$ArchClave = Join-Path $Carpeta "clave_api.txt"
if (-not (Test-Path $ArchClave)) { Write-Host "Falta clave_api.txt" -ForegroundColor Red; exit 1 }
$Clave = (Get-Content $ArchClave -Raw).Trim()
$Cab = @{ Authorization = "Bearer $Clave"; "Content-Type" = "application/json" }

# Sala de Pitch en coordenadas de Blender: x -127..-75, y -108..-41. En Frame (y arriba) puede ser (x, z=-y) o (-x, z=-y): se aceptan ambas hasta calibrar.
function EnSalaPitch($p) {
    if ($p -eq $null) { return $false }
    $zOk = ($p.z -ge 41) -and ($p.z -le 108)
    $xOk = (($p.x -ge -127) -and ($p.x -le -75)) -or (($p.x -ge 75) -and ($p.x -le 127))
    return ($zOk -and $xOk -and $p.y -ge -1 -and $p.y -le 12)
}
function Registro() { if (Test-Path $ArchReg) { $d = Get-Content $ArchReg -Raw | ConvertFrom-Json; return @($d | ForEach-Object { if ($_.value) { $_.value } else { $_ } }) } else { return @() } }
function Registrar($tipo, $id, $nombre) { $l = New-Object System.Collections.ArrayList; foreach ($x in (Registro)) { [void]$l.Add($x) }; [void]$l.Add([pscustomobject]@{ tipo = $tipo; id = $id; nombre = $nombre; fecha = (Get-Date).ToString("s") }); ConvertTo-Json -InputObject $l.ToArray() -Depth 5 | Set-Content $ArchReg -Encoding UTF8 }
function EsNuestro($id) { return [bool](Registro | Where-Object { $_.id -eq $id }) }

function Llamar($metodo, $ruta, $cuerpo = $null) {
    # --- protecciones
    if ($ruta -like "scene/*" -and $metodo -ne "GET") { Write-Host "BLOQUEADO: no se escribe la escena completa." -ForegroundColor Red; return $null }
    if (($ruta -like "frame/*" -or $ruta -like "member/*" -or $ruta -like "admin/*") -and $metodo -ne "GET") { Write-Host "BLOQUEADO: no se cambian ajustes/miembros del Frame." -ForegroundColor Red; return $null }
    if ($ruta -like "asset/*") {
        $partes = $ruta.Split("/")
        if (($metodo -eq "PATCH" -or $metodo -eq "DELETE") -and -not (EsNuestro $partes[-1])) { Write-Host "BLOQUEADO: el objetivo $($partes[-1]) no fue creado por estos scripts." -ForegroundColor Red; return $null }
        if ($metodo -eq "POST") {
            if (-not ("$($cuerpo.name)".StartsWith("AUTO_"))) { Write-Host "BLOQUEADO: los objetos nuevos deben llamarse AUTO_..." -ForegroundColor Red; return $null }
            if (-not (EnSalaPitch $cuerpo.position)) { Write-Host "BLOQUEADO: $($cuerpo.name) está fuera de la Sala de Pitch." -ForegroundColor Red; return $null }
        }
        if ($metodo -eq "PATCH" -and $cuerpo.position -ne $null -and -not (EnSalaPitch $cuerpo.position)) { Write-Host "BLOQUEADO: no se mueve nada fuera de la Sala de Pitch." -ForegroundColor Red; return $null }
    }
    $url = "$Base/$ruta"
    try {
        if ($cuerpo -ne $null) { $json = $cuerpo | ConvertTo-Json -Depth 20; $r = Invoke-RestMethod -Method $metodo -Uri $url -Headers $Cab -Body ([Text.Encoding]::UTF8.GetBytes($json)) }
        else { $r = Invoke-RestMethod -Method $metodo -Uri $url -Headers $Cab }
        if ($metodo -eq "POST" -and $ruta -like "asset/*") {
            $id = $r.data.assetId; if (-not $id) { $id = $r.id }; if (-not $id) { $id = $r.assetId }; if (-not $id) { $id = $r.key }
            Registrar $ruta.Split("/")[2] $id $cuerpo.name
        }
        return $r
    } catch {
        $code = $_.Exception.Response.StatusCode.value__
        Write-Host "  $metodo $ruta -> ERROR $code : $($_.ErrorDetails.Message)" -ForegroundColor Yellow
        return $null
    }
}

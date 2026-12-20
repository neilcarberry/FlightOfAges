<#
  Generates the game's textures with Qwen-Image via Atomic Chat's bundled sd-cli.
  Usage:  .\generate_art.ps1                 # only generates missing textures
          .\generate_art.ps1 -Force          # regenerate everything
          .\generate_art.ps1 -Only e0_skin   # regenerate one (or a prefix like e0_)
          .\generate_art.ps1 -Only e0_skin -PostOnly   # re-run just the post-process on the existing PNG
  Manifest fields per texture: id, prompt, style (optional override), mirror (true = crop border + mirror-tile, for flat surfaces),
seed, crop ([x0, x1] = keep that column band, stretched to full width).
  Results land in Assets/Resources/Art (loaded by ModelBuilder via Resources).
#>
param([switch]$Force, [switch]$PostOnly, [string]$Only = "", [int]$Size = 768, [int]$Seed = 7)
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$d = "$env:APPDATA\Atomic Chat\data\diffusion"
$sd = (Get-ChildItem "$d\backends" -Recurse -Filter sd-cli.exe | Select -First 1).FullName
$manifest = Get-Content "$PSScriptRoot\art_manifest.json" -Raw | ConvertFrom-Json
$out = "$root\Assets\Resources\Art"; New-Item -ItemType Directory -Force $out | Out-Null
$raw = "$PSScriptRoot\raw"; New-Item -ItemType Directory -Force $raw | Out-Null   # untouched generator output

function Mirror-Tile($src, $dst) {
    $img = [System.Drawing.Image]::FromFile($src); $w = $img.Width; $m = [int]($w * 0.14); $c = $w - 2 * $m
    $crop = New-Object System.Drawing.Bitmap $c, $c
    $g = [System.Drawing.Graphics]::FromImage($crop); $g.DrawImage($img, (New-Object System.Drawing.Rectangle 0,0,$c,$c), $m, $m, $c, $c, [System.Drawing.GraphicsUnit]::Pixel); $g.Dispose(); $img.Dispose()
    $res = New-Object System.Drawing.Bitmap ($c*2), ($c*2); $g = [System.Drawing.Graphics]::FromImage($res)
    $g.DrawImage($crop, 0, 0, $c, $c)
    $f = $crop.Clone(); $f.RotateFlip([System.Drawing.RotateFlipType]::RotateNoneFlipX); $g.DrawImage($f, $c, 0, $c, $c)
    $f = $crop.Clone(); $f.RotateFlip([System.Drawing.RotateFlipType]::RotateNoneFlipY); $g.DrawImage($f, 0, $c, $c, $c)
    $f = $crop.Clone(); $f.RotateFlip([System.Drawing.RotateFlipType]::RotateNoneFlipXY); $g.DrawImage($f, $c, $c, $c, $c)
    $g.Dispose(); $crop.Dispose()
    $final = New-Object System.Drawing.Bitmap $w, $w; $g = [System.Drawing.Graphics]::FromImage($final)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic; $g.DrawImage($res, 0, 0, $w, $w); $g.Dispose(); $res.Dispose()
    $final.Save($dst, [System.Drawing.Imaging.ImageFormat]::Png); $final.Dispose()
}

# crop = [x0, x1] in pixels: keep that column band and stretch it to the full width (a single feather whose vane
# should span the texture edge to edge, shaft in the middle).
function Crop-Band($src, $dst, $x0, $x1) {
    $img = [System.Drawing.Image]::FromFile($src); $w = $img.Width; $h = $img.Height
    $final = New-Object System.Drawing.Bitmap $w, $h; $g = [System.Drawing.Graphics]::FromImage($final)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.DrawImage($img, (New-Object System.Drawing.Rectangle 0,0,$w,$h), $x0, 0, ($x1 - $x0), $h, [System.Drawing.GraphicsUnit]::Pixel)
    $g.Dispose(); $img.Dispose(); $final.Save($dst, [System.Drawing.Imaging.ImageFormat]::Png); $final.Dispose()
}

foreach ($t in $manifest.textures) {
    if ($Only -and -not $t.id.StartsWith($Only)) { continue }
    $file = "$out\$($t.id).png"; $rawFile = "$raw\$($t.id).png"
    if (-not $PostOnly) {
        if ((Test-Path $file) -and -not $Force -and -not $Only) { Write-Host "skip $($t.id)"; continue }
        Write-Host "generating $($t.id) ..."
        $style = if ($t.style) { $t.style } else { $manifest.style }
        $tseed = if ($t.seed) { [int]$t.seed } else { $Seed }
        & $sd --diffusion-model "$d\models\qwen-image\qwen-image-Q8_0.gguf" `
              --vae "$d\models\shared\unsloth--Qwen-Image-ComfyUI\qwen_image_vae.safetensors" `
              --llm "$d\models\shared\unsloth--Qwen2.5-VL-7B-Instruct-GGUF\Qwen2.5-VL-7B-Instruct-Q4_K_M.gguf" `
              -p ($style + $t.prompt) --cfg-scale 2.5 --sampling-method euler --steps 20 `
              -W $Size -H $Size --circular -s $tseed --diffusion-fa -o $rawFile 2>&1 | Select-String "error"
    }
    if (-not (Test-Path $rawFile)) { if (Test-Path $file) { Copy-Item $file $rawFile } else { continue } }
    if ($t.mirror) { Write-Host "mirror-tiling $($t.id)"; Mirror-Tile $rawFile $file }
    elseif ($t.crop) { Write-Host "cropping $($t.id)"; Crop-Band $rawFile $file $t.crop[0] $t.crop[1] }
    else { Copy-Item $rawFile $file -Force }
}

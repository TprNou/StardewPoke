param(
  [Parameter(Mandatory = $true)]
  [string] $SourceDir,
  [string] $DestDir = $null,
  [switch] $Overwrite
)

$ErrorActionPreference = 'Stop'

if (!(Test-Path -Path $SourceDir -PathType Container)) {
  throw "SourceDir not found: $SourceDir"
}

if ($Overwrite.IsPresent) {
  $DestDir = $SourceDir
} elseif (-not $DestDir) {
  $DestDir = Join-Path $SourceDir '_reordered'
}

if (!(Test-Path -Path $DestDir -PathType Container)) {
  New-Item -ItemType Directory -Path $DestDir | Out-Null
}

Add-Type -AssemblyName System.Drawing
try {
  Add-Type -AssemblyName System.Drawing
} catch {
  try {
    Add-Type -AssemblyName System.Drawing.Common
  } catch {
  }
}

$files = Get-ChildItem -Path $SourceDir -Recurse -File | Where-Object { $_.Extension -ieq '.png' }
foreach ($f in $files) {
  $relDir = ($f.DirectoryName.Substring($SourceDir.Length)).TrimStart('\')
  if ($Overwrite.IsPresent) {
    $outPath = $f.FullName
  } else {
    $outDir = if ($relDir) { Join-Path $DestDir $relDir } else { $DestDir }
    $outPath = Join-Path $outDir $f.Name
  }
  Write-Host "Reorder rows $($f.FullName) -> $outPath"
  $bmp = $null
  $dest = $null
  $bmp = [System.Drawing.Bitmap]::FromFile($f.FullName)
  $w = $bmp.Width
  $h = $bmp.Height
  $rowH = [Math]::Floor($h / 4)
  if ($h % 4 -ne 0 -or $rowH -le 0) {
    Write-Host "Skip (height not divisible by 4): $($f.FullName)"
    $bmp.Dispose()
    continue
  }
  $dest = New-Object System.Drawing.Bitmap $w, $h
  $g = [System.Drawing.Graphics]::FromImage($dest)
  $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
  $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
  $g.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
  $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighSpeed
  $src0 = New-Object System.Drawing.Rectangle 0, 0, $w, $rowH
  $src1 = New-Object System.Drawing.Rectangle 0, $rowH, $w, $rowH
  $src2 = New-Object System.Drawing.Rectangle 0, $rowH * 2, $w, $rowH
  $src3 = New-Object System.Drawing.Rectangle 0, $rowH * 3, $w, $rowH
  $dst0 = New-Object System.Drawing.Rectangle 0, 0, $w, $rowH
  $dst2 = New-Object System.Drawing.Rectangle 0, $rowH, $w, $rowH
  $dst3 = New-Object System.Drawing.Rectangle 0, $rowH * 2, $w, $rowH
  $dst1 = New-Object System.Drawing.Rectangle 0, $rowH * 3, $w, $rowH
  $g.DrawImage($bmp, $dst0, $src0, [System.Drawing.GraphicsUnit]::Pixel)
  $g.DrawImage($bmp, $dst2, $src2, [System.Drawing.GraphicsUnit]::Pixel)
  $g.DrawImage($bmp, $dst3, $src3, [System.Drawing.GraphicsUnit]::Pixel)
  $g.DrawImage($bmp, $dst1, $src1, [System.Drawing.GraphicsUnit]::Pixel)
  $g.Dispose()
  if ($Overwrite.IsPresent) {
    $bmp.Dispose()
    $bmp = $null
  }
  $OutputDir = Split-Path -Path $outPath -Parent
  if (-not (Test-Path $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir | Out-Null
  }
  $dest.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
  $dest.Dispose()
  if ($bmp) {
    $bmp.Dispose()
  }
}

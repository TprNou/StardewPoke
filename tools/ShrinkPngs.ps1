param(
  [Parameter(Mandatory = $true)]
  [string] $SourceDir,
  [string] $DestDir = $null,
  [switch] $Overwrite,
  [switch] $NoShrink,
  [switch] $ReorderRows
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (!(Test-Path -Path $SourceDir -PathType Container)) {
  throw "SourceDir not found: $SourceDir"
}

if ($Overwrite.IsPresent) {
  $DestDir = $SourceDir
} elseif (-not $DestDir) {
  $DestDir = Join-Path $SourceDir '_shrunk'
}

if (!(Test-Path -Path $DestDir -PathType Container)) {
  New-Item -ItemType Directory -Path $DestDir | Out-Null
}

Add-Type -AssemblyName System.Drawing

function Shrink-Png {
  param(
    [Parameter(Mandatory = $true)][string] $InputPath,
    [Parameter(Mandatory = $true)][string] $OutputPath
  )
  $bmp = $null
  $dest = $null
  try {
    $bmp = [System.Drawing.Bitmap]::FromFile($InputPath)
    $newW = if ($NoShrink.IsPresent) { $bmp.Width } else { [Math]::Max(1, [Math]::Floor($bmp.Width / 2)) }
    $newH = if ($NoShrink.IsPresent) { $bmp.Height } else { [Math]::Max(1, [Math]::Floor($bmp.Height / 2)) }

    $dest = New-Object System.Drawing.Bitmap $newW, $newH
    $g = [System.Drawing.Graphics]::FromImage($dest)
    try {
      $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
      $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
      $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
      $g.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
      $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighSpeed
      if ($ReorderRows.IsPresent -and ($bmp.Height % 4 -eq 0)) {
        $rowH = [Math]::Floor($bmp.Height / 4)
        $src0 = New-Object System.Drawing.Rectangle 0, 0, $bmp.Width, $rowH
        $src1 = New-Object System.Drawing.Rectangle 0, $rowH, $bmp.Width, $rowH
        $src2 = New-Object System.Drawing.Rectangle 0, $rowH * 2, $bmp.Width, $rowH
        $src3 = New-Object System.Drawing.Rectangle 0, $rowH * 3, $bmp.Width, $rowH
        $dstRowH = [Math]::Floor($newH / 4)
        $dst0 = New-Object System.Drawing.Rectangle 0, 0, $newW, $dstRowH
        $dst2 = New-Object System.Drawing.Rectangle 0, $dstRowH, $newW, $dstRowH
        $dst3 = New-Object System.Drawing.Rectangle 0, $dstRowH * 2, $newW, $dstRowH
        $dst1 = New-Object System.Drawing.Rectangle 0, $dstRowH * 3, $newW, $dstRowH
        $g.DrawImage($bmp, $dst0, $src0, [System.Drawing.GraphicsUnit]::Pixel)
        $g.DrawImage($bmp, $dst2, $src2, [System.Drawing.GraphicsUnit]::Pixel)
        $g.DrawImage($bmp, $dst3, $src3, [System.Drawing.GraphicsUnit]::Pixel)
        $g.DrawImage($bmp, $dst1, $src1, [System.Drawing.GraphicsUnit]::Pixel)
      } else {
        $srcRect = New-Object System.Drawing.Rectangle 0, 0, $bmp.Width, $bmp.Height
        $dstRect = New-Object System.Drawing.Rectangle 0, 0, $newW, $newH
        $g.DrawImage($bmp, $dstRect, $srcRect, [System.Drawing.GraphicsUnit]::Pixel)
      }
    } finally {
      $g.Dispose()
    }
    if ($Overwrite.IsPresent) {
      $bmp.Dispose()
      $bmp = $null
    }
    $OutputDir = Split-Path -Path $OutputPath -Parent
    if (-not (Test-Path $OutputDir)) {
      New-Item -ItemType Directory -Path $OutputDir | Out-Null
    }
    $dest.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
  } finally {
    if ($bmp) { $bmp.Dispose() }
    if ($dest) { $dest.Dispose() }
  }
}

Get-ChildItem -Path $SourceDir -Recurse -File -Filter *.png | ForEach-Object {
  $rel = Resolve-Path $_.FullName -Relative
  if ($Overwrite.IsPresent) {
    $outPath = $_.FullName
  } else {
    $sub = Split-Path -Path $rel
    $outDir = if ($sub) { Join-Path $DestDir $sub } else { $DestDir }
    $outPath = Join-Path $outDir $_.Name
  }
  Write-Host "Shrinking $($_.FullName) -> $outPath"
  Shrink-Png -InputPath $_.FullName -OutputPath $outPath
}

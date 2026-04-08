param(
    [Parameter(Mandatory = $true)]
    [string]$MusicRoot,

    [Parameter(Mandatory = $true)]
    [string]$OutputRoot
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $MusicRoot -PathType Container)) {
    exit 0
}

New-Item -ItemType Directory -Path $OutputRoot -Force | Out-Null

$encodedExtension = '.rbgm'
$magic = [System.Text.Encoding]::ASCII.GetBytes('RBGM')
[byte]$version = 1
[byte[]]$xorKey = @(0x52, 0x42, 0x46, 0x49, 0x2D, 0x4D, 0x55, 0x53, 0x49, 0x43, 0x2D, 0x4B, 0x45, 0x59)
$plainExtensions = @('.ogg')

function Encode-Bytes {
    param([byte[]]$InputBytes)

    $output = New-Object byte[] ($magic.Length + 1 + $InputBytes.Length)
    [System.Array]::Copy($magic, 0, $output, 0, $magic.Length)
    $output[$magic.Length] = $version

    for ($i = 0; $i -lt $InputBytes.Length; $i++) {
        $output[$magic.Length + 1 + $i] = $InputBytes[$i] -bxor $xorKey[$i % $xorKey.Length]
    }

    return $output
}

$musicRootFull = [System.IO.Path]::GetFullPath($MusicRoot)
$outputRootFull = [System.IO.Path]::GetFullPath($OutputRoot)

function Get-RelativePathCompat {
    param(
        [Parameter(Mandatory = $true)]
        [string]$BasePath,

        [Parameter(Mandatory = $true)]
        [string]$TargetPath
    )

    $baseFull = [System.IO.Path]::GetFullPath($BasePath)
    $targetFull = [System.IO.Path]::GetFullPath($TargetPath)

    $separator = [System.IO.Path]::DirectorySeparatorChar.ToString()
    if (-not $baseFull.EndsWith($separator, [System.StringComparison]::Ordinal)) {
        $baseFull += $separator
    }

    if ($targetFull.StartsWith($baseFull, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $targetFull.Substring($baseFull.Length)
    }

    $baseUri = New-Object System.Uri($baseFull)
    $targetUri = New-Object System.Uri($targetFull)
    $relativeUri = $baseUri.MakeRelativeUri($targetUri)
    return [System.Uri]::UnescapeDataString($relativeUri.ToString()).Replace('/', [System.IO.Path]::DirectorySeparatorChar)
}

$sourceFiles = Get-ChildItem -LiteralPath $musicRootFull -File -Recurse |
    Where-Object { $plainExtensions -contains $_.Extension.ToLowerInvariant() }

foreach ($sourceFile in $sourceFiles) {
    $relativePath = Get-RelativePathCompat -BasePath $musicRootFull -TargetPath $sourceFile.FullName
    $encodedRelativePath = "$relativePath$encodedExtension"
    $encodedPath = Join-Path $outputRootFull $encodedRelativePath
    $encodedDirectory = Split-Path -Parent $encodedPath
    if (-not [string]::IsNullOrWhiteSpace($encodedDirectory)) {
        New-Item -ItemType Directory -Path $encodedDirectory -Force | Out-Null
    }


    $needsRefresh = -not (Test-Path -LiteralPath $encodedPath -PathType Leaf) -or ((Get-Item -LiteralPath $encodedPath).LastWriteTimeUtc -lt $sourceFile.LastWriteTimeUtc)
    if (-not $needsRefresh) {
        continue
    }

    $encodedBytes = Encode-Bytes ([System.IO.File]::ReadAllBytes($sourceFile.FullName))
    [System.IO.File]::WriteAllBytes($encodedPath, $encodedBytes)
    [System.IO.File]::SetLastWriteTimeUtc($encodedPath, $sourceFile.LastWriteTimeUtc)
}


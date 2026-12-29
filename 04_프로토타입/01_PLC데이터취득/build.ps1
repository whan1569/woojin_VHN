param(
    [string]$PviDll,
    [ValidateSet("x86","x64")] [string]$Platform = "x86",
    [switch]$MockOnly
)
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$dir = Join-Path $root "bin"
New-Item -Path $dir -ItemType Directory -Force | Out-Null
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
if (!(Test-Path -LiteralPath $csc)) {
    throw ".NET Framework C# compiler not found. Use an approved Windows development environment."
}
$exe = Join-Path $dir "VhnReader.exe"
$arguments = @("/nologo", "/target:exe", "/platform:$Platform", "/out:$exe", (Join-Path $root "Program.cs"))
if (!$MockOnly) {
    if (!$PviDll -or !(Test-Path -LiteralPath $PviDll -PathType Leaf)) {
        throw "Specify the installed BR.AN.PviServices.dll with -PviDll."
    }
    $full = (Resolve-Path -LiteralPath $PviDll).Path
    if ([IO.Path]::GetFileName($full) -ne "BR.AN.PviServices.dll") {
        throw "Expected BR.AN.PviServices.dll."
    }
    $arguments += @("/define:PVI", "/reference:$full", "/reference:System.Windows.Forms.dll", (Join-Path $root "PviProbe.cs"))
}
& $csc @arguments
if ($LASTEXITCODE -ne 0) { throw "Compilation failed ($LASTEXITCODE)." }
if (!$MockOnly) {
    Copy-Item -LiteralPath $full -Destination $dir -Force
    # Store only the local installation directory for resolving installed dependencies.
    [IO.File]::WriteAllText((Join-Path $dir "sdk.local"), [IO.Path]::GetDirectoryName($full))
}
Write-Host "Built $exe (MockOnly=$MockOnly, Platform=$Platform)"

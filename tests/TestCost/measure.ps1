# Measures what tests/Salon.Engine.Tests costs in one or two checkouts and adds one summary to evidence.md.
# Run by hand in a PowerShell opened as administrator. Kept to ASCII, as Windows PowerShell 5.1 reads it so.
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Label,
    [Parameter(Mandatory)][ValidateCount(1, 2)][string[]]$Tree,
    [Parameter(Mandatory)][string]$Record
)

$ErrorActionPreference = 'Stop'

$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
if (-not ([Security.Principal.WindowsPrincipal]$identity).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run this in a PowerShell opened as administrator: the profile needs it.'
}

function Invoke-Checked([string]$Name, [string[]]$Arguments) {
    & $Name @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Exit $LASTEXITCODE from: $Name $($Arguments -join ' ')" }
}

function Invoke-In([string]$Folder, [scriptblock]$Script) {
    Push-Location -LiteralPath $Folder
    try { & $Script } finally { Pop-Location }
}

function Get-Drive([string]$Path) {
    $letter = $Path.Substring(0, 2)
    "$letter ($((New-Object IO.DriveInfo $letter).DriveFormat))"
}

# Everything relative is resolved here, before any folder changes.
$Record = (Resolve-Path -LiteralPath $Record).ProviderPath
$date = Get-Date -Format 'yyyy-MM-dd'

# Read before anything is written: the record may be a file of a measured checkout.
$number = 0
$checkouts = @(foreach ($one in $Tree) {
    $folder = (Resolve-Path -LiteralPath $one).ProviderPath
    $config = [IO.File]::ReadAllText((Join-Path $folder 'docs\salon\salon.json')) | ConvertFrom-Json
    if ($config.checks.test.run -notmatch '--filter "([^"]*)"') { throw 'The test check of docs/salon/salon.json has no quoted filter.' }
    $filter = $Matches[1]
    $number++
    [pscustomobject]@{
        Number   = $number
        Folder   = $folder
        Filter   = $filter
        Commit   = Invoke-Checked git @('-C', $folder, 'rev-parse', 'HEAD')
        Changed  = @(Invoke-Checked git @('-C', $folder, 'status', '--porcelain'))
        Measured = New-Object Collections.Generic.List[string]
    }
})

$processors = @(Get-CimInstance Win32_Processor)
$machine = '{0}, {1} cores and {2} logical processors, {3:N1} GB of memory' -f $processors[0].Name.Trim(),
    ($processors | Measure-Object NumberOfCores -Sum).Sum,
    ($processors | Measure-Object NumberOfLogicalProcessors -Sum).Sum,
    ((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB)
try { $protection = if ((Get-MpComputerStatus).RealTimeProtectionEnabled) { 'on' } else { 'off' } }
catch { $protection = 'not known' }

$temporary = [IO.Path]::GetTempPath()
$name = "$Label-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
$kept = Join-Path $temporary "salon-test-cost\$name"
$symbols = Join-Path $temporary 'salon-test-cost\symbols'
New-Item -ItemType Directory -Force -Path $kept, $symbols | Out-Null

# Built from this folder: the script's own checkout need not be one of those measured, nor built.
$output = Join-Path $kept 'program'
Invoke-In $PSScriptRoot { Invoke-Checked dotnet @('build', 'TestCost.csproj', '-c', 'Release', '-o', $output) }
$program = Join-Path $output 'TestCost.dll'

foreach ($checkout in $checkouts) {
    Invoke-In $checkout.Folder { Invoke-Checked dotnet @('build', '-m:6') }
}

foreach ($turn in 1..3) {
    foreach ($checkout in $checkouts) {
        $command = "dotnet test tests/Salon.Engine.Tests --no-build --filter ""$($checkout.Filter)"""
        $line = Invoke-In $checkout.Folder { & (Join-Path $PSScriptRoot 'job.ps1') -Command $command }
        Write-Host $line
        if ($line -notmatch '^MEASURED exit 0;') { throw "The command failed: $command`n$line" }
        $checkout.Measured.Add($line)
    }
}

$hidden = @()
foreach ($checkout in $checkouts) { $hidden += '--hide', $checkout.Folder }

$results = @()
foreach ($checkout in $checkouts) {
    $trx = "checkout$($checkout.Number).trx"
    Invoke-In $checkout.Folder {
        Invoke-Checked dotnet @('test', 'tests/Salon.Engine.Tests', '--no-build', '--filter', $checkout.Filter,
            '--logger', "trx;LogFileName=$trx", '--results-directory', $kept,
            '--', 'xUnit.ParallelizeTestCollections=false', 'xUnit.MaxParallelThreads=1')
    }
    $results += Join-Path $kept $trx
}
$testsFile = Join-Path $kept 'tests.md'
Invoke-Checked dotnet (@($program, 'tests', '--out', $testsFile) + $hidden + $results)

foreach ($checkout in $checkouts) {
    $n = $checkout.Number
    Invoke-Checked dotnet (@($program, 'profile', '--tree', $checkout.Folder, '--filter', $checkout.Filter,
        '--etl', (Join-Path $kept "checkout$n.etl"), '--symbols', $symbols, '--out', (Join-Path $kept "profile$n.md")) + $hidden)
}

# The summary. Markdown's backticks stay in single quotes, where PowerShell leaves them.
$fence = '```'
$lines = @(
    "### Run $Label, $date",
    '',
    ('Taken by `tests/TestCost/measure.ps1`. The machine: ' + $machine + '. The temporary folder was on ' + (Get-Drive $temporary) +
        ". Microsoft Defender's real-time protection: $protection. The traces and TRX files are in " + '`salon-test-cost\' + $name + '` under the temporary folder.'),
    ''
)
foreach ($checkout in $checkouts) {
    $changed = if ($checkout.Changed.Count) { @('changed files at the start:', '', $fence) + $checkout.Changed + $fence } else { @('no changed files at the start.') }
    $lines += "Checkout $($checkout.Number): commit " + '`' + $checkout.Commit + '`, on drive ' + (Get-Drive $checkout.Folder) + ', with'
    $lines += $changed
    $lines += ''
    $lines += @($fence) + $checkout.Measured + @($fence, '')
}
$lines += [IO.File]::ReadAllText($testsFile).TrimEnd()
foreach ($checkout in $checkouts) {
    $which = if ($checkouts.Count -gt 1) { ", checkout $($checkout.Number)" } else { '' }
    $lines += '', "#### Profile$which", ''
    $lines += [IO.File]::ReadAllText((Join-Path $kept "profile$($checkout.Number).md")).TrimEnd()
}

# Added at the end of this plan's section, keeping the file's byte order mark and line ends as they are.
$bytes = [IO.File]::ReadAllBytes($Record)
$mark = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
$text = [IO.File]::ReadAllText($Record)
$end = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
$summary = (($lines -join "`n") -replace "`r`n", "`n") -replace "`n", $end

$title = '## Figures taken for SAL-PL-117'
$heading = [regex]::Match($text, "(?m)^$title\r?$")
if (-not $heading.Success) {
    $text = $text.TrimEnd() + $end + $end + $title + $end + $end + $summary + $end
}
else {
    $next = ([regex]'(?m)^## ').Match($text, $heading.Index + $heading.Length)
    $at = if ($next.Success) { $next.Index } else { $text.Length }
    $after = if ($next.Success) { $end + $text.Substring($at) } else { '' }
    $text = $text.Substring(0, $at).TrimEnd() + $end + $end + $summary + $end + $after
}
[IO.File]::WriteAllText($Record, $text, (New-Object Text.UTF8Encoding($mark)))

Write-Host "Added run $Label to $Record. Traces and TRX files: $kept"

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$sources = @('src/Store.cs', 'src/LunarDates.cs', 'src/OccasionDates.cs', 'tests/OccasionDatesTests.cs') |
    ForEach-Object { Join-Path $root $_ }
Add-Type -Path $sources -ReferencedAssemblies System.Core,System.Xml,System.Runtime.Serialization
[Zhaoxi.OccasionDatesTests]::Run()
Write-Output 'Occasion date tests passed.'

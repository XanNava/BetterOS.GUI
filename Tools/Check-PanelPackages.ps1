# Do the panel packages build, and do their tests pass? - without touching anything the running GUI or Shells use.
#
# Panels\<Name>\Commands and \Gui (and the framework in BetterOS.Panels.Commands) are copied, with the Contracts and the
# panel interface they refer to (no obj / bin), to a scratch folder laid out like the real one, and built there at idle
# priority with no build server left behind. Nothing in the real tree is written, so the GUI's hot builds and the Shells'
# own builds are never in the way.
#
#   .\Tools\Check-PanelPackages.ps1            # builds, then runs the tests (exit code 1 on any failure)
param(
	[string]$Scratch = (Join-Path $env:TEMP 'betteros-panel-packages-check')
)

$ErrorActionPreference = 'Stop'
$gui = Split-Path -Parent $PSScriptRoot
$main = Join-Path (Split-Path -Parent $gui) 'BetterOS'
$mirror = Join-Path $Scratch 'mirror'
$out = Join-Path $Scratch 'out'

(Get-Process -Id $PID).PriorityClass = 'Idle'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:MSBUILDDISABLENODEREUSE = '1'

function Copy-Tree($from, $to) {
	robocopy $from $to /MIR /XD obj bin .vs /NFL /NDL /NJH /NJS /NP | Out-Null

	if ($LASTEXITCODE -ge 8) {
		throw "robocopy of $from failed ($LASTEXITCODE)"
	}
}

if (Test-Path $out) {
	Remove-Item $out -Recurse -Force
}

Copy-Tree (Join-Path $main 'Platform\Contracts') (Join-Path $mirror 'BetterOS\Platform\Contracts')
Copy-Tree (Join-Path $gui 'BetterOS.Panels.Commands') (Join-Path $mirror 'BetterOS.GUI\BetterOS.Panels.Commands')
Copy-Tree (Join-Path $gui 'BetterOS.Gui.Abstractions') (Join-Path $mirror 'BetterOS.GUI\BetterOS.Gui.Abstractions')
Copy-Tree (Join-Path $gui 'Panels') (Join-Path $mirror 'BetterOS.GUI\Panels')

foreach ($file in 'Directory.Build.props', 'global.json') {
	Copy-Item (Join-Path $gui $file) (Join-Path $mirror 'BetterOS.GUI') -Force
}

function Build($project, $name) {
	$output = & dotnet build $project -c Debug -m:1 -nodeReuse:false -p:UseSharedCompilation=false -v:q "-p:OutDir=$out/$name/" 2>&1
	$errors = $output | Where-Object { $_ -match ': error ' } | ForEach-Object { $_.ToString().Replace($mirror, (Split-Path -Parent $gui)) } | Select-Object -Unique
	$warnings = $output | Where-Object { $_ -match ': warning ' } | ForEach-Object { $_.ToString().Replace($mirror, (Split-Path -Parent $gui)) } | Select-Object -Unique

	if ($errors) {
		$errors
		Write-Host "${name}: $(@($errors).Count) error(s)."
		exit 1
	}

	Write-Host "${name}: builds ($(@($warnings).Count) warning(s))."
	$warnings
}

$packages = Get-ChildItem (Join-Path $mirror 'BetterOS.GUI\Panels') -Directory |
	Where-Object { Test-Path (Join-Path $_.FullName 'Commands') } |
	ForEach-Object { Get-ChildItem (Join-Path $_.FullName 'Commands') -Filter *.csproj }

foreach ($package in $packages) {
	Build $package.FullName $package.BaseName
}

$windows = Get-ChildItem (Join-Path $mirror 'BetterOS.GUI\Panels') -Directory |
	Where-Object { Test-Path (Join-Path $_.FullName 'Gui') } |
	ForEach-Object { Get-ChildItem (Join-Path $_.FullName 'Gui') -Filter *.csproj }

foreach ($package in $windows) {
	Build $package.FullName $package.BaseName
}

$tests = Join-Path $mirror 'BetterOS.GUI\Panels\Tests\BetterOS.Panels.Commands.Tests\BetterOS.Panels.Commands.Tests.csproj'
Build $tests 'tests'

& dotnet (Join-Path $out 'tests\BetterOS.Panels.Commands.Tests.dll') (Join-Path $out 'BetterOS.Panel.Git\BetterOS.Panel.Git.dll')
exit $LASTEXITCODE

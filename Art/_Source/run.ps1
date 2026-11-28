# Runs an art build script in a headless Blender and prints the lines that matter.
#   powershell -File Art/_Source/run.ps1 Art/People/Source/build_people.py Person preview
param([Parameter(Mandatory = $true)][string]$Script, [Parameter(ValueFromRemainingArguments = $true)][string[]]$Names)
$exe = "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"
$log = Join-Path $env:TEMP ("tc_art_" + [IO.Path]::GetFileNameWithoutExtension($Script) + ".log")
$argList = @('-b', '--factory-startup', '--python', "`"$((Resolve-Path $Script).Path)`"", '--')
if ($Names) { $argList += ($Names | ForEach-Object { "`"$_`"" }) }
$p = Start-Process -FilePath $exe -ArgumentList $argList -RedirectStandardOutput $log -RedirectStandardError "$log.err" -NoNewWindow -Wait -PassThru
"exit: $($p.ExitCode)"
Get-Content $log, "$log.err" | Select-String -Pattern '\[TC\]|Error|Traceback|line \d+|Exception' | ForEach-Object { $_.Line }

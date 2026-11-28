# Renders the installer pictures (art\side.html) to PNGs with headless Edge, at 100/150/200/250% so Setup
# picks the sharpest one for the player's screen. Run it after changing side.html, then compile the .iss.
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
$page = "file:///" + ((Join-Path $here "art\side.html") -replace '\\', '/')
foreach ($pct in 100, 150, 200, 250) {
    $out = Join-Path $here "art\side-$pct.png"
    & $edge --headless=new --disable-gpu --hide-scrollbars --allow-file-access-from-files --virtual-time-budget=4000 `
        --force-device-scale-factor=$($pct / 100) --window-size=164,314 --screenshot="$out" $page | Out-Null
    Write-Output "$out"
}

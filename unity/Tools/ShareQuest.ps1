# Uploads a Quest build to Meta as a private link, with Meta's own tool (metavr).
# Unity starts this: Beyond Ape > Share Quest Build With Friends. Nothing is shown in the store and Meta reviews nothing.
param([Parameter(Mandatory = $true)][string]$Apk, [int]$Code = 0, [string]$Name = 'Beyond Ape')
$ErrorActionPreference = 'Continue'
trap { Write-Host ''; Write-Host "Something went wrong: $_" -ForegroundColor Yellow; Read-Host 'Send me a picture of this window. Press Enter to close' | Out-Null; exit 1 }
$Host.UI.RawUI.WindowTitle = 'Beyond Ape: share with friends'
$keptAt = Join-Path $env:LOCALAPPDATA 'BeyondApe/MetaApp.json'
$kept = [pscustomobject]@{ team = ''; app = '' }
if (Test-Path $keptAt) { try { $k = Get-Content $keptAt -Raw | ConvertFrom-Json; if ($k.team -and $k.app) { $kept = $k } } catch { } }

function Keep { New-Item -ItemType Directory -Force (Split-Path $keptAt) | Out-Null; $kept | ConvertTo-Json | Set-Content $keptAt -Encoding ASCII }
function Tell($text, $color = 'White') { Write-Host ''; Write-Host $text -ForegroundColor $color }
function Quit($text) { Tell $text 'Yellow'; Read-Host 'Press Enter to close' | Out-Null; exit 1 }
function Wait-Enter($text) { Read-Host $text | Out-Null }
function Find-Tool {
    $env:Path = (@([Environment]::GetEnvironmentVariable('Path', 'User'), [Environment]::GetEnvironmentVariable('Path', 'Machine'), $env:Path) | Where-Object { $_ }) -join [IO.Path]::PathSeparator
    [bool](Get-Command metavr -ErrorAction SilentlyContinue)
}
# Installed, but Windows doesn't say where yet: look for it.
function Find-Hidden {
    foreach ($at in @($env:LOCALAPPDATA, $env:USERPROFILE) | Where-Object { $_ }) {
        $f = Get-ChildItem $at -Filter 'metavr.exe' -Recurse -Depth 4 -File -Force -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($f) { $env:Path = $f.DirectoryName + [IO.Path]::PathSeparator + $env:Path; return }
    }
}
# Runs Meta's tool and gives back its answer. What it says on the side is shown, and its progress becomes a bar.
function Ask([string[]]$words) {
    $out = New-Object Text.StringBuilder
    & metavr @words 2>&1 | ForEach-Object {
        $line = "$_"
        if ($_ -is [Management.Automation.ErrorRecord]) {
            $p = $null; if ($line.StartsWith('{')) { try { $p = $line | ConvertFrom-Json } catch { } }
            if ($p -and $p.type -eq 'progress') { Write-Progress -Activity 'Uploading Beyond Ape to Meta' -Status "$([int]$p.percent)%" -PercentComplete ([Math]::Max(0, [Math]::Min(100, [int]$p.percent))) }
            elseif ($line.Trim()) { Write-Host "  $line" -ForegroundColor DarkGray }
        }
        else { [void]$out.AppendLine($line) }
    }
    Write-Progress -Activity 'Uploading Beyond Ape to Meta' -Completed
    try { $out.ToString() | ConvertFrom-Json } catch { $null }
}
# Something only the player can do on Meta's site: say what, open the page, and wait.
function Do-First($why, $page) {
    Tell $why 'Yellow'; if ($page -and "$page".StartsWith('https://')) { Write-Host "  $page"; try { Start-Process "$page" } catch { } }
    Wait-Enter 'Press Enter here when that is done'
}
function Known($code) {
    switch ($code) {
        'NO_HORIZON_PROFILE' { 'Your Meta account needs a Horizon profile first. Make one on the page that opens.' }
        'NO_DEVELOPER_TEAM' { 'You need a developer team first. The page that opens makes one. Any name is fine.' }
        'DEFAULT_ORG_UNSUPPORTED' { 'Your personal team can''t hold a game. Make a developer team on the page that opens. Any name is fine.' }
        'DDA_UNSIGNED' { 'Your team has to accept Meta''s Developer Distribution Agreement. Read and sign it on the page that opens.' }
        'ORGANIZATION_UNAVAILABLE' { 'Meta is still setting up your team. Wait a minute.' }
        'NETWORK_ERROR' { 'The connection to Meta broke off.' }
        'UPLOAD_FAILED' { 'The upload broke off.' }
        'CHANNEL_CREATE_INDETERMINATE' { 'Meta didn''t say whether the link was made.' }
    }
}
function Sign-In {
    Tell 'Sign in to your Meta developer account. A page opens, or a link and a code appear below.' 'Cyan'
    & metavr auth login
    if ($LASTEXITCODE -ne 0) { Do-First 'That sign-in didn''t work. The account has to be a verified Meta developer account. Register on the page that opens, and verify it there (two-factor sign-in is the usual way).' 'https://developers.meta.com/vr/' }
}
# The code of a finished upload whose end the tool missed: is it there after all?
function Landed { $c = Ask @('store', 'dist', 'channels', '--app-id', $kept.app, '--json'); $Code -gt 0 -and $c -and (($c | ConvertTo-Json -Depth 20) -match ('"version_code":\s*"?' + $Code + '"?\b')) }

if (-not (Test-Path $Apk)) { Quit "There is no build at $Apk. Build the game first." }
Tell 'BEYOND APE: SHARE WITH FRIENDS' 'Cyan'
Write-Host 'This uploads your Quest build to Meta and gives you a private link.'
Write-Host 'It is not in the store. Only people with the link can get it, and they have to be 18 or older (Meta''s rule).'

if (-not (Find-Tool)) {
    Tell 'This needs Meta''s own upload tool, metavr. It comes from developers.meta.com.'
    Wait-Enter 'Press Enter to install it, or close this window to stop'
    # In a PowerShell of its own: the installer ends with "exit", which would close this window along with it.
    & (Get-Process -Id $PID).Path -NoProfile -ExecutionPolicy Bypass -Command "[Net.ServicePointManager]::SecurityProtocol = 'Tls12'; Invoke-WebRequest -UseBasicParsing 'https://developers.meta.com/vr/install-cli/windows/' | Invoke-Expression"
    if (-not (Find-Tool)) { Find-Hidden }
    if (-not (Get-Command metavr -ErrorAction SilentlyContinue)) { Quit 'The tool didn''t install. Send me a picture of this window.' }
    Tell 'Meta''s tool is ready.' 'Green'
}

# Which team
$tries = 0
while (-not $kept.team) {
    $r = Ask @('store', 'share', 'orgs', '--json')
    if (-not $r -or $r.error) {
        if (++$tries -gt 6) { Quit 'Meta''s tool gave no useful answer. Send me a picture of this window.' }
        $why = if ($r) { Known $r.error.code }; if ($why) { Do-First $why $r.error.action_url } else { Sign-In }; continue
    }
    $teams = @($r.organizations | Where-Object { $_.usable })
    if ($teams.Count -eq 1) { $kept.team = "$($teams[0].id)" }
    elseif ($teams.Count -gt 1) {
        Tell 'Which team should the game belong to? It can''t be moved later.'; for ($i = 0; $i -lt $teams.Count; $i++) { Write-Host "  $($i + 1). $($teams[$i].name)" }
        $n = 0; if ([int]::TryParse((Read-Host 'Number'), [ref]$n) -and $n -ge 1 -and $n -le $teams.Count) { $kept.team = "$($teams[$n - 1].id)" }
    }
    else {
        if (++$tries -gt 6) { Quit 'Your team still isn''t ready. Send me a picture of this window.' }
        $all = @($r.organizations | ForEach-Object { $_.unusable_reasons } | Where-Object { $_ }); $own = @($r.organizations | Where-Object { @($_.unusable_reasons.code) -notcontains 'DEFAULT_ORG_UNSUPPORTED' } | ForEach-Object { $_.unusable_reasons } | Where-Object { $_ })
        $reason = if ($own.Count) { $own[0] } elseif ($all.Count) { @($all | Where-Object { $_.code -eq 'DEFAULT_ORG_UNSUPPORTED' }) + $all | Select-Object -First 1 } else { [pscustomobject]@{ code = 'NO_DEVELOPER_TEAM'; action_url = 'https://developers.meta.com/vr/manage/onboarding/share/' } }
        $why = Known $reason.code; if (-not $why) { $why = "Your team isn't ready: $($reason.code)" }; Do-First $why $reason.action_url
    }
}

# The upload
$link = $null; $tries = 0
while (-not $link) {
    if (++$tries -gt 8) { Quit 'It still doesn''t work. Send me a picture of this window.' }
    Tell "Uploading $([Math]::Round((Get-Item $Apk).Length / 1MB)) MB. Leave this window open. It can take a while." 'Cyan'
    $words = @('store', 'share', $Apk, '--org-id', $kept.team, '--json'); if ($kept.app) { $words += @('--app-id', $kept.app) } else { $words += @('--app-name', $Name) }
    $r = Ask $words; $why = if ($r -and $r.error) { "$($r.error.code)" } else { '' }
    if ($r -and $r.app_id -and $why -ne 'APP_NAME_CONFLICT') { $kept.app = "$($r.app_id)"; Keep }
    if ($r -and -not $why) { $link = $r.share_url; if ($link) { break }; $why = 'no link' }
    if ($why -in @('SCAN_PENDING', 'SCAN_INDETERMINATE', 'no link') -or ($why -eq 'UPLOAD_TOOL_TERMINATED' -and $kept.app -and (Landed))) {
        $u = Ask @('store', 'share', 'url', '--app-id', $kept.app, '--json'); $link = $u.share_url; if ($link) { break }; Quit 'The game is uploaded, but Meta didn''t give the link. Run this again in a few minutes.'
    }
    if ($why -eq 'NOT_AUTHENTICATED') { Sign-In; continue }
    if ($why -eq 'APP_NAME_CONFLICT') {
        if ($r.app_id) { Tell "Your team already has a game called $Name on Meta." 'Yellow'; if ((Read-Host 'Is that this game? (y/n)') -match '^\s*y') { $kept.app = "$($r.app_id)"; Keep; continue } }
        $new = (Read-Host 'Type another name for it').Trim(); if ($new) { $Name = $new }; continue
    }
    if ($why -eq 'APP_CREATE_INDETERMINATE') { Tell 'Meta is slow to answer. Asking again in 20 seconds.'; Start-Sleep -Seconds $(if ($env:BEYOND_TEST) { 0 } else { 20 }); continue }
    if (($why -eq 'NOT_AUTHORIZED' -or $why -eq 'APP_ORG_MISMATCH') -and $kept.app) {
        Tell 'The account you are signed in with can''t change the game you shared before.' 'Yellow'; if ((Read-Host 'Sign in with another account? (y/n)') -match '^\s*y') { Sign-In; continue }; Quit 'Nothing was uploaded.'
    }
    $plain = Known $why; if ($plain) { Do-First $plain $r.error.action_url; continue }
    Tell "Meta said no: $why" 'Yellow'; if ($r -and $r.error) { Write-Host "  $($r.error.message)"; if ($r.error.details) { Write-Host "  $($r.error.details | ConvertTo-Json -Depth 6 -Compress)" }; if ($r.error.action_url) { Write-Host "  $($r.error.action_url)" } }
    Quit 'Send me a picture of this window.'
}

$message = "Beyond Ape for Quest:`r`n1. Open $link and sign in with the same Meta account as your headset. Press Join.`r`n2. On that page, press Install on headset and choose your headset.`r`n3. Turn the headset on, with Wi-Fi. The game shows up in your Library. This can take up to an hour the first time."
Tell 'IT IS UPLOADED. This is what your friend needs:' 'Green'; Write-Host ''; Write-Host $message
try { Set-Clipboard $message; Tell 'It is copied. Paste it in a private message. Anyone who has the link can join, so don''t post it in public.' } catch { Tell 'Copy it into a private message. Anyone who has the link can join, so don''t post it in public.' }
Write-Host 'Next time you share a new build, the link stays the same and your friends get it as an update.'
Read-Host 'Press Enter to close' | Out-Null

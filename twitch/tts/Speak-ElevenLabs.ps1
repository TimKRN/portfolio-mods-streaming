#requires -Version 5.1
# SANITIZED PORTFOLIO COPY — no API keys included.
# Put your ElevenLabs key in .\secrets\elevenlabs.apikey (gitignored).
param(
    [string]$Text = "",
    [string]$User = "",
    # 0–100 ; indépendant des autres alertes (ex. Ding Dong)
    [ValidateRange(0, 100)]
    [int]$Volume = 75
)

$ErrorActionPreference = "Stop"

$VoiceId     = "zCorqdLfwev4TAaoKFI7"
$ApiKeyPath  = ".\secrets\elevenlabs.apikey"
$BaseDir     = "."
$OutDir      = Join-Path $BaseDir "out"
$LockPath    = Join-Path $OutDir "tts.lock"
$BanPath     = Join-Path $BaseDir "banwords.txt"
$ModPath     = Join-Path $BaseDir "moderation.json"
$StatePath   = Join-Path $OutDir "moderation-state.json"
$ModelId     = "eleven_v4"

function Write-Log([string]$msg) {
    $line = "{0} {1}" -f (Get-Date -Format "HH:mm:ss"), $msg
    $logFile = Join-Path $OutDir "tts.log"
    try { Add-Content -LiteralPath $logFile -Value $line -Encoding UTF8 } catch { }
}

function Write-Status([string]$code, [string]$reason = "") {
    # Une seule ligne stdout pour Streamer.bot (%output0%)
    if ($reason) { Write-Output ("STATUS:{0}:{1}" -f $code, $reason) }
    else { Write-Output ("STATUS:{0}" -f $code) }
}

function Get-ModConfig {
    $defaults = @{
        maxChars = 120
        userCooldownSeconds = 90
        globalCooldownSeconds = 8
        maxPerUserPerHour = 6
        blockUrls = $true
        blockRepeatedChars = $true
        maxSameCharInARow = 4
        exemptUsers = @("tiimrk")
        audioDeviceContains = "Arctis Nova 7"
    }
    if (Test-Path $ModPath) {
        $j = Get-Content -LiteralPath $ModPath -Raw -Encoding UTF8 | ConvertFrom-Json
        foreach ($k in @($defaults.Keys)) {
            if ($null -ne $j.PSObject.Properties[$k]) { $defaults[$k] = $j.$k }
        }
    }
    return $defaults
}

function Normalize-Text([string]$s) {
    if ($null -eq $s) { return "" }
    $s = $s.ToLowerInvariant()
    $s = $s.Normalize([Text.NormalizationForm]::FormD)
    $sb = New-Object System.Text.StringBuilder
    foreach ($ch in $s.ToCharArray()) {
        if ([Globalization.CharUnicodeInfo]::GetUnicodeCategory($ch) -ne [Globalization.UnicodeCategory]::NonSpacingMark) {
            [void]$sb.Append($ch)
        }
    }
    $s = $sb.ToString().Normalize([Text.NormalizationForm]::FormC)
    $s = $s -replace '@', 'a' -replace '0', 'o' -replace '1', 'i' -replace '3', 'e' -replace '4', 'a' -replace '5', 's' -replace '7', 't' -replace '\$', 's'
    $s = $s -replace '[^a-z0-9àâäéèêëïîôùûüç\s]', ' '
    $s = $s -replace '\s+', ' '
    return $s.Trim()
}

function Test-BanWord([string]$normalized, [string[]]$words) {
    foreach ($w in $words) {
        $nw = Normalize-Text $w
        if ([string]::IsNullOrWhiteSpace($nw)) { continue }
        if ($nw.Contains(' ')) {
            if ($normalized.Contains($nw)) { return $w }
        } else {
            if ($normalized -match ("(^|\s)" + [regex]::Escape($nw) + "(\s|$)")) { return $w }
        }
    }
    return $null
}

function Get-State {
    if (Test-Path $StatePath) {
        try { return Get-Content -LiteralPath $StatePath -Raw -Encoding UTF8 | ConvertFrom-Json }
        catch { }
    }
    return [pscustomobject]@{ lastGlobalUtc = $null; users = @{} }
}

function Save-State($state) {
    ($state | ConvertTo-Json -Depth 6) | Set-Content -LiteralPath $StatePath -Encoding UTF8
}

# --- input ---
if ([string]::IsNullOrWhiteSpace($Text) -and $env:TTS_TEXT) { $Text = $env:TTS_TEXT }
if ([string]::IsNullOrWhiteSpace($User) -and $env:TTS_USER) { $User = $env:TTS_USER }

$Text = ([string]$Text).Trim()
$User = ([string]$User).Trim()
$cfg = Get-ModConfig
$isExempt = $false
if ($User) {
    $isExempt = @($cfg.exemptUsers) | Where-Object { $_.ToString().ToLowerInvariant() -eq $User.ToLowerInvariant() }
    $isExempt = [bool]$isExempt
}

if ([string]::IsNullOrWhiteSpace($Text)) {
    Write-Status "BLOCKED" "empty"
    exit 2
}

# Length
if ($Text.Length -gt [int]$cfg.maxChars) {
    Write-Status "BLOCKED" "too_long"
    exit 2
}

# URLs / invites
if ($cfg.blockUrls) {
    if ($Text -match '(?i)(https?://|www\.|discord\.gg|discord\.com/invite|bit\.ly|t\.me/|telegram\.me)') {
        Write-Status "BLOCKED" "url"
        exit 2
    }
}

# Repeated chars spam (ex: aaaaa, !!!!!)
if ($cfg.blockRepeatedChars) {
    $n = [int]$cfg.maxSameCharInARow
    if ($Text -match ("(.)\1{" + $n + ",}")) {
        Write-Status "BLOCKED" "spam_chars"
        exit 2
    }
}

# Banwords
$banWords = @()
if (Test-Path $BanPath) {
    $banWords = Get-Content -LiteralPath $BanPath -Encoding UTF8 |
        Where-Object { $_ -and ($_ -notmatch '^\s*#') } |
        ForEach-Object { $_.Trim() } |
        Where-Object { $_ }
}
$normalized = Normalize-Text $Text
$hit = Test-BanWord $normalized $banWords
if ($hit) {
    Write-Status "BLOCKED" "banword"
    exit 2
}

# Cooldowns / rate limit
$now = [DateTime]::UtcNow
$state = Get-State
if (-not $state.users) { $state | Add-Member -NotePropertyName users -NotePropertyValue (@{}) -Force }

if (-not $isExempt) {
    if ($state.lastGlobalUtc) {
        $lastG = [DateTime]::Parse($state.lastGlobalUtc.toString(), $null, [System.Globalization.DateTimeStyles]::RoundtripKind)
        $deltaG = ($now - $lastG).TotalSeconds
        if ($deltaG -lt [int]$cfg.globalCooldownSeconds) {
            Write-Status "BLOCKED" "global_cooldown"
            exit 2
        }
    }

    $ukey = if ($User) { $User.ToLowerInvariant() } else { "_anon_" }
    $u = $state.users.$ukey
    if ($u) {
        if ($u.lastUtc) {
            $lastU = [DateTime]::Parse($u.lastUtc.toString(), $null, [System.Globalization.DateTimeStyles]::RoundtripKind)
            if (($now - $lastU).TotalSeconds -lt [int]$cfg.userCooldownSeconds) {
                Write-Status "BLOCKED" "user_cooldown"
                exit 2
            }
        }
        $hourAgo = $now.AddHours(-1)
        $stamps = @()
        if ($u.stamps) { $stamps = @($u.stamps | ForEach-Object { [DateTime]::Parse($_.ToString(), $null, [System.Globalization.DateTimeStyles]::RoundtripKind) }) }
        $stamps = @($stamps | Where-Object { $_ -gt $hourAgo })
        if ($stamps.Count -ge [int]$cfg.maxPerUserPerHour) {
            Write-Status "BLOCKED" "rate_limit"
            exit 2
        }
    }
}

if (-not (Test-Path $ApiKeyPath)) {
    Write-Status "BLOCKED" "no_api_key"
    exit 1
}
$apiKey = (Get-Content -LiteralPath $ApiKeyPath -Raw).Trim()
if ([string]::IsNullOrWhiteSpace($apiKey)) {
    Write-Status "BLOCKED" "empty_api_key"
    exit 1
}

New-Item -ItemType Directory -Path $OutDir -Force | Out-Null

$waited = 0
while (Test-Path $LockPath) {
    Start-Sleep -Milliseconds 250
    $waited += 250
    if ($waited -gt 120000) {
        Remove-Item -LiteralPath $LockPath -Force -ErrorAction SilentlyContinue
        break
    }
}
New-Item -ItemType File -Path $LockPath -Force | Out-Null

try {
    $stamp = Get-Date -Format "yyyyMMdd_HHmmss_fff"
    $outFile = Join-Path $OutDir "tts_$stamp.mp3"
    $speakText = $Text

    $uri = "https://api.elevenlabs.io/v1/text-to-speech/$VoiceId"
    $body = (@{
        text     = $speakText
        model_id = $ModelId
        voice_settings = @{
            stability        = 0.45
            similarity_boost = 0.8
        }
    } | ConvertTo-Json -Compress)

    Write-Log ("generation audio ({0} chars) model={1}" -f $speakText.Length, $ModelId)
    try {
        Invoke-WebRequest -Method Post -Uri $uri -Headers @{
            "xi-api-key"   = $apiKey
            "Accept"       = "audio/mpeg"
            "Content-Type" = "application/json"
        } -Body ([System.Text.Encoding]::UTF8.GetBytes($body)) -OutFile $outFile -TimeoutSec 45 -UseBasicParsing | Out-Null
    } catch {
        Write-Log ("api_error: {0}" -f $_.Exception.Message)
        Write-Status "BLOCKED" "api_error"
        exit 2
    }

    if (-not (Test-Path $outFile) -or ((Get-Item $outFile).Length -lt 100)) {
        Write-Status "BLOCKED" "audio_fail"
        exit 2
    }

    Write-Log ("lecture {0} volume={1}" -f $outFile, $Volume)

    # Copie stable pour debug / Play Sound Streamer.bot
    $latest = Join-Path $OutDir "latest.mp3"
    Copy-Item -LiteralPath $outFile -Destination $latest -Force

    # Lecture NAudio -> peripherique explicite (WMP depuis Streamer.bot = souvent silencieux)
    $naudioBase = "C:\TimRK\Twitch\Streamer.bot"
    Add-Type -Path (Join-Path $naudioBase "NAudio.Core.dll")
    Add-Type -Path (Join-Path $naudioBase "NAudio.WinMM.dll")
    Add-Type -Path (Join-Path $naudioBase "NAudio.Wasapi.dll")
    Add-Type -Path (Join-Path $naudioBase "NAudio.dll")

    $enumerator = New-Object NAudio.CoreAudioApi.MMDeviceEnumerator
    $want = [string]$cfg.audioDeviceContains
    $device = $null
    if ($want) {
        foreach ($d in $enumerator.EnumerateAudioEndPoints(
            [NAudio.CoreAudioApi.DataFlow]::Render,
            [NAudio.CoreAudioApi.DeviceState]::Active)) {
            if ($d.FriendlyName -like ("*{0}*" -f $want)) { $device = $d; break }
        }
    }
    if (-not $device) {
        $device = $enumerator.GetDefaultAudioEndpoint(
            [NAudio.CoreAudioApi.DataFlow]::Render,
            [NAudio.CoreAudioApi.Role]::Multimedia)
    }
    Write-Log ("audio device: {0}" -f $device.FriendlyName)

    $reader = New-Object NAudio.Wave.AudioFileReader($outFile)
    $reader.Volume = [math]::Max(0.0, [math]::Min(1.0, $Volume / 100.0))
    $output = New-Object NAudio.Wave.WasapiOut(
        $device,
        [NAudio.CoreAudioApi.AudioClientShareMode]::Shared,
        $false,
        200)
    try {
        $output.Init($reader)
        $output.Play()
        $guard = 0
        while ($output.PlaybackState -eq [NAudio.Wave.PlaybackState]::Playing) {
            Start-Sleep -Milliseconds 100
            $guard++
            if ($guard -gt 6000) { break } # 10 min max
        }
        Write-Log ("played via NAudio state={0}" -f $output.PlaybackState)
    } finally {
        $output.Stop()
        $output.Dispose()
        $reader.Dispose()
    }

    # Update moderation state after successful speak
    $ukey = if ($User) { $User.ToLowerInvariant() } else { "_anon_" }
    $state.lastGlobalUtc = $now.ToString("o")
    if (-not $state.users) { $state | Add-Member -NotePropertyName users -NotePropertyValue ([pscustomobject]@{}) -Force }
    $hourAgo = $now.AddHours(-1)
    $stamps = @()
    $u = $null
    try { $u = $state.users.$ukey } catch { $u = $null }
    if ($u -and $u.stamps) {
        $stamps = @($u.stamps | ForEach-Object {
            try { [DateTime]::Parse($_.ToString(), $null, [System.Globalization.DateTimeStyles]::RoundtripKind) } catch { $null }
        } | Where-Object { $_ -and $_ -gt $hourAgo } | ForEach-Object { $_.ToString("o") })
    }
    $stamps += $now.ToString("o")
    $state.users | Add-Member -NotePropertyName $ukey -NotePropertyValue ([pscustomobject]@{
        lastUtc = $now.ToString("o")
        stamps  = $stamps
    }) -Force
    Save-State $state

    Get-ChildItem $OutDir -Filter "tts_*.mp3" |
        Sort-Object LastWriteTime -Descending |
        Select-Object -Skip 20 |
        Remove-Item -Force -ErrorAction SilentlyContinue

    Write-Status "OK"
    exit 0
}
catch {
    Write-Log ("fatal: {0}" -f $_.Exception.Message)
    Write-Status "BLOCKED" "fatal"
    exit 2
}
finally {
    Remove-Item -LiteralPath $LockPath -Force -ErrorAction SilentlyContinue
}


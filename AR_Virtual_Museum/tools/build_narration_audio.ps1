param([string]$Voice = "")
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Speech
$root = Split-Path -Parent $PSScriptRoot
$folder = Join-Path $root "unity_museum/Virtual_Museum/Assets/Resources/Narration"
$catalog = Get-Content -Raw -Encoding UTF8 (Join-Path $folder "catalog.json") | ConvertFrom-Json
$synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
try {
    if ($Voice) { $synth.SelectVoice($Voice) }
    $synth.Rate = -1
    $synth.Volume = 90
    $manifest = @()
    foreach ($entry in $catalog.entries) {
        $text = ($entry.name + ". " + $entry.period + " " + $entry.description + " " + $entry.significance)
        $path = Join-Path $folder ($entry.id + ".wav")
        $synth.SetOutputToWaveFile($path)
        $synth.Speak($text)
        $synth.SetOutputToNull()
        $manifest += @{ id = $entry.id; text = $text; audioBytes = (Get-Item $path).Length }
        Write-Output ("Generated " + $entry.id)
    }
    @{ entries = $manifest } | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 (Join-Path $folder "manifest.json")
} finally { $synth.Dispose() }

param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$dest = (Resolve-Path $Destination).Path
$root = Join-Path $dest 'offline'
$runtime = Join-Path $root 'ollama'
$models = Join-Path $root 'models'
New-Item -ItemType Directory -Force $runtime,$models | Out-Null
# Download only the official Windows AMD64 portable release and verify its published SHA-256.
$release = Invoke-RestMethod 'https://api.github.com/repos/ollama/ollama/releases/latest'
$asset = @($release.assets | Where-Object { $_.name -eq 'ollama-windows-amd64.zip' })
if ($asset.Count -ne 1 -or $asset[0].digest -notmatch '^sha256:[0-9a-fA-F]{64}$') { throw 'Official portable asset or SHA-256 missing' }
$tag = [string]$release.tag_name
if ($tag -notmatch '^v[0-9]+\.[0-9]+\.[0-9]+$') { throw 'Unexpected release tag' }
$expectedUrl = "https://github.com/ollama/ollama/releases/download/$tag/ollama-windows-amd64.zip"
if ($asset[0].browser_download_url -ne $expectedUrl) { throw 'Unexpected asset URL' }
$zip = Join-Path $env:RUNNER_TEMP 'nova-ollama.zip'
Invoke-WebRequest $expectedUrl -OutFile $zip
if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $asset[0].digest.Substring(7)) { throw 'Ollama checksum mismatch' }
Expand-Archive $zip $runtime
Remove-Item $zip
$exe = Join-Path $runtime 'ollama.exe'
if (!(Test-Path $exe)) { throw 'Portable Ollama executable missing' }
Invoke-WebRequest "https://raw.githubusercontent.com/ollama/ollama/$tag/LICENSE" -OutFile (Join-Path $root 'OLLAMA-LICENSE.txt')
@("Ollama $tag", "Source: https://github.com/ollama/ollama/tree/$tag", "Original archive SHA-256: $($asset[0].digest)", "Model: qwen2.5:1.5b", "Model source: https://ollama.com/library/qwen2.5:1.5b", "Model license: Apache-2.0; see QWEN-LICENSE.txt", "Portable package uses loopback only; GPU support depends on hardware and bundled libraries.") | Set-Content -Encoding utf8 (Join-Path $root 'SOURCES.txt')
$env:OLLAMA_HOST='127.0.0.1:11435'
$env:OLLAMA_MODELS=$models
# Do not enable cloud inference. Allow registry download only during the build.
$server = Start-Process $exe -ArgumentList 'serve' -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $env:RUNNER_TEMP 'nova-ollama-out.log') -RedirectStandardError (Join-Path $env:RUNNER_TEMP 'nova-ollama-err.log')
try {
  $ready=$false
  for($i=0;$i -lt 60;$i++){
    try { Invoke-RestMethod 'http://127.0.0.1:11435/api/tags' -TimeoutSec 2 | Out-Null; $ready=$true; break } catch { Start-Sleep -Seconds 2 }
  }
  if(!$ready){throw 'Portable Ollama failed to start'}
  & $exe pull 'qwen2.5:1.5b'
  if($LASTEXITCODE -ne 0){throw 'Model download failed'}
  $license = & $exe show 'qwen2.5:1.5b' --license
  if($LASTEXITCODE -ne 0 -or ($license -join ' ') -notmatch 'Apache License'){throw 'Expected model license not confirmed'}
  $license | Set-Content -Encoding utf8 (Join-Path $root 'QWEN-LICENSE.txt')
  $tags=Invoke-RestMethod 'http://127.0.0.1:11435/api/tags'
  $model=@($tags.models | Where-Object { $_.name -eq 'qwen2.5:1.5b' -and $_.size -gt 0 -and !$_.remote_host })
  if($model.Count -ne 1){throw 'Local model missing'}
  $answer=Invoke-RestMethod 'http://127.0.0.1:11435/api/chat' -Method Post -ContentType 'application/json' -Body (@{model='qwen2.5:1.5b';messages=@(@{role='user';content='Say hello.'});stream=$false;options=@{num_predict=16;num_ctx=1024}} | ConvertTo-Json -Depth 5) -TimeoutSec 180
  if(!$answer.message.content){throw 'Local inference smoke test failed'}
} finally {
  if(!$server.HasExited){Stop-Process -Id $server.Id -Force}
}
@("NOVA OFFLINE", "Extraia todo o ZIP para uma pasta gravável, sem separar a pasta offline.", "Abra NovaCompanion.exe > IA > Local > Ativar pacote Offline.", "Ollama e modelo já estão no pacote. Não requer API nem instalação adicional do Ollama.", "O modelo leve é recomendado para computadores modestos; desempenho varia.", "O modo offline é para o chat local; voz offline exige o pacote de voz opcional.") | Set-Content -Encoding utf8 (Join-Path $dest 'OFFLINE-LEIA-ME.txt')
Get-ChildItem $dest -File -Recurse | Where-Object {$_.FullName -ne (Join-Path $dest 'SHA256SUMS.txt')} | ForEach-Object { $h=(Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(); "$h  $($_.FullName.Substring($dest.Length+1).Replace('\','/'))" } | Set-Content -Encoding utf8 (Join-Path $dest 'SHA256SUMS.txt')

param(
    [Parameter(Mandatory)][ValidateSet('windows','voice')][string]$Edition,
    [Parameter(Mandatory)][ValidateSet('clean','upgrade')][string]$Phase
)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:NOVA_TEST_RUNNER -ne 'github-hosted') {
    throw 'This installation test requires a disposable GitHub-hosted runner.'
}
$exe = if ($Edition -eq 'voice') { 'NovaVoice.exe' } else { 'NovaCompanion.exe' }
$setup = Get-ChildItem "out/installer/$Edition" -Filter '*.exe' | Select-Object -First 1
$target = Join-Path $env:RUNNER_TEMP "test-$Edition"
$appProfile = Join-Path $env:LOCALAPPDATA ([IO.Path]::GetFileNameWithoutExtension($exe))
$marker = Join-Path $appProfile 'upgrade-test.txt'
if ($Phase -eq 'clean' -and ((Test-Path $target) -or (Test-Path $appProfile))) { throw 'Clean target required' }
if ($Phase -eq 'upgrade' -and !(Test-Path "$target/$exe")) { throw 'No previous installation' }
Write-Host "Installing $edition for $phase"
$setupLog = Join-Path $env:RUNNER_TEMP "nova-setup-$edition-$phase.log"
$process = Start-Process -FilePath $setup.FullName -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /NOCLOSEAPPLICATIONS /LOG=`"$setupLog`" /DIR=`"$target`"" -PassThru -WindowStyle Hidden
if (!$process.WaitForExit(90000) -or $process.ExitCode) {
  if (Test-Path $setupLog) { Get-Content $setupLog -Tail 20 }
  throw "Setup failed $edition $phase"
}
$renderer = @(Get-ChildItem "out/$edition/avatar3d/assets" -Filter '*.js' -File)
if (!$renderer.Count) { throw 'Missing avatar renderer scripts' }
$files = @($exe,'voice-pack/piper/piper.exe','voice-pack/pt_BR-faber-medium.onnx',
           'avatar-pack/model.vrm','avatar-pack/LICENSE.txt','avatar3d/index.html')
$files += $renderer | ForEach-Object { "avatar3d/assets/$($_.Name)" }
foreach ($file in $files) {
  if ((Get-FileHash "$target/$file").Hash -ne (Get-FileHash "out/$edition/$file").Hash) { throw "Mismatch $file" }
}
if ($edition -eq 'voice' -and (Test-Path "$target/NovaCompanion.exe")) { throw 'Unexpected full app' }
if ($phase -eq 'clean') {
  New-Item -ItemType Directory -Force $appProfile | Out-Null
  'preserve' | Set-Content $marker
  if ($edition -eq 'windows') { 'on' | Set-Content (Join-Path $appProfile 'history-choice.txt') }
} elseif ((Get-Content $marker) -ne 'preserve') { throw 'User profile lost' }
$app = Start-Process -FilePath "$target/$exe" -WorkingDirectory $target -PassThru
try {
  for ($i=0; $i -lt 60 -and !$app.HasExited; $i++) {
    $app.Refresh()
    if ($app.MainWindowHandle -ne 0 -and $app.Responding) { break }
    Start-Sleep -Seconds 1
  }
  Start-Sleep -Seconds 3
  $app.Refresh()
  if ($app.HasExited -or !$app.MainWindowHandle -or !$app.Responding -or $app.MainWindowTitle -notmatch 'Nova') { throw "Startup failed $edition" }
  Write-Host "$edition $phase OK $($app.MainWindowTitle)"
  if (!$app.CloseMainWindow() -or !$app.WaitForExit(15000) -or $app.ExitCode -ne 0) { throw "Shutdown failed $edition" }
} finally {
  if (!$app.HasExited) { $app.Kill() }
}
$archive = Join-Path $appProfile $(if ($edition -eq 'voice') { 'history.dpapi' } else { 'conversations-v1.dpapi' })
if ($phase -eq 'clean') {
  $messages = @(@{ role='user'; content='NOVA upgrade probe' })
  $data = $messages
  if ($edition -eq 'windows') {
    $chat = [guid]::NewGuid()
    $data = @{ Active=$chat; Sessions=@(@{ Id=$chat; Title='Probe'; Updated=[DateTimeOffset]::UtcNow; Messages=$messages }) }
  }
  $bytes = [Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $data -Depth 6))
  [IO.File]::WriteAllBytes($archive, [Security.Cryptography.ProtectedData]::Protect($bytes,$null,'CurrentUser'))
} else {
  $plain = [Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($archive),$null,'CurrentUser')
  if ([Text.Encoding]::UTF8.GetString($plain) -notmatch 'NOVA upgrade probe') { throw 'History lost after restart' }
  Write-Host "$edition protected history OK"
}

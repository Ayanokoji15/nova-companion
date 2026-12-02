# Verificação e distribuição segura — NOVA Companion

Procedimentos oficiais para validar os instaladores antes de distribuir a V1.0.
Gerado pelo Mistral (responsabilidade de infraestrutura e distribuição). Atualizar a cada versão.

## 1. Arquivos oficiais e checksums

Cada pacote gerado pela CI da branch central (`chatgpt-backend-v1`) inclui um `SHA256SUMS.txt`:

| Artefato | Conteúdo | Checksum |
|---|---|---|
| `Nova-Update-Windows-x64-*` | EXE single-file + avatar-pack | `SHA256SUMS.txt` (todos os arquivos) |
| `Nova-Installer-Windows-x64-*` | Instalador Inno Setup padrão (núcleo + avatar) | `SHA256SUMS.txt` |
| `Nova-Installer-Windows-x64-FULL` | Instalador único com seleção de componentes: núcleo (fixo), voz offline (opcional) e pacote Offline (opcional, quando gerado na mesma run) | `SHA256SUMS.txt` |
| `Nova-Companion-Windows-COMPLETO` | EXE + voz (Piper/Vosk) + avatar | `SHA256SUMS.txt` (todos os arquivos) |
| `Nova-Companion-Windows-COMPLETO-REA` | Pacote completo + REA 7.0.0 | `SHA256SUMS.txt` do ZIP |
| `Nova-Companion-Android` | APK debug | `SHA256SUMS.txt` |

O instalador FULL (instalador único) instala os mesmos arquivos do pacote COMPLETO e permite desmarcar componentes na tela "Seleção de componentes" do Inno Setup; a pasta `voice-pack` e/ou `offline` só é criada em `{app}` se o componente correspondente ficar marcado. Preferir o instalador FULL no lugar de baixar pacotes separados.

**Regra:** só distribua arquivos cujo checksum confira com o `SHA256SUMS.txt` da mesma build (o texto do `VERSAO.txt` dentro do pacote indica commit, branch e número da run).

## 2. Conferir SHA-256 no Windows

```powershell
# um arquivo
Get-FileHash .\NovaCompanion.exe -Algorithm SHA256

# conferir o pacote inteiro (na pasta extraída)
Get-Content SHA256SUMS.txt | ForEach-Object {
  $hash, $name = $_ -split '  ', 2
  $actual = (Get-FileHash $name -Algorithm SHA256).Hash.ToLowerInvariant()
  if ($actual -ne $hash) { Write-Warning "DIVERGE: $name" } else { Write-Host "OK: $name" }
}
```

No prompt de comando: `certutil -hashfile NovaCompanion.exe SHA256`.

## 3. Microsoft Defender

```powershell
# varredura personalizada no pacote extraído (PowerShell como administrador)
& "$env:ProgramFiles\Windows Defender\MpCmdRun.exe" -Scan -ScanType 3 -File .\pasta-do-pacote
Get-MpThreatDetection | Sort-Object InitialDetectionTime -Descending | Select-Object -First 5
```

Se o Defender sinalizar falso positivo (comum com EXE single-file não assinados), envie a amostra pelo
[Portal de analista de segurança da Microsoft](https://www.microsoft.com/en-us/wdsi/filesubmission) para allowlisting.

## 4. VirusTotal

1. Acesse `https://www.virustotal.com` e envie o EXE/instalador/APK.
2. Registre no TCC: link permanente do relatório (ex.: `virustotal.com/gui/file/<sha256>`), data e taxa de detecção.
3. Motoristas antivírus frequentemente sinalizam single-file .NET **não assinado** — documente o falso positivo em vez de escondê-lo; a assinatura autêntica (seção 6) é a mitigação definitiva.
4. Não use chaves de API da VirusTotal em repositório público; a chave pertence ao cofre local do usuário (`settings` do usuário, nunca no git).

## 5. Assinatura digital (Authenticode)

**Impedimento atual:** exige um certificado de assinatura de código (OV a partir de ~US$ 200/ano ou EV com token físico/HSM). Decisão do usuário; **não há como assinar sem adquiri-lo**.

Quando houver o certificado (EV recomendado para evitar SmartScreen imediato):

```powershell
signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /a NovaCompanion.exe
signtool verify /pa /v NovaCompanion.exe
```

Para CI: armazenar o certificado em **GitHub Secrets** (`WINDOWS_SIGNING_CERTIFICATE` + senha) e assinar em job dedicado
com `windows-latest`; nunca comitar o `.pfx`. O instalador Inno Setup aceita `SignTool` em `NovaSetup.iss`.

## 6. Checklist de release (por versão)

1. [ ] Merge integrado na central com CI verde (incluindo verificação de pacote e DLLs nativas).
2. [ ] `<Version>` do csproj = `versionName` do Android = versão conjunta.
3. [ ] Baixar artefatos **da run da central** e conferir todos os `SHA256SUMS.txt`.
4. [ ] Defender `MpCmdRun` sem detecções; VirusTotal com relatório registrado.
5. [ ] Testes de regras (179/179) e smoke do REA/MCP aprovados na mesma run.
6. [ ] `VERSAO.txt` apontando para o commit exato que está sendo distribuído.
7. [ ] Registrar data, hashes e links na seção 10 do `AI_COLLABORATION.md`.

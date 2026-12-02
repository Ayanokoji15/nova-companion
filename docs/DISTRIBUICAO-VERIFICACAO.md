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

O instalador FULL (instalador único) instala os mesmos arquivos do pacote COMPLETO e permite desmarcar componentes na tela "Seleção de componentes" do Inno Setup; a pasta `voice-pack` e/ou `offline` só é criada em `{app}` se o componente correspondente ficar marcado.  Preferir o instalador FULL no lugar de baixar pacotes separados. **O REA não vai dentro do instalador FULL:** o pacote REA inclui runtime Node + dependências npm (centenas de MB adicionais) e é distribuído separadamente (`Nova-Companion-Windows-COMPLETO-REA`); embutir o Node no instalador elevaria o instalador a ~1 GB. Decisão registrada na revisão do PR #6 (02/12/2026).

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

## 7. Dependências distribuídas e licenças (auditoria T-011, Mistral — 02/12/2026)

Inventário do que é efetivamente **distribuído** ao usuário final, com licença e mecanismo de verificação.

### 7.1 NuGet (Windows, `windows/NovaCompanion.csproj`)

| Pacote | Versão | Licença | Uso | Verificação |
|---|---|---|---|---|
| PdfPig | 0.1.16 (estável mais recente) | Apache-2.0 | Extração de texto de PDF em anexos (`ChatAttachments`) | Página NuGet conferida 02/12/2026 |
| AvalonEdit | 6.3.1.120 (estável mais recente) | MIT | Editor do Nova Code | Página NuGet conferida 02/12/2026 |
| System.IdentityModel.Tokens.Jwt | 8.25.0 (estável mais recente; era 8.23.0) | MIT | Validação de JWT em conexões de conta (`AccountConnections`) | Página NuGet conferida 02/12/2026; sem avisos conhecidos na série 8.x |
| System.Speech | 10.0.0 | MIT | Reconhecimento/síntese de voz local (`MainWindow`, `VoiceEngine`) | Sem avisos conhecidos; reconferir versão na próxima auditoria |
| NAudio | 2.2.1 | MIT | Captura/reprodução de áudio (`VoiceEngine`, `VoiceInterrupt`, `LocalWake`, `AudioDevices`) | Sem avisos conhecidos; reconferir versão na próxima auditoria |
| Vosk | 0.3.38 (estável mais recente) | Apache-2.0 | Reconhecimento offline (`LocalWake`, `VoiceInterrupt`, `VoiceSessionUi`); DLLs nativas `libvosk` + MinGW empacotadas e verificadas pela CI | Página NuGet conferida 02/12/2026 |
| Microsoft.Web.WebView2 | 1.0.4370.26 (estável mais recente; era 1.0.2903.40, ~2 anos defasada) | Proprietária Microsoft (gratuita) | Avatar 3D e prévia HTML (`Avatar3D`, `CodeIdeWindow.Demo`) | Página NuGet conferida 02/12/2026; o navegador em si vem do runtime Evergreen, atualizado pelo Windows Update |

`dotnet restore -p:NuGetAudit=true -p:NuGetAuditMode=all` com `NU1900/1903/1904/1905` como erro roda na CI a cada build — avisos de vulnerabilidade (baixa a crítica) quebram a build.

### 7.2 Componentes nativos distribuídos

| Componente | Origem fixa | Licença | Nota |
|---|---|---|---|
| Avatar VRM "Nova" (VTubeMe) | `https://vtubeme.com/media/free/nova/model.vrm` | CC BY 4.0 | `AVATAR-LICENSE.txt` viaja em todos os pacotes (`avatar-pack/LICENSE.txt`); checksum validado pela CI |
| Piper (TTS) | release `2023.11.14-2` do GitHub rhasspy/piper | MIT | Avisos no voice-pack |
| Vozes Piper | `rhasspy/piper-voices` v1.0.0 (pt_BR/faber/medium) | MIT | Avisos no voice-pack |
| Modelo Vosk pt-BR | `vosk-model-small-pt-0.3` (alphacephei.com) | Apache-2.0 | Avisos no voice-pack |
| REA + Node.js | `rea-agents@7.0.0` pinado; node.exe do runner | MIT /Node.js | `UPSTREAM.txt` no pacote REA |
| Ollama | baixado no runtime de `https://ollama.com/download/windows` | MIT | Instalado por escolha do usuário (componente Offline) |
| Modelos Qwen (opcional) | pull via Ollama, por escolha do usuário | Apache-2.0 / Tongyi Qianwen (conforme modelo) | Não empacotado; licença exibida pelo Ollama no ato do pull |

### 7.3 Web (avatar3d) e Android

- `three` 0.169.0 / `@pixiv/three-vrm` 3.2.0 / `vite` 7.3.8 — MIT; `npm audit --audit-level=high` bloqueia a CI; licenças coletadas por `collect-licenses.js` em `avatar3d/dist/licenses`. three/three-vrm seguem no domínio do ChatGPT (avatar); bump proposital não feito nesta auditoria.
- **Android: zero dependências de terceiros** — só SDK Android 35 + Kotlin stdlib; permissões mínimas (`INTERNET`, `RECORD_AUDIO`), `allowBackup=false`.

### 7.4 Pendências desta auditoria

- Reconfirmar NAudio/System.Speech contra o NuGet na próxima rodada (páginas instáveis no momento da consulta).
- Assinatura digital (seção 5) e varredura física Defender/VirusTotal (seções 3-4) continuam dependendo do usuário.

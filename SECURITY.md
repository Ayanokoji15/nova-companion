# Security policy — Nova Companion

Development preview for Windows. Report security concerns privately through the repository owner's private contact channel; do not post credentials, personal data, exploit details or private logs in public issues. If private reporting is unavailable, open an issue requesting a private channel without details.

## Trust boundaries
- Credentials, local history and account profiles use Windows DPAPI CurrentUser. This is not protection against malware or another process with the same user's access.
- External AI, search, vision and voice services receive authorized data. Keep secrets out of prompts and use only trusted endpoints. No automatic premium fallback.
- Nova Code and MCP processes are **not sandboxed**. Run only trusted local projects/servers after reviewing the authorization; they can access local files and network with your Windows permissions. Stop cancels supervised operations, not guaranteed to undo prior effects.
- Use official packages, check SHA-256 manifests and keep Windows, Edge WebView2 and third-party dependencies updated. A checksum is not a code-signing certificate. Installer is not yet digitally signed.

## v0.9.43 hardening
- Account, provider key, Groq key and chat archive protected storage: bounded reads, random exclusive temporary files, link checks, atomic replacement, temporary plaintext buffer clearing.
- OAuth: unique Host/state/code checks and fixed-time state comparison, existing PKCE and loopback preserved.
- Shared HTTP client: no redirect or cookies; bounded response. Attachment image dimension/frame and DOCX entry-count limits.
- IDE and MCP child processes receive only selected OS environment variables; IDE stdin closed, output display capped, Git hooks/fsmonitor and global/system configuration disabled for read-only queries.
- CI audits NuGet direct/transitive packages and npm avatar packages; high/critical advisories block packaging. Audit failures are not proof that all dependencies are safe.

## Acceptance tests
Verify old credentials and history still load, save/restart, invalid or oversized images rejected, normal PDF/DOCX/JPEG work, OAuth normal/cancel/failure, Code build and Git on a trusted test project, MCP fixture and REA, emergency stop, online/voice/vision with consent. Verify failed audit prevents packaging. Manual Windows testing and broader security review still required. No claim of penetration testing or certification.

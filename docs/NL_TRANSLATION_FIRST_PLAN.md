# NexaLink V8.0 — Translation-first development plan

Status: approved development direction; implementation and product acceptance pending.
Scope: desktop integration branch `nl-desktop-cloud`. Keep the existing TDLib engine pipeline and accepted client functionality intact.

## Permanent requirements
- Reuse the user's accepted translation engine and supported application integration; do not rebuild native chat, login, or message transport.
- Preserve the approved two-column layout: control center above one unified account list; account icon/name/status, hover-only remark, direct drag reorder with persisted order, no app-name label or separate account-management page.
- Control center has left-aligned app shortcuts and a single translation-settings tab. Selecting an app shortcut starts a new native session when supported; selecting an existing account activates that account. Native application UI stays in the right workspace.
- Keep credentials, local profiles, chat databases, private keys, private/unlicensed source and message contents out of the public repository.

## T1 — Recover the translation contract
Inventory accepted translation entry, settings/config format, engine/provider API, error handling and relevant test evidence. Reuse the existing engine and launcher where compatible. The recovered binding calls the launcher; that binding alone is not proof that the complete engine is present. Record missing components without inventing implementations or silently changing providers.

## T2 — Unified translation settings and standalone module
Keep translation independent of any APP. Provide one in-panel settings UI and shared service contract. Preserve the accepted provider configuration, incoming/outgoing enablement and language direction; support a global default and optional per-account override when an account is available. Store settings locally; credentials must remain in approved secret storage. Verify configuration persistence, cancellation/timeout, failure fallback to original text, no blocking of UI, and deterministic mock-based tests. No live provider call or private chat data is required for CI. Do not report mock tests as live translation acceptance.

## T3 — Translation acceptance before native APP integration
Windows CI compiles the shared module and executes offline tests. Separately verify real translation with approved existing provider configuration and a non-private sample, and visually verify settings in the approved layout. Do not send messages automatically. Keep source, test evidence and a rollback checkpoint. Missing accepted dependencies or GUI validation remain explicitly pending.

## A1 — Signal native integration
Only after T3 acceptance, reuse the accepted Signal launch/profile contract and native client UI. Verify native window ownership, resize/DPI behavior, no clipping, correct activation and account isolation. Register an account only after its actual supported authorization signal. Connect the shared translation service through the existing supported integration, preserving native chat and normal actions. Do not expose chat history or credentials. Verify two independently authorized test accounts, sidebar switching, persistent drag order and translation isolation where supported.

## A2 — Telegram, then WhatsApp
Reuse the independently accepted foundations and supported native client mechanisms. No new chat renderer. Reuse the same translation service and settings, with platform-specific adapters only. Test one platform at a time; unsupported native multi-account or integration features must be recorded rather than bypassed or simulated.

## Release gates
Cloud toolchain success is not full product acceptance. A new source snapshot must be reviewed before merging against the latest Windows baseline. Every stage has its own build/test evidence and rollback point; no automatic production update or credential export.

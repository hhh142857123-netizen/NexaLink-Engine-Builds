# T2-A — provider-neutral preferences checkpoint

Status: offline module CI passed; real engine and full integration pending.

- Implementation commit: 9e3ea7241cd125a763c9450068f8838e97bcaff6
- Windows CI: https://github.com/hhh142857123-netizen/NexaLink-Engine-Builds/actions/runs/52083899535
- Job log confirmed x64 C# 5 toolchain plus 14 preference checks: safe defaults, global fallback, override, isolation, empty ID/auto target/invalid tag rejection, normalization, round trip, clear override, atomic replacement, cleanup, schema and DTD rejection.

Scope: new independent preferences class library, provisional disabled defaults with editable language choices, opaque GUID account IDs, local XML and no credential storage, single writer. This does not replace or migrate the accepted TL provider configuration. Source/provider compatibility, UI integration, real translation, multiple actual accounts, and native APP operations are not tested. Do not install as a complete product.

Next: independent translation adapter seam for cancellation, timeout and fallback, using deterministic offline tests; then a hostable settings panel with no provider secrets. Reconcile against recovered accepted engine before activation.

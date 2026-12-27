# T2-B — shared translation adapter seam

Status: independent service compiled and offline tests passed.

- Implementation commit: de85e66a8c9dd95638d82661a7c535e4bec4c596
- Windows CI: https://github.com/hhh142857123-netizen/NexaLink-Engine-Builds/actions/runs/52084418516
- Log: 14 existing preference checks plus 19 service checks passed. Direction selection, disabled/empty/absent provider, account override, failures, timeout, non-cooperative provider backpressure, late fault cleanup and cancellation were tested using only synthetic data and a test-only provider.
- Compiler emitted CS4014 for intentional asynchronous cancellation/cleanup continuation; review and explicitly isolate it in a non-async helper in the next change. A timeout returns control without waiting for a misbehaving provider; the slot is retained until work and cancellation finish.
- No production provider, no credentials or real messages, no automatic sending, no APP connection. Actual provider compatibility and live translation pending.

Next: hostable unified settings panel and integration boundary; preserve the accepted layout and never activate an unverified provider.

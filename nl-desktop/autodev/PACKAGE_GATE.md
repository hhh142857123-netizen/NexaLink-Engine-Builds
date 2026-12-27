# Windows delivery gate

Status: BLOCKED. The current repository contains independent translation components, not the full NL application. Do not publish or label these as an installer.

Before packaging: recover the authorized full controller and actual translation engine; reconcile the approved layout; complete real T3 and native A1/A2/A3 acceptance with evidence. Build the full application from a pinned commit on Windows. Review all redistributable dependencies and licenses. Exclude credentials, account profiles, session databases, private source and chat data. Require an explicit reviewed packaging recipe, clean staging directory, installation/uninstallation smoke tests, SHA-256 manifest and CI evidence tied to the same commit. No automatic production release or main merge.

The existing readiness workflow is not an installer build. Once inputs exist, implement a dedicated packaging job with these gates and retain candidate artifacts for user acceptance. Until then report BLOCKED, not delivered. A queue status alone is not sufficient evidence of real acceptance.

# T3 recovery preparation checkpoint

Windows run 52086254843 (commit b646f4949cf6f9115d2049d8be7fc04488769736) passed three fixture checks:
- Targeted source candidate selection, exclusion of non-source and sensitive-named files, manifest and SHA-256 metadata.
- Existing report cannot be overwritten.
- Missing candidate source stops without an empty report.

The same workflow also ran the existing preferences, service and Chinese settings panel offline tests. T2-C is **offline passed**, not interactive or live translation accepted.

When the original workstation is available, use `nl-desktop/recovery/Find-HistoricalTranslationSources.ps1` in PowerShell 5.1 with `-Root` pointing to the original NL development folder and `-OutputDirectory` pointing to a new local report directory. Only targeted known build locations are checked. The two output files are metadata, not source or credentials. Nothing is uploaded. The report does not prove the selected code is the actual complete accepted engine; source must be reviewed privately, including licensing and secret exclusion, before further integration. Do not upload private source to the public repository.

**T3 remains blocked**: accepted real translation engine/provider, current complete controller source and private real-provider/visual acceptance are missing. No Signal, Telegram, WhatsApp or install-package acceptance has been claimed.

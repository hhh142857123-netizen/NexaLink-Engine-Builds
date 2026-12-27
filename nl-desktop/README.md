# NexaLink desktop integration
This directory is separate from the existing TDLib engine workflow.
The current accepted Windows candidate must be reviewed before source import.
Signal first; retain the original client UI and supported integration. Telegram
and WhatsApp development is deferred. Do not place credentials, user profiles,
message databases, private keys, or unlicensed assets in this public repository.

`src/` contains reviewed, publishable source only. `ci/` contains build/test entry
points. The Windows smoke check builds and executes a small independent C# 5
program against .NET Framework WinForms. It does not launch a real client or
certify desktop integration. Real source build and interactive acceptance remain
pending until the accepted source snapshot is available.

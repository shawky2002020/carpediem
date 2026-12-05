The default rehearsal mode runs against a migrated, disposable local SQL database named `Carpediem*Test*` or `Carpediem*Rehearsal*` on the tool's explicit local server allowlist. This mode refuses hosted servers, requires the exact database name and an account GUID allowlist, and requires that allowlist to cover all three roles.

Set `CARPEDIEM_DEMO_BACKFILL_CONNECTION_STRING` locally without logging it. Put the synthetic account IDs in an untracked JSON array outside the repository. Run:

```powershell
dotnet run --project deploy/profile-photo-backfill/ProfilePhotoBackfill.csproj -- CarpediemProfileRehearsal C:/temp/synthetic-account-ids.json
```

The serializable transaction adds a metadata-free synthetic JPEG only where a photo row is absent, audits additions without photo bytes or personal details, and reports total and per-role coverage. Each synthetic account gets a deterministic procedural portrait with varied palette, facial geometry, and outfit. A SHA-256 distinctness check rejects any duplicate newly generated portrait; `DistinctGeneratedPhotos` must equal `PhotosAdded`. Existing photo rows are always preserved. Repeat the same command: `PhotosAdded` must be zero and coverage unchanged. A failed coverage check rolls back everything. Do not enable the photo rollout until coverage has been separately verified for the actual target.

For a separately authorized hosted demo rollout, use the explicit hosted mode. Supply the exact expected SQL server (including its port or instance syntax), exact database name, and the full inventory of approved synthetic account IDs. The tool refuses a mismatch or any account missing from the inventory. Without `--apply`, hosted mode performs a read-only dry run and reports coverage:

```powershell
dotnet run --project deploy/profile-photo-backfill/ProfilePhotoBackfill.csproj -- --hosted-demo '<expected-server>' '<expected-database>' C:/temp/approved-synthetic-account-ids.json
```

Only after hosted execution is authorized, repeat the exact command with a final `--apply`. This implementation task performs no hosted database reads or writes. Keep connection strings and account ID inventories outside source control and test artifacts.

Default API behavior enforces photo setup immediately. `ProfilePhotos:EnforceAfterUtc` schedules activation. The legacy JSON registration compatibility switch additionally requires `ProfilePhotos:AllowLegacyRegistration=true` and an inactive rollout; it is intended only for existing synthetic test fixtures, and must stay absent from production configuration.

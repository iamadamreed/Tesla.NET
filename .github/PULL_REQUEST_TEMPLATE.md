## Summary

<!-- Describe what changed and why. -->

## Verification

- [ ] Builds with 0 warnings on `net10.0` and `net11.0`
- [ ] `dotnet test --solution Tesla.slnx -c Release` passes
- [ ] Architecture tests pass
- [ ] `dotnet format whitespace Tesla.slnx --verify-no-changes --no-restore` passes
- [ ] `./scripts/verify-oss-hygiene.sh` passes
- [ ] User-facing changes added under `## [Unreleased]` in `CHANGELOG.md`

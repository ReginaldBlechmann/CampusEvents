# CEMS Outage Runbook and Security Incident Playbook

## Part 1: Outage and SQL recovery runbook

### Symptoms covered

- Unreachable site or HTTP `500` / `500.30` startup exceptions in `Production` on `cems-yadiel`
- SQL Server (`cems-server.database.windows.net`) connection failures, serverless auto-pause resume timeouts (`Error Number -2`), or firewall blocks
- EF Core migration mismatch (`__EFMigrationsHistory` vs model/application) or missing lookup data (`Categories`)
- Degraded or unavailable `/Events` catalog or registration workflows

### Non-destructive diagnosis and recovery sequence

1. **Check service and artifact identity:** Confirm running application state/commit (`8b6dca083740da6e3a3e6d9d15d19e2835487369`), `cems-release.sha256` artifact checksum, and `cems-yadiel` app settings (`ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__DefaultConnection`) without exposing secret values in logs or screenshots.
2. **Check database state, resume status, and migration history:** Verify `cemsdb` is online (waking/resuming serverless compute if auto-paused, as observed during the `2026-12-11` `500.30` startup timeout) and inspect `__EFMigrationsHistory` against reviewed migrations using the migration/admin identity (never leave admin credentials in runtime app settings).
3. **Inspect restricted logs:** Review Kudu `LogFiles/eventlog.xml` and `az webapp log tail --resource-group rg-cems-yadiel --name cems-yadiel` alongside HTTP status codes (`200`, `302`, `500`) while keeping connection strings, passwords, cookies, and participant data protected.
4. **Restore to an isolated/approved target if needed:** Coordinate with the DBA and key custodian to restore an authorized backup to a separate/verified database before swapping service traffic.
5. **Validate restored state:** Verify `Events`, `Registrations`, `AspNetUsers` / `AspNetUserRoles`, `Categories` (`Academic`, `Social`, `Career`), and `__EFMigrationsHistory` counts and relationships. Treat restored copies as sensitive data.
6. **Record RPO and RTO:** Document tolerated data loss (RPO) and restoration duration (RTO) with the responsible DBA/operations owner. *(Recovery rehearsal status: not yet executed in an isolated test restore.)*

## Part 2: Security incident playbook — suspected Administrator misuse

**Scenario:** An Administrator account grants itself `Organizer` membership and accesses a foreign `Event` registration roster.

1. **Detect & triage:** Review security events (`OrganizerGrant`, `AdminEventCancel`, `ForeignRosterRead`), timestamps (UTC), actor user ID, target IDs, and trace IDs.
2. **Contain:** Coordinate with the identity/security authority and application operator to revoke unauthorized role grants, disable/rotate compromised credentials, and invalidate active sessions/keys if needed.
3. **Preserve evidence:** Retain restricted audit metadata, HTTP metadata logs, and relevant change records without copying raw participant rosters into broad tickets or chats.
4. **Escalate & investigate:** Engage the security/identity owner, DBA, and data/privacy owner to assess any potential unauthorized roster viewing and follow institutional disclosure/retention rules.
5. **Recover & review:** Re-enable controlled access, confirm least-privilege SQL/role state (`cems_runtime` limited to DML, separate migration/admin accounts), and record lessons learned and follow-up actions.

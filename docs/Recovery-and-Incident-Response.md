# CEMS Outage Runbook and Security Incident Playbook

## Part 1: Outage and SQL recovery runbook

### Symptoms covered

- HTTP 500 unexpected server errors in non-Development
- SQL Server connection failures or timeouts
- EF Core migration mismatch (`__EFMigrationsHistory` vs model/application)
- Degraded or unavailable `/Events` catalog or registration workflows

### Non-destructive diagnosis and recovery sequence

1. **Check service and artifact identity:** Confirm running application version/commit, artifact checksum, and `ASPNETCORE_ENVIRONMENT` without exposing secret values.
2. **Check database connectivity and migration state:** Verify SQL Server reachability with the appropriate principal and inspect `__EFMigrationsHistory` against reviewed migrations.
3. **Inspect restricted logs:** Correlate `RequestId` / `TraceId` across HTTP logging and application logs while keeping credentials and participant rosters protected.
4. **Restore to an isolated/approved target if needed:** Coordinate with the DBA and key custodian to restore an authorized backup to a separate/verified database before swapping service traffic.
5. **Validate restored state:** Verify `Events`, `Registrations`, `AspNetUsers` / `AspNetUserRoles`, `Categories`, and `__EFMigrationsHistory` counts and relationships. Treat restored copies as sensitive data.
6. **Record RPO and RTO:** Document tolerated data loss (RPO) and restoration duration (RTO) with the responsible DBA/operations owner.

## Part 2: Security incident playbook — suspected Administrator misuse

**Scenario:** An Administrator account grants itself `Organizer` membership and accesses a foreign `Event` registration roster.

1. **Detect & triage:** Review security events (`OrganizerGrant`, `AdminEventCancel`, `ForeignRosterRead`), timestamps (UTC), actor user ID, target IDs, and trace IDs.
2. **Contain:** Coordinate with the identity/security authority and application operator to revoke unauthorized role grants, disable/rotate compromised credentials, and invalidate active sessions/keys if needed.
3. **Preserve evidence:** Retain restricted audit metadata, HTTP metadata logs, and relevant change records without copying raw participant rosters into broad tickets or chats.
4. **Escalate & investigate:** Engage the security/identity owner, DBA, and data/privacy owner to assess any potential unauthorized roster viewing and follow institutional disclosure/retention rules.
5. **Recover & review:** Re-enable controlled access, confirm least-privilege SQL/role state, and record lessons learned and follow-up actions.

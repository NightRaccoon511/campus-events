# CEMS deployment standard operating procedure

A repeatable procedure for promoting an approved CEMS release. Host-specific commands are added in Lesson 10. Do not paste secrets, connection strings or participant data into a change record.

## Stages

| Stage | Operator action | Required handoff information |
| --- | --- | --- |
| Approve | Confirm change owner, reviewer, target environment and deployment window | Approval, release commit, Release ZIP SHA-256 |
| Preflight | Confirm the SQL target identity, current migration state (`__EFMigrationsHistory`), protected configuration, service identity and a recent recovery point | Configuration and privilege references, backup decision, recovery owner |
| Change | Apply only reviewed migrations with the migration principal; deploy the approved Release artifact; set `ASPNETCORE_ENVIRONMENT=Production` through the host | Ordered steps, command / environment, change record |
| Verify | Check startup, `/Events`, Details, Login, Participant Register and Cancel, Organizer Manage, Administrator pages, and that changes persist | Smoke-test results, schema version, request IDs |
| Respond | If verification fails: decide rollback, redeploy, restore or escalation | Trigger, responsible operator, preserved evidence, communication |

## Go / no-go checklist

- [ ] CI run passed for the release commit (build, all SQL Server tests, package)
- [ ] Release ZIP SHA-256 recomputed and equal to the approved value
- [ ] Runtime and migration SQL principals are different
- [ ] No Development seed credentials in production configuration
- [ ] Data Protection key ring is stored persistently and protected
- [ ] HTTPS enforced; cookies `Secure` and `HttpOnly`
- [ ] Recent backup exists and its owner is reachable
- [ ] Migration list reviewed; no destructive change without an approved recovery plan
- [ ] Named operator for the change window

## Release record

| Field | Value |
| --- | --- |
| Source commit | `lesson-09` working tree before the Lesson 9 commit (local package, 2026-12-09) |
| CI workflow run | `CEMS CI / build-test-package`, pull request #1, commit `928c734`, passed 2026-12-09 (about 8 minutes) |
| Release ZIP SHA-256 | Local `artifacts/CampusEvents-release.zip`: `DF048EB25F2A239624B348557200019676EEF3EE75B22DE8280E493C11A38263` |
| Test result for that commit | 95/95 passed (`dotnet test -c Release`, 2026-12-09) |
| Target host and URL | Pending (Lesson 10) |
| Migration applied | Pending (Lesson 10) |
| Operator / date | Pending |

## Rules

- Never use `EnsureCreated`, or drop and recreate a production database, to get a deployment working.
- A binary rollback restores code, not rows removed by a destructive migration.
- The runtime connection must not be used as the migration administrator.

A ZIP's SHA-256 changes whenever it is rebuilt (file timestamps are part of the archive). The approved value for a deployment is the one produced by the CI run for the commit being deployed.

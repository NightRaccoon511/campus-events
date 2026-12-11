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
| Target host and URL | Azure Container Apps `cems-ecotto` (France Central): https://cems-ecotto.redcoast-4cef2f34.francecentral.azurecontainerapps.io |
| Migration applied | All three migrations (`InitialCemsCatalog`, `AddIdentityAuthentication`, `AddParticipantRegistrations`) applied to `cemsdb` on 2026-12-10 with `dotnet ef database update` (output ended with `Done.`) |
| Operator / date | Student developer, 2026-12-10 |

## Rules

- Never use `EnsureCreated`, or drop and recreate a production database, to get a deployment working.
- A binary rollback restores code, not rows removed by a destructive migration.
- The runtime connection must not be used as the migration administrator.

A ZIP's SHA-256 changes whenever it is rebuilt (file timestamps are part of the archive). The approved value for a deployment is the one produced by the CI run for the commit being deployed.

## Lesson 10 deployment procedure (as executed, 2026-12-10)

Deployment path executed: **manual provisioning in the Azure portal + GitHub-built container image**. The lesson's App Service paths (manual ZIP deploy and OIDC `cems-deploy-azure.yml`) were **not executed** because the subscription has no App Service quota (see Production-Readiness). The automated (Bicep) and agent-assisted paths were not executed.

1. Create the resource group `rg-cems-ecotto` and the budget alert.
2. Create the free Azure SQL database `cemsdb` on server `sql-cems-ecotto` in an allowed region (France Central); public endpoint, selected networks, operator client IP only.
3. Apply migrations from the solution root with the server administrator. The password is read into a variable without echo and the environment variable is removed afterwards:
   ```powershell
   $p = [System.Net.NetworkCredential]::new('', (Read-Host 'Password' -AsSecureString)).Password
   $env:ConnectionStrings__DefaultConnection = "Server=tcp:<server>.database.windows.net,1433;Initial Catalog=cemsdb;User ID=<admin>;Password=$p;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;"
   dotnet ef database update --project src\CampusEvents --startup-project src\CampusEvents
   Remove-Item Env:ConnectionStrings__DefaultConnection; Remove-Variable p
   ```
4. In the Query editor, create the runtime user:
   `CREATE USER [cems_runtime] WITH PASSWORD = '<private>'; ALTER ROLE db_datareader ADD MEMBER [cems_runtime]; ALTER ROLE db_datawriter ADD MEMBER [cems_runtime];`
5. Push the release branch. The `CEMS Container Image` workflow runs the CI job (build + SQL Server LocalDB tests) and, only if it passes, publishes `ghcr.io/nightraccoon511/campus-events:<sha>` and `:latest`.
6. Create the Container App (France Central, Consumption, logs not saved, ingress HTTPS on port 8080, min 0 / max 1 replicas) with the image above and the app settings listed in Production-Readiness.
7. Add the secret `db-connection` (runtime connection string) and reference it from `ConnectionStrings__DefaultConnection`; save as a new revision.
8. First Administrator: add secrets `admin-email` / `admin-password`, reference them from `AdminBootstrap__Email` / `AdminBootstrap__Password`, start a new revision, sign in, then remove both variables and both secrets and save a new revision.
9. Smoke test: `GET /Events` returns the catalog page; Administrator sign-in works.

**Releasing a new version (automated, from 2026-12-11):** merge to `main`. The `CEMS CD` workflow (`.github/workflows/cems-cd.yml`) runs CI, publishes the image tagged with the commit SHA and deploys it with `az containerapp update` after an OpenID Connect login, then smoke-tests `/Events`. It replaced `cems-container.yml`.

**Releasing a new version (manual, original procedure):** push to `lesson-10` or `main`, wait for `CEMS Container Image` to pass, then in Containers → Edit and deploy, save a new revision (the `latest` tag is pulled again). For a traceable release, set the image tag to the commit SHA instead of `latest`.

### Lesson 10 release record

| Field | Value |
| --- | --- |
| Source commit | `89c8a17` (branch `lesson-10`) |
| CI / image workflow | `CEMS Container Image` #1 on `89c8a17`: CI job and image job passed (9 m 2 s), 2026-12-10 |
| Local tests for that commit | 98/98 passed (`dotnet test -c Release`, SQL Server Express) |
| Image | `ghcr.io/nightraccoon511/campus-events:89c8a17…` / `:latest` |
| Live URL | https://cems-ecotto.redcoast-4cef2f34.francecentral.azurecontainerapps.io |
| Schema | `__EFMigrationsHistory` up to `AddParticipantRegistrations` |

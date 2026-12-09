# CEMS recovery runbook and incident playbook

Restored data and diagnostic output are sensitive: they contain account and registration information. Keep diagnosis at the minimum database privilege needed.

## Recovery objectives

| Objective | Value | Owner |
| --- | --- | --- |
| RPO (maximum acceptable loss of recent data) | Not approved | Instructor / institution (not assigned) |
| RTO (target time to restore usable service) | Not approved | Instructor / institution (not assigned) |

Losing recent `Registration` rows changes capacity and what participants expect, even if the application restarts normally.

## Outage runbook

### Symptom: users see "Something went wrong" (HTTP 500)

1. Note the **Reference** shown on the error page; it matches the request ID in the server logs.
2. Check which Release artifact is running (commit and SHA-256 from the SOP record).
3. Read the restricted application logs for that request ID. Do not copy exception text into public channels.
4. Check SQL connectivity with the runtime identity (read-only check).
5. Compare `__EFMigrationsHistory` with the migrations in the deployed build (`AddParticipantRegistrations` is the latest as of Lesson 9).
6. Escalate to the DBA / host operator if the database is unreachable or the schema does not match.

### Symptom: lost SQL connection or catalog unavailable

1. Confirm the host can reach the SQL Server network endpoint.
2. Confirm the runtime credential has not expired or been rotated without updating the host secret.
3. Check SQL Server service state with the DBA.
4. Do not switch the application to an administrator login to restore service.

### Symptom: migration mismatch

1. Stop promotion. Do not run `dotnet ef database update` with the runtime identity.
2. Have the migration operator compare the pending migration list with the approved release.
3. Apply only reviewed migrations through the deployment path, or roll the application back to the build that matches the schema.

### Isolated restore (authorized by the DBA / host operator)

1. Restore the chosen backup to a **separate** database, never over the live one.
2. Verify sample Events, current Registrations, Identity users and roles, Category relationships and `__EFMigrationsHistory`.
3. Record the backup point, restore target, checks run and results.
4. Decide with the owners whether and how to use the restored data.

Rehearsal status: NOT EXECUTED (no restore or tabletop recorded yet).

## Security incident playbook

Scenario: an Administrator account unexpectedly grants itself Organizer membership and then opens the registration roster of another Organizer's Event.

| Step | Action | Owner |
| --- | --- | --- |
| Detect | Review `OrganizerGrant` security events where actor ID equals target ID; review access to foreign rosters | Security / operations owner (not assigned) |
| Contain | Remove the Organizer role; force the account to sign out (rotate its security stamp) or disable it | Application Administrator under the security owner's direction |
| Preserve | Keep the bounded security events and request IDs; do not export rosters into the incident record | Security owner |
| Investigate | Establish who used the account, from where, and what data was viewed | Security owner |
| Credentials and keys | Decide whether to reset the account password, rotate secrets or the Data Protection key ring | Host security owner |
| Privacy escalation | Inform the data / privacy owner about the roster access | Security owner |
| Recover | Restore intended roles; confirm normal access works | Application Administrator |
| Review | Record causes and changes (for example, preventing self-grants) | All owners |

Notification recipients, deadlines and retention follow institutional policy; they are not decided in this document.

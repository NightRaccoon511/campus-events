SET NOCOUNT ON;

IF DB_NAME() <> N'CampusEventsDb'
BEGIN
	THROW 51000, 'Run this read-only check against CampusEventsDb.', 1;
END;

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
	THROW 51001, 'The EF Core migration history table is missing.', 1;

IF NOT EXISTS
(
	SELECT 1
	FROM dbo.__EFMigrationsHistory
	WHERE MigrationId LIKE N'%_AddIdentityAuthentication'
)
	THROW 51002, 'The AddIdentityAuthentication migration is not recorded as applied.', 1;

IF OBJECT_ID(N'dbo.AspNetRoles', N'U') IS NULL
	THROW 51003, 'The Identity roles table is missing.', 1;

IF OBJECT_ID(N'dbo.AspNetUserRoles', N'U') IS NULL
	THROW 51004, 'The Identity user-role table is missing.', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id = N'seed-organizer-001')
	THROW 51005, 'The existing seed-organizer-001 account was not found.', 1;

SELECT N'Applied Identity migration and existing Organizer account found.' AS CheckResult;

SELECT Id, DisplayName
FROM dbo.AspNetUsers
WHERE Id = N'seed-organizer-001';

SELECT Id, OrganizerId
FROM dbo.Events
WHERE OrganizerId = N'seed-organizer-001'
ORDER BY Id;

SELECT
	(SELECT COUNT_BIG(*) FROM dbo.AspNetUsers) AS UserCount,
	(SELECT COUNT_BIG(*) FROM dbo.Events) AS EventCount,
	(SELECT COUNT_BIG(*) FROM dbo.Categories) AS CategoryCount;

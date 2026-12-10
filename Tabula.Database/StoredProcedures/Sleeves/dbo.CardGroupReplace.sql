/*
    CardGroupReplace
    Replaces the cards of one of the account's games with @Groups, a JSON array of
    {"Label":"…","SizeKey":"standard","CardCount":90,"Sleeved":90}. Returns 1 when done, 0 when the game isn't theirs.
*/
CREATE PROCEDURE [dbo].[CardGroupReplace]
    @UserUniqueID UNIQUEIDENTIFIER,
    @GameID       BIGINT,
    @Groups       NVARCHAR (MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (
        SELECT 1 FROM [dbo].[Game] g
        INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
        WHERE u.[UserUniqueID] = @UserUniqueID AND g.[GameID] = @GameID)
    BEGIN
        SELECT CAST(0 AS BIT) AS [Done];
        RETURN;
    END

    BEGIN TRANSACTION;

    DELETE FROM [dbo].[CardGroup] WHERE [GameID] = @GameID;

    INSERT INTO [dbo].[CardGroup] ([GameID], [Label], [SizeKey], [CardCount], [Sleeved], [SortOrder])
    SELECT @GameID, j.[Label], j.[SizeKey], j.[CardCount], j.[Sleeved], CAST(o.[key] AS SMALLINT)
    FROM OPENJSON(@Groups) AS o
    CROSS APPLY OPENJSON(o.[value]) WITH (
        [Label]     NVARCHAR (80) '$.Label',
        [SizeKey]   VARCHAR (30)  '$.SizeKey',
        [CardCount] SMALLINT      '$.CardCount',
        [Sleeved]   SMALLINT      '$.Sleeved') AS j;

    COMMIT TRANSACTION;

    SELECT CAST(1 AS BIT) AS [Done];
END

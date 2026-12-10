/*
    RulebookSave
    Puts the rulebook PDF on one of the account's games (replacing the one before). Returns 1 when saved.
*/
CREATE PROCEDURE [dbo].[RulebookSave]
    @UserUniqueID UNIQUEIDENTIFIER,
    @GameID       BIGINT,
    @FileName     NVARCHAR (200),
    @Content      VARBINARY (MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (
        SELECT 1 FROM [dbo].[Game] g
        INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
        WHERE u.[UserUniqueID] = @UserUniqueID AND g.[GameID] = @GameID)
    BEGIN
        SELECT CAST(0 AS BIT) AS [Saved];
        RETURN;
    END

    MERGE [dbo].[Rulebook] WITH (HOLDLOCK) AS t
    USING (SELECT @GameID AS [GameID]) AS s ON t.[GameID] = s.[GameID]
    WHEN MATCHED THEN UPDATE SET [FileName] = @FileName, [Content] = @Content, [SizeBytes] = DATALENGTH(@Content), [UploadedAt] = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT ([GameID], [FileName], [Content], [SizeBytes]) VALUES (@GameID, @FileName, @Content, DATALENGTH(@Content));

    SELECT CAST(1 AS BIT) AS [Saved];
END

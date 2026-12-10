/*
    RulebookGet
    The rulebook PDF of one of the account's games (no row when there is none).
*/
CREATE PROCEDURE [dbo].[RulebookGet]
    @UserUniqueID UNIQUEIDENTIFIER,
    @GameID       BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT r.[GameID],
           r.[FileName],
           r.[Content],
           r.[SizeBytes],
           r.[UploadedAt]
    FROM [dbo].[Rulebook] r
    INNER JOIN [dbo].[Game] g ON g.[GameID] = r.[GameID]
    INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID
      AND r.[GameID] = @GameID;
END

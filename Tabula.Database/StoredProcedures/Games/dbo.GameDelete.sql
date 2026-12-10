/*
    GameDelete
    Deletes one of the account's games with its plays (their seats go with them), cards, rulebook and questions.
    Returns 1 when it was deleted, 0 when it isn't the account's.
*/
CREATE PROCEDURE [dbo].[GameDelete]
    @UserUniqueID UNIQUEIDENTIFIER,
    @GameID       BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found BIT = CASE WHEN EXISTS (
        SELECT 1 FROM [dbo].[Game] g
        INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
        WHERE u.[UserUniqueID] = @UserUniqueID AND g.[GameID] = @GameID) THEN 1 ELSE 0 END;

    IF @Found = 1
    BEGIN
        BEGIN TRANSACTION;
        DELETE FROM [dbo].[Play] WHERE [GameID] = @GameID;
        DELETE FROM [dbo].[Game] WHERE [GameID] = @GameID;
        COMMIT TRANSACTION;
    END

    SELECT @Found AS [Deleted];
END

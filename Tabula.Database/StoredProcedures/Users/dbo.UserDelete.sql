/*
    UserDelete
    Deletes an account with everything in it. The plays go first (their seats with them): they point at the games and
    the players without a cascade of their own. The games, players, sleeves and the rest go with the account through the
    cascading foreign keys.
*/
CREATE PROCEDURE [dbo].[UserDelete]
    @UserUniqueID UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UserID BIGINT = (SELECT [UserID] FROM [dbo].[User] WHERE [UserUniqueID] = @UserUniqueID);
    IF @UserID IS NULL RETURN;

    BEGIN TRANSACTION;
    DELETE FROM [dbo].[Play] WHERE [UserID] = @UserID;
    DELETE FROM [dbo].[User] WHERE [UserID] = @UserID;
    COMMIT TRANSACTION;
END

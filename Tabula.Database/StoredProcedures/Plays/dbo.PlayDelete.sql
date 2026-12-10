/*
    PlayDelete
    Deletes one of the account's plays (its players go with it). Returns 1 when deleted.
*/
CREATE PROCEDURE [dbo].[PlayDelete]
    @UserUniqueID UNIQUEIDENTIFIER,
    @PlayID       BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE p
    FROM [dbo].[Play] p
    INNER JOIN [dbo].[User] u ON u.[UserID] = p.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID
      AND p.[PlayID] = @PlayID;

    SELECT CAST(@@ROWCOUNT AS BIT) AS [Deleted];
END

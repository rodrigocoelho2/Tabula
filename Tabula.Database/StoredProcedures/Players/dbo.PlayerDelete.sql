/*
    PlayerDelete
    Deletes one of the account's players. Returns 1 when deleted; 0 when it isn't theirs or has played (the plays keep
    who played them).
*/
CREATE PROCEDURE [dbo].[PlayerDelete]
    @UserUniqueID UNIQUEIDENTIFIER,
    @PlayerID     BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE p
    FROM [dbo].[Player] p
    INNER JOIN [dbo].[User] u ON u.[UserID] = p.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID
      AND p.[PlayerID] = @PlayerID
      AND NOT EXISTS (SELECT 1 FROM [dbo].[PlaySeat] s WHERE s.[PlayerID] = p.[PlayerID]);

    SELECT CAST(@@ROWCOUNT AS BIT) AS [Deleted];
END

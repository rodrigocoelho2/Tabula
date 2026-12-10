/*
    PlayerList
    The people an account plays with, the account's own player first.
*/
CREATE PROCEDURE [dbo].[PlayerList]
    @UserUniqueID UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT p.[PlayerID],
           p.[Name],
           p.[Color],
           p.[IsMe],
           p.[CreatedAt]
    FROM [dbo].[Player] p
    INNER JOIN [dbo].[User] u ON u.[UserID] = p.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID
    ORDER BY p.[IsMe] DESC, p.[Name];
END

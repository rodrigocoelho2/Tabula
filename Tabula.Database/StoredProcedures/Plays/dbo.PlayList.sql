/*
    PlayList
    Every play of an account, newest first. The players at each one come from PlaySeatList.
*/
CREATE PROCEDURE [dbo].[PlayList]
    @UserUniqueID UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT p.[PlayID],
           p.[GameID],
           p.[PlayedOn],
           p.[Minutes],
           p.[CoopWon],
           p.[Metric],
           p.[Notes],
           p.[CreatedAt]
    FROM [dbo].[Play] p
    INNER JOIN [dbo].[User] u ON u.[UserID] = p.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID
    ORDER BY p.[PlayedOn] DESC, p.[PlayID] DESC;
END

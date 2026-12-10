/*
    PlaySeatList
    Who played every play of an account, with their scores, in seat order.
*/
CREATE PROCEDURE [dbo].[PlaySeatList]
    @UserUniqueID UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT s.[PlayID],
           s.[PlayerID],
           s.[Seat],
           s.[Score],
           s.[IsWinner],
           s.[Details]
    FROM [dbo].[PlaySeat] s
    INNER JOIN [dbo].[Play] p ON p.[PlayID] = s.[PlayID]
    INNER JOIN [dbo].[User] u ON u.[UserID] = p.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID
    ORDER BY s.[PlayID], s.[Seat];
END

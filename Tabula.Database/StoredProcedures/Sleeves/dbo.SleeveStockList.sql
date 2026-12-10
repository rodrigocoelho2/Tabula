/*
    SleeveStockList
    The loose sleeves of an account, per size, and the size of the packs it buys.
*/
CREATE PROCEDURE [dbo].[SleeveStockList]
    @UserUniqueID UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT s.[SizeKey],
           s.[OnHand],
           s.[PackSize]
    FROM [dbo].[SleeveStock] s
    INNER JOIN [dbo].[User] u ON u.[UserID] = s.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID;
END

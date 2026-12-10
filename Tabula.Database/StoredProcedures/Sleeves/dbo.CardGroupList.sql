/*
    CardGroupList
    The cards of every game of an account, per size, in the order they were typed.
*/
CREATE PROCEDURE [dbo].[CardGroupList]
    @UserUniqueID UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT c.[CardGroupID],
           c.[GameID],
           c.[Label],
           c.[SizeKey],
           c.[CardCount],
           c.[Sleeved],
           c.[SortOrder]
    FROM [dbo].[CardGroup] c
    INNER JOIN [dbo].[Game] g ON g.[GameID] = c.[GameID]
    INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID
    ORDER BY c.[GameID], c.[SortOrder], c.[CardGroupID];
END

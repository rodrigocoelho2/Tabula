/*
    RulebookDelete
    Takes the rulebook off one of the account's games (the questions asked stay).
*/
CREATE PROCEDURE [dbo].[RulebookDelete]
    @UserUniqueID UNIQUEIDENTIFIER,
    @GameID       BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE r
    FROM [dbo].[Rulebook] r
    INNER JOIN [dbo].[Game] g ON g.[GameID] = r.[GameID]
    INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID
      AND r.[GameID] = @GameID;
END

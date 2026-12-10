/*
    GameList
    Every game of an account (shelf and wishlist), with how many times it was played, the last day it was, and whether
    it has a rulebook.
*/
CREATE PROCEDURE [dbo].[GameList]
    @UserUniqueID UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT g.[GameID],
           g.[Name],
           g.[Status],
           g.[Kind],
           g.[Weight],
           g.[MinPlayers],
           g.[MaxPlayers],
           g.[MinMinutes],
           g.[MaxMinutes],
           g.[ReleaseYear],
           g.[Designer],
           g.[ScoreSheet],
           g.[Color],
           g.[BggID],
           g.[ImageUrl],
           g.[StarterKey],
           g.[Notes],
           g.[AddedAt],
           (SELECT COUNT(*) FROM [dbo].[Play] p WHERE p.[GameID] = g.[GameID]) AS [PlayCount],
           (SELECT MAX(p.[PlayedOn]) FROM [dbo].[Play] p WHERE p.[GameID] = g.[GameID]) AS [LastPlayedOn],
           CAST(CASE WHEN EXISTS (SELECT 1 FROM [dbo].[Rulebook] r WHERE r.[GameID] = g.[GameID]) THEN 1 ELSE 0 END AS BIT) AS [HasRulebook],
           (SELECT r.[FileName] FROM [dbo].[Rulebook] r WHERE r.[GameID] = g.[GameID]) AS [RulebookName]
    FROM [dbo].[Game] g
    INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
    WHERE u.[UserUniqueID] = @UserUniqueID
    ORDER BY g.[Name];
END

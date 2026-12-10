/*
    GameSave
    Adds a game (@GameID NULL) or changes one of the account's games, and returns its GameID; returns NULL when
    @GameID isn't one of the account's games. Rules (ranges, known sheet) are checked by the WebApi before it gets here.
*/
CREATE PROCEDURE [dbo].[GameSave]
    @UserUniqueID UNIQUEIDENTIFIER,
    @GameID       BIGINT = NULL,
    @Name         NVARCHAR (120),
    @Status       TINYINT,
    @Kind         TINYINT,
    @Weight       TINYINT,
    @MinPlayers   TINYINT,
    @MaxPlayers   TINYINT,
    @MinMinutes   SMALLINT,
    @MaxMinutes   SMALLINT,
    @ReleaseYear  SMALLINT = NULL,
    @Designer     NVARCHAR (200) = NULL,
    @ScoreSheet   VARCHAR (40),
    @Color        CHAR (7),
    @BggID        INT = NULL,
    @ImageUrl     NVARCHAR (400) = NULL,
    @StarterKey   VARCHAR (60) = NULL,
    @Notes        NVARCHAR (1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UserID BIGINT = (SELECT [UserID] FROM [dbo].[User] WHERE [UserUniqueID] = @UserUniqueID);
    IF @UserID IS NULL
    BEGIN
        SELECT CAST(NULL AS BIGINT) AS [GameID];
        RETURN;
    END

    IF @GameID IS NULL
    BEGIN
        INSERT INTO [dbo].[Game] ([UserID], [Name], [Status], [Kind], [Weight], [MinPlayers], [MaxPlayers], [MinMinutes], [MaxMinutes],
                                  [ReleaseYear], [Designer], [ScoreSheet], [Color], [BggID], [ImageUrl], [StarterKey], [Notes])
        VALUES (@UserID, @Name, @Status, @Kind, @Weight, @MinPlayers, @MaxPlayers, @MinMinutes, @MaxMinutes,
                @ReleaseYear, @Designer, @ScoreSheet, @Color, @BggID, @ImageUrl, @StarterKey, @Notes);

        SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [GameID];
        RETURN;
    END

    UPDATE [dbo].[Game]
    SET [Name] = @Name,
        [Status] = @Status,
        [Kind] = @Kind,
        [Weight] = @Weight,
        [MinPlayers] = @MinPlayers,
        [MaxPlayers] = @MaxPlayers,
        [MinMinutes] = @MinMinutes,
        [MaxMinutes] = @MaxMinutes,
        [ReleaseYear] = @ReleaseYear,
        [Designer] = @Designer,
        [ScoreSheet] = @ScoreSheet,
        [Color] = @Color,
        [BggID] = @BggID,
        [ImageUrl] = @ImageUrl,
        [Notes] = @Notes,
        [UpdatedAt] = SYSUTCDATETIME()
    WHERE [GameID] = @GameID
      AND [UserID] = @UserID;

    SELECT CASE WHEN @@ROWCOUNT = 1 THEN @GameID ELSE CAST(NULL AS BIGINT) END AS [GameID];
END

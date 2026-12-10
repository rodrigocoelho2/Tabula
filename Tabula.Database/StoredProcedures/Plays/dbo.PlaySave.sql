/*
    PlaySave
    Adds a play (@PlayID NULL) or replaces one, with its players: @Seats is a JSON array of
    {"PlayerID":1,"Seat":0,"Score":42,"IsWinner":true,"Details":"{\"cities\":3}"}. Returns the PlayID, or NULL when
    the game, a player or the play isn't the account's.
*/
CREATE PROCEDURE [dbo].[PlaySave]
    @UserUniqueID UNIQUEIDENTIFIER,
    @PlayID       BIGINT = NULL,
    @GameID       BIGINT,
    @PlayedOn     DATE,
    @Minutes      SMALLINT = NULL,
    @CoopWon      BIT = NULL,
    @Metric       NVARCHAR (40) = NULL,
    @Notes        NVARCHAR (500) = NULL,
    @Seats        NVARCHAR (MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UserID BIGINT = (SELECT [UserID] FROM [dbo].[User] WHERE [UserUniqueID] = @UserUniqueID);

    DECLARE @SeatRows TABLE ([PlayerID] BIGINT, [Seat] TINYINT, [Score] INT NULL, [IsWinner] BIT, [Details] NVARCHAR (400) NULL);
    INSERT INTO @SeatRows ([PlayerID], [Seat], [Score], [IsWinner], [Details])
    SELECT j.[PlayerID], j.[Seat], j.[Score], ISNULL(j.[IsWinner], 0), j.[Details]
    FROM OPENJSON(@Seats) WITH (
        [PlayerID] BIGINT         '$.PlayerID',
        [Seat]     TINYINT        '$.Seat',
        [Score]    INT            '$.Score',
        [IsWinner] BIT            '$.IsWinner',
        [Details]  NVARCHAR (400) '$.Details') AS j;

    IF @UserID IS NULL
       OR NOT EXISTS (SELECT 1 FROM [dbo].[Game] WHERE [GameID] = @GameID AND [UserID] = @UserID)
       OR EXISTS (SELECT 1 FROM @SeatRows s WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Player] p WHERE p.[PlayerID] = s.[PlayerID] AND p.[UserID] = @UserID))
       OR (@PlayID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[Play] WHERE [PlayID] = @PlayID AND [UserID] = @UserID))
    BEGIN
        SELECT CAST(NULL AS BIGINT) AS [PlayID];
        RETURN;
    END

    BEGIN TRANSACTION;

    IF @PlayID IS NULL
    BEGIN
        INSERT INTO [dbo].[Play] ([UserID], [GameID], [PlayedOn], [Minutes], [CoopWon], [Metric], [Notes])
        VALUES (@UserID, @GameID, @PlayedOn, @Minutes, @CoopWon, @Metric, @Notes);
        SET @PlayID = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE [dbo].[Play]
        SET [GameID] = @GameID, [PlayedOn] = @PlayedOn, [Minutes] = @Minutes, [CoopWon] = @CoopWon, [Metric] = @Metric, [Notes] = @Notes
        WHERE [PlayID] = @PlayID;
        DELETE FROM [dbo].[PlaySeat] WHERE [PlayID] = @PlayID;
    END

    INSERT INTO [dbo].[PlaySeat] ([PlayID], [PlayerID], [Seat], [Score], [IsWinner], [Details])
    SELECT @PlayID, s.[PlayerID], s.[Seat], s.[Score], s.[IsWinner], s.[Details]
    FROM @SeatRows s;

    COMMIT TRANSACTION;

    SELECT @PlayID AS [PlayID];
END

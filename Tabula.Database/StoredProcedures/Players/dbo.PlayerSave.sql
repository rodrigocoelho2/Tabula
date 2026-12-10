/*
    PlayerSave
    Adds a player (@PlayerID NULL) or changes one, and returns its PlayerID. Returns NULL when another player of the
    account already has that name, or @PlayerID isn't theirs. Setting @IsMe makes it the account's own player (only one
    can be).
*/
CREATE PROCEDURE [dbo].[PlayerSave]
    @UserUniqueID UNIQUEIDENTIFIER,
    @PlayerID     BIGINT = NULL,
    @Name         NVARCHAR (40),
    @Color        CHAR (7),
    @IsMe         BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

    DECLARE @UserID BIGINT = (SELECT [UserID] FROM [dbo].[User] WHERE [UserUniqueID] = @UserUniqueID);
    DECLARE @Result BIGINT = NULL;

    BEGIN TRANSACTION;

    IF @UserID IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM [dbo].[Player] WITH (UPDLOCK, HOLDLOCK)
                       WHERE [UserID] = @UserID AND [Name] = @Name AND (@PlayerID IS NULL OR [PlayerID] <> @PlayerID))
    BEGIN
        IF @PlayerID IS NULL
        BEGIN
            INSERT INTO [dbo].[Player] ([UserID], [Name], [Color], [IsMe]) VALUES (@UserID, @Name, @Color, @IsMe);
            SET @Result = SCOPE_IDENTITY();
        END
        ELSE
        BEGIN
            UPDATE [dbo].[Player] SET [Name] = @Name, [Color] = @Color, [IsMe] = @IsMe
            WHERE [PlayerID] = @PlayerID AND [UserID] = @UserID;
            IF @@ROWCOUNT = 1 SET @Result = @PlayerID;
        END

        IF @Result IS NOT NULL AND @IsMe = 1
            UPDATE [dbo].[Player] SET [IsMe] = 0 WHERE [UserID] = @UserID AND [PlayerID] <> @Result AND [IsMe] = 1;
    END

    COMMIT TRANSACTION;

    SELECT @Result AS [PlayerID];
END

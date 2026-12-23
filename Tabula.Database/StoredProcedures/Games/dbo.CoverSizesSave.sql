/*
    CoverSizesSave
    Keeps the two smaller copies of a picture (made by the app from the original), for an account that has a game with
    that picture. Returns 1 when saved, 0 when the account has no such game or the picture isn't kept yet.
*/
CREATE PROCEDURE [dbo].[CoverSizesSave]
    @UserUniqueID UNIQUEIDENTIFIER,
    @SourceUrl    NVARCHAR (400),
    @Thumb        VARBINARY (MAX),
    @ThumbType    VARCHAR (60),
    @Banner       VARBINARY (MAX),
    @BannerType   VARCHAR (60)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (
        SELECT 1 FROM [dbo].[Game] g
        INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
        WHERE u.[UserUniqueID] = @UserUniqueID AND g.[ImageUrl] = @SourceUrl)
    BEGIN
        SELECT CAST(0 AS BIT) AS [Saved];
        RETURN;
    END

    UPDATE [dbo].[Cover]
    SET [Thumb] = @Thumb, [ThumbType] = @ThumbType, [Banner] = @Banner, [BannerType] = @BannerType
    WHERE [UrlHash] = HASHBYTES('SHA2_256', @SourceUrl);

    SELECT CAST(IIF(@@ROWCOUNT > 0, 1, 0) AS BIT) AS [Saved];
END

/*
    CoverGet
    The picture at an address, in the size asked (1 thumb, 2 banner, anything else the original), for an account that has
    a game with that picture. Always one row: Allowed = 0 when none of the account's games uses the address; Content is
    NULL when the picture hasn't been downloaded yet; Exact = 0 when the smaller copy isn't made yet and the original
    comes instead.
*/
CREATE PROCEDURE [dbo].[CoverGet]
    @UserUniqueID UNIQUEIDENTIFIER,
    @SourceUrl    NVARCHAR (400),
    @Size         TINYINT
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    DECLARE @Allowed BIT = CASE WHEN EXISTS (
        SELECT 1 FROM [dbo].[Game] g
        INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
        WHERE u.[UserUniqueID] = @UserUniqueID AND g.[ImageUrl] = @SourceUrl) THEN 1 ELSE 0 END;

    SELECT @Allowed AS [Allowed],
           CASE WHEN @Allowed = 0 THEN NULL
                WHEN @Size = 1 THEN COALESCE(c.[Thumb], c.[Original])
                WHEN @Size = 2 THEN COALESCE(c.[Banner], c.[Original])
                ELSE c.[Original] END AS [Content],
           CASE WHEN @Size = 1 AND c.[Thumb] IS NOT NULL THEN c.[ThumbType]
                WHEN @Size = 2 AND c.[Banner] IS NOT NULL THEN c.[BannerType]
                ELSE c.[OriginalType] END AS [ContentType],
           CAST(CASE WHEN @Size = 1 THEN IIF(c.[Thumb] IS NULL, 0, 1)
                     WHEN @Size = 2 THEN IIF(c.[Banner] IS NULL, 0, 1)
                     ELSE 1 END AS BIT) AS [Exact]
    FROM (SELECT 1 AS [One]) AS d
    LEFT JOIN [dbo].[Cover] c ON c.[UrlHash] = HASHBYTES('SHA2_256', @SourceUrl);
END

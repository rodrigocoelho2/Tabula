/*
    CoverSave
    Keeps the picture downloaded from an address (replacing what was kept for it, smaller copies included).
*/
CREATE PROCEDURE [dbo].[CoverSave]
    @SourceUrl    NVARCHAR (400),
    @Original     VARBINARY (MAX),
    @OriginalType VARCHAR (60)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    MERGE [dbo].[Cover] WITH (HOLDLOCK) AS t
    USING (SELECT HASHBYTES('SHA2_256', @SourceUrl) AS [UrlHash]) AS s ON t.[UrlHash] = s.[UrlHash]
    WHEN MATCHED THEN UPDATE SET [Original] = @Original, [OriginalType] = @OriginalType, [Thumb] = NULL, [ThumbType] = NULL,
        [Banner] = NULL, [BannerType] = NULL, [FetchedAt] = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT ([UrlHash], [SourceUrl], [Original], [OriginalType])
        VALUES (s.[UrlHash], @SourceUrl, @Original, @OriginalType);
END

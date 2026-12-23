CREATE TABLE [dbo].[Cover]
(
    [UrlHash]      BINARY (32)     NOT NULL,
    [SourceUrl]    NVARCHAR (400)  NOT NULL,
    [Original]     VARBINARY (MAX) NOT NULL,
    [OriginalType] VARCHAR (60)    NOT NULL,
    [Thumb]        VARBINARY (MAX) NULL,
    [ThumbType]    VARCHAR (60)    NULL,
    [Banner]       VARBINARY (MAX) NULL,
    [BannerType]   VARCHAR (60)    NULL,
    [FetchedAt]    DATETIME2 (3)   NOT NULL CONSTRAINT [DF_Cover_FetchedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Cover] PRIMARY KEY CLUSTERED ([UrlHash] ASC)
);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'A game''s picture, kept on the server so it is fetched from BoardGameGeek (or wherever the address points) only once: the picture as downloaded, and the two smaller copies the app makes from it (Thumb for the shelf and tiles, Banner for the game''s page). Keyed by the SHA-256 of the address, so games sharing a picture share the row.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Cover';

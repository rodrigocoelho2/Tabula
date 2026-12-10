CREATE TABLE [dbo].[Rulebook]
(
    [GameID]     BIGINT          NOT NULL,
    [FileName]   NVARCHAR (200)  NOT NULL,
    [Content]    VARBINARY (MAX) NOT NULL,
    [SizeBytes]  INT             NOT NULL,
    [UploadedAt] DATETIME2 (3)   NOT NULL CONSTRAINT [DF_Rulebook_UploadedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Rulebook] PRIMARY KEY CLUSTERED ([GameID] ASC),
    CONSTRAINT [FK_Rulebook_Game] FOREIGN KEY ([GameID]) REFERENCES [dbo].[Game] ([GameID]) ON DELETE CASCADE
);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'The rulebook of a game, as the PDF that was uploaded (one per game; a new one replaces it). The rules assistant sends it to Gemini with each question.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Rulebook';

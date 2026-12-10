CREATE TABLE [dbo].[Game]
(
    [GameID]      BIGINT          IDENTITY (1, 1) NOT NULL,
    [UserID]      BIGINT          NOT NULL,
    [Name]        NVARCHAR (120)  NOT NULL,
    [Status]      TINYINT         NOT NULL CONSTRAINT [DF_Game_Status] DEFAULT (1),
    [Kind]        TINYINT         NOT NULL CONSTRAINT [DF_Game_Kind] DEFAULT (1),
    [Weight]      TINYINT         NOT NULL CONSTRAINT [DF_Game_Weight] DEFAULT (2),
    [MinPlayers]  TINYINT         NOT NULL,
    [MaxPlayers]  TINYINT         NOT NULL,
    [MinMinutes]  SMALLINT        NOT NULL,
    [MaxMinutes]  SMALLINT        NOT NULL,
    [ReleaseYear] SMALLINT        NULL,
    [Designer]    NVARCHAR (200)  NULL,
    [ScoreSheet]  VARCHAR (40)    NOT NULL,
    [Color]       CHAR (7)        NOT NULL,
    [BggID]       INT             NULL,
    [ImageUrl]    NVARCHAR (400)  NULL,
    [StarterKey]  VARCHAR (60)    NULL,
    [Notes]       NVARCHAR (1000) NULL,
    [AddedAt]     DATETIME2 (3)   NOT NULL CONSTRAINT [DF_Game_AddedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt]   DATETIME2 (3)   NOT NULL CONSTRAINT [DF_Game_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Game] PRIMARY KEY CLUSTERED ([GameID] ASC),
    CONSTRAINT [FK_Game_User] FOREIGN KEY ([UserID]) REFERENCES [dbo].[User] ([UserID]) ON DELETE CASCADE
);
GO

CREATE NONCLUSTERED INDEX [IX_Game_UserID]
    ON [dbo].[Game] ([UserID] ASC, [Status] ASC);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'A board game on someone''s shelf or wishlist. Status is GameStatus (1 owned, 2 wishlist), Kind is GameKind (1 competitive, 2 cooperative), Weight is GameWeight (1 light, 2 medium, 3 heavy). ScoreSheet is the key of how a play is counted (Tabula.Library.Scoring.ScoreSheets). Color is the colour of its tile when there is no picture. BggID / ImageUrl come from BoardGameGeek when it''s linked. StarterKey is the starter game it was made from (Tabula.Library.Games.StarterShelf), if any.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Game';

CREATE TABLE [dbo].[CardGroup]
(
    [CardGroupID] BIGINT        IDENTITY (1, 1) NOT NULL,
    [GameID]      BIGINT        NOT NULL,
    [Label]       NVARCHAR (80) NOT NULL,
    [SizeKey]     VARCHAR (30)  NOT NULL,
    [CardCount]   SMALLINT      NOT NULL,
    [Sleeved]     SMALLINT      NOT NULL CONSTRAINT [DF_CardGroup_Sleeved] DEFAULT (0),
    [SortOrder]   SMALLINT      NOT NULL CONSTRAINT [DF_CardGroup_SortOrder] DEFAULT (0),
    CONSTRAINT [PK_CardGroup] PRIMARY KEY CLUSTERED ([CardGroupID] ASC),
    CONSTRAINT [FK_CardGroup_Game] FOREIGN KEY ([GameID]) REFERENCES [dbo].[Game] ([GameID]) ON DELETE CASCADE
);
GO

CREATE NONCLUSTERED INDEX [IX_CardGroup_GameID]
    ON [dbo].[CardGroup] ([GameID] ASC);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'The cards of one size in a game, for the sleeves: SizeKey is a key of Tabula.Library.Sleeves.SleeveSizes ("unknown" = not measured yet), CardCount how many there are, Sleeved how many already have a sleeve.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'CardGroup';

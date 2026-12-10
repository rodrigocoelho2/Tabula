CREATE TABLE [dbo].[SleeveStock]
(
    [UserID]   BIGINT       NOT NULL,
    [SizeKey]  VARCHAR (30) NOT NULL,
    [OnHand]   INT          NOT NULL CONSTRAINT [DF_SleeveStock_OnHand] DEFAULT (0),
    [PackSize] SMALLINT     NOT NULL CONSTRAINT [DF_SleeveStock_PackSize] DEFAULT (100),
    CONSTRAINT [PK_SleeveStock] PRIMARY KEY CLUSTERED ([UserID] ASC, [SizeKey] ASC),
    CONSTRAINT [FK_SleeveStock_User] FOREIGN KEY ([UserID]) REFERENCES [dbo].[User] ([UserID]) ON DELETE CASCADE
);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'Loose sleeves in the drawer, per size (OnHand), and how many come in the packs that person buys (PackSize), for the shopping list.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SleeveStock';

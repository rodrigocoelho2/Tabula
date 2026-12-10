CREATE TABLE [dbo].[Play]
(
    [PlayID]    BIGINT        IDENTITY (1, 1) NOT NULL,
    [UserID]    BIGINT        NOT NULL,
    [GameID]    BIGINT        NOT NULL,
    [PlayedOn]  DATE          NOT NULL,
    [Minutes]   SMALLINT      NULL,
    [CoopWon]   BIT           NULL,
    [Metric]    NVARCHAR (40) NULL,
    [Notes]     NVARCHAR (500) NULL,
    [CreatedAt] DATETIME2 (3) NOT NULL CONSTRAINT [DF_Play_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Play] PRIMARY KEY CLUSTERED ([PlayID] ASC),
    CONSTRAINT [FK_Play_User] FOREIGN KEY ([UserID]) REFERENCES [dbo].[User] ([UserID]) ON DELETE CASCADE,
    -- No cascade from the game (SQL Server allows one cascade path): GameDelete removes the plays first.
    CONSTRAINT [FK_Play_Game] FOREIGN KEY ([GameID]) REFERENCES [dbo].[Game] ([GameID])
);
GO

CREATE NONCLUSTERED INDEX [IX_Play_UserID]
    ON [dbo].[Play] ([UserID] ASC, [PlayedOn] DESC);
GO

CREATE NONCLUSTERED INDEX [IX_Play_GameID]
    ON [dbo].[Play] ([GameID] ASC);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'One game played: the day, how long it took (Minutes, NULL = not said) and notes. For a cooperative game, CoopWon says whether the table won and Metric keeps the number or word of its sheet (kings defeated, the airport). Who played, and their scores, are in PlaySeat.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Play';

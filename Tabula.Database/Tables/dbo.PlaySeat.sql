CREATE TABLE [dbo].[PlaySeat]
(
    [PlaySeatID] BIGINT         IDENTITY (1, 1) NOT NULL,
    [PlayID]     BIGINT         NOT NULL,
    [PlayerID]   BIGINT         NOT NULL,
    [Seat]       TINYINT        NOT NULL,
    [Score]      INT            NULL,
    [IsWinner]   BIT            NOT NULL CONSTRAINT [DF_PlaySeat_IsWinner] DEFAULT (0),
    [Details]    NVARCHAR (400) NULL,
    CONSTRAINT [PK_PlaySeat] PRIMARY KEY CLUSTERED ([PlaySeatID] ASC),
    CONSTRAINT [FK_PlaySeat_Play] FOREIGN KEY ([PlayID]) REFERENCES [dbo].[Play] ([PlayID]) ON DELETE CASCADE,
    -- No cascade from the player: a player who is in plays can't be deleted (PlayerDelete refuses).
    CONSTRAINT [FK_PlaySeat_Player] FOREIGN KEY ([PlayerID]) REFERENCES [dbo].[Player] ([PlayerID]),
    CONSTRAINT [UQ_PlaySeat_Player] UNIQUE NONCLUSTERED ([PlayID] ASC, [PlayerID] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_PlaySeat_PlayerID]
    ON [dbo].[PlaySeat] ([PlayerID] ASC);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'A player at one play: their total (Score, NULL on a winner-only or cooperative sheet), whether they won (several can, on a tie) and the numbers of each category of the score sheet as JSON (Details, {"cities":3,…}).',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PlaySeat';

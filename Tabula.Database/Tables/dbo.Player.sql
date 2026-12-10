CREATE TABLE [dbo].[Player]
(
    [PlayerID]  BIGINT        IDENTITY (1, 1) NOT NULL,
    [UserID]    BIGINT        NOT NULL,
    [Name]      NVARCHAR (40) COLLATE Latin1_General_CI_AS NOT NULL,
    [Color]     CHAR (7)      NOT NULL,
    [IsMe]      BIT           NOT NULL CONSTRAINT [DF_Player_IsMe] DEFAULT (0),
    [CreatedAt] DATETIME2 (3) NOT NULL CONSTRAINT [DF_Player_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Player] PRIMARY KEY CLUSTERED ([PlayerID] ASC),
    CONSTRAINT [FK_Player_User] FOREIGN KEY ([UserID]) REFERENCES [dbo].[User] ([UserID]) ON DELETE CASCADE,
    CONSTRAINT [UQ_Player_Name] UNIQUE NONCLUSTERED ([UserID] ASC, [Name] ASC)
);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'The people an account plays with (they don''t need an account). One of them IsMe: the account''s owner at the table, for "your wins" and the head-to-head. Color is their colour in the scores and charts.',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Player';

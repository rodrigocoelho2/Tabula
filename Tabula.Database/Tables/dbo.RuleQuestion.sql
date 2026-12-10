CREATE TABLE [dbo].[RuleQuestion]
(
    [RuleQuestionID] BIGINT          IDENTITY (1, 1) NOT NULL,
    [GameID]         BIGINT          NOT NULL,
    [Question]       NVARCHAR (1000) NOT NULL,
    [Answer]         NVARCHAR (MAX)  NOT NULL,
    [Sources]        NVARCHAR (1000) NULL,
    [AskedAt]        DATETIME2 (3)   NOT NULL CONSTRAINT [DF_RuleQuestion_AskedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_RuleQuestion] PRIMARY KEY CLUSTERED ([RuleQuestionID] ASC),
    CONSTRAINT [FK_RuleQuestion_Game] FOREIGN KEY ([GameID]) REFERENCES [dbo].[Game] ([GameID]) ON DELETE CASCADE
);
GO

CREATE NONCLUSTERED INDEX [IX_RuleQuestion_GameID]
    ON [dbo].[RuleQuestion] ([GameID] ASC, [AskedAt] DESC);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'Questions asked about a game''s rules and the answers the AI gave from its rulebook. Sources is a JSON list of where in the rulebook the answer comes from ([{"page":12,"section":"End of turn"}]).',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'RuleQuestion';

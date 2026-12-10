/*
    RuleQuestionSave
    Keeps a question about one of the account's games and the answer it got. Returns its id (NULL when the game isn't
    theirs).
*/
CREATE PROCEDURE [dbo].[RuleQuestionSave]
    @UserUniqueID UNIQUEIDENTIFIER,
    @GameID       BIGINT,
    @Question     NVARCHAR (1000),
    @Answer       NVARCHAR (MAX),
    @Sources      NVARCHAR (1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (
        SELECT 1 FROM [dbo].[Game] g
        INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
        WHERE u.[UserUniqueID] = @UserUniqueID AND g.[GameID] = @GameID)
    BEGIN
        SELECT CAST(NULL AS BIGINT) AS [RuleQuestionID];
        RETURN;
    END

    INSERT INTO [dbo].[RuleQuestion] ([GameID], [Question], [Answer], [Sources])
    VALUES (@GameID, @Question, @Answer, @Sources);

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [RuleQuestionID];
END

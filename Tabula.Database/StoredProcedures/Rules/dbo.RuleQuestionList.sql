/*
    RuleQuestionList
    The latest questions asked about one of the account's games (@Take at most), oldest of them first.
*/
CREATE PROCEDURE [dbo].[RuleQuestionList]
    @UserUniqueID UNIQUEIDENTIFIER,
    @GameID       BIGINT,
    @Take         INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT q.[RuleQuestionID],
           q.[GameID],
           q.[Question],
           q.[Answer],
           q.[Sources],
           q.[AskedAt]
    FROM (
        SELECT TOP (@Take) r.*
        FROM [dbo].[RuleQuestion] r
        INNER JOIN [dbo].[Game] g ON g.[GameID] = r.[GameID]
        INNER JOIN [dbo].[User] u ON u.[UserID] = g.[UserID]
        WHERE u.[UserUniqueID] = @UserUniqueID
          AND r.[GameID] = @GameID
        ORDER BY r.[AskedAt] DESC, r.[RuleQuestionID] DESC
    ) q
    ORDER BY q.[AskedAt], q.[RuleQuestionID];
END

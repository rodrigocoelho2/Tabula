/*
    SleeveStockSave
    Sets how many loose sleeves of a size an account has and how many come in a pack.
*/
CREATE PROCEDURE [dbo].[SleeveStockSave]
    @UserUniqueID UNIQUEIDENTIFIER,
    @SizeKey      VARCHAR (30),
    @OnHand       INT,
    @PackSize     SMALLINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UserID BIGINT = (SELECT [UserID] FROM [dbo].[User] WHERE [UserUniqueID] = @UserUniqueID);
    IF @UserID IS NULL RETURN;

    MERGE [dbo].[SleeveStock] WITH (HOLDLOCK) AS t
    USING (SELECT @UserID AS [UserID], @SizeKey AS [SizeKey]) AS s
        ON t.[UserID] = s.[UserID] AND t.[SizeKey] = s.[SizeKey]
    WHEN MATCHED THEN UPDATE SET [OnHand] = @OnHand, [PackSize] = @PackSize
    WHEN NOT MATCHED THEN INSERT ([UserID], [SizeKey], [OnHand], [PackSize]) VALUES (@UserID, @SizeKey, @OnHand, @PackSize);
END

/*
    UserSetAccent
    Saves the colour theme an account picked in Settings (the WebApi only sends known keys).
*/
CREATE PROCEDURE [dbo].[UserSetAccent]
    @UserUniqueID UNIQUEIDENTIFIER,
    @Accent       VARCHAR (20)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [dbo].[User]
    SET [Accent] = @Accent
    WHERE [UserUniqueID] = @UserUniqueID;
END

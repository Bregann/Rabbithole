namespace Rabbithole.Domain.Interfaces.Helpers.Auth
{
    /// <summary>The signed-in user's id and username, read from the JWT claims</summary>
    public interface IUserContextHelper
    {
        int GetUserId();
        string GetUsername();
    }
}

namespace Project.Api.Entities;

public static class ActionName
{
    public static class Login
    {
        public const string Success = "Login.Success";
        public const string Failed = "Login.Failed";
        public const string LockedOut = "Login.LockedOut";
    }

    public const string Logout = "Logout";

    public static class Access
    {
        public const string Denied = "Access.Denied";
    }

    public static class Account
    {
        public const string Blocked = "Account.Blocked";
        public const string Unblocked = "Account.Unblocked";
    }
}

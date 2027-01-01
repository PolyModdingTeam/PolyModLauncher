namespace PolyModLauncher.Net;

public sealed class BackendException : Exception
{
    public int StatusCode { get; }

    public BackendException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}

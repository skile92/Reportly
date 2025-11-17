namespace Reportly.Infrastructure;

public class DomainErrorException : Exception
{
    public DomainErrorException(string message) : base(message)
    {
    }
}

using System;

namespace Server;

public class UnknowDomainNameException : Exception
{
    public UnknowDomainNameException() {}

    public UnknowDomainNameException(string message) : base(message) {}
}
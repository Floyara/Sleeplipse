using System;

namespace Sleeplipse;

/// <summary>Windows refused to shut down, sleep or hibernate. The message is shown to the user.</summary>
internal sealed class PowerException : Exception
{
    public PowerException(string message) : base(message) { }

    public PowerException(string message, Exception inner) : base(message, inner) { }
}

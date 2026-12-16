using CleanArch.Application.Common.Interfaces;

namespace CleanArch.Web.Services;

public sealed class SystemDateTime : IDateTime
{
    public DateTime UtcNow => DateTime.UtcNow;
}

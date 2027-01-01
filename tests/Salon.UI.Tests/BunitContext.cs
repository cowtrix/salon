using Microsoft.Extensions.DependencyInjection;

namespace Salon.UI.Tests;

/// <summary>
/// bUnit's context with what every part of the page that sends a move or may lack a service is given, as the host
/// registers it for each person. It takes bUnit's name so that every test of this namespace has it.
/// </summary>
public class BunitContext : Bunit.BunitContext
{
    public BunitContext() => Services.AddSingleton<SentMoves>().AddScoped<OptionalParts>().AddScoped<Components.WorkIndex>();
}

using Microsoft.Extensions.DependencyInjection;

namespace Salon.UI.Tests;

/// <summary>
/// bUnit's context with what every part of the page that sends a move is given, as the host registers it for each
/// person. It takes bUnit's name so that every test of this namespace has it.
/// </summary>
public class BunitContext : Bunit.BunitContext
{
    public BunitContext() => Services.AddSingleton<SentMoves>();
}

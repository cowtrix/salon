using System.Runtime.CompilerServices;
using Salon.Core;
using Salon.Engine;

namespace Salon.Eval.Tests;

/// <summary>Stands in for the program, which gives the loader of configurations the providers it registers.</summary>
internal static class RegisteredProvidersSetup
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register() => ConfigLoader.Register(new RegisteredProviders(
    [
        new("claude-code", [".claude/**"], ["claude-"], false),
        new("codex", [".codex/**"], [], false),
        new("fake", [], [], true),
    ]));
}

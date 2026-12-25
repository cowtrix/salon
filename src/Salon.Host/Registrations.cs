using Microsoft.Extensions.DependencyInjection;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

// What a program registers for the server it has HostApp build, beside the source control and the clock.

/// <summary>Salon's data folder, where each repository's Desk keeps its conversation. A server with none has no Desk.</summary>
public sealed record DataFolder(string Path);

/// <summary>
/// Whether a folder holds a repository, as far as can be told without asking source control. A server with none
/// asks whether the folder holds a <c>.git</c>.
/// </summary>
public delegate bool RepositoryMark(string folder);

/// <summary>The machine's queue for memory and processors, as kept in a data folder. A server with a data folder needs one.</summary>
public delegate ResourceQueue QueueMaker(string dataFolder);

/// <summary>
/// The port of the listener that phones reach, where reach is on. A server told none takes <see cref="Reach.Port"/>.
/// </summary>
public sealed record ReachPort(int Number);

/// <summary>Where a server's log goes.</summary>
public delegate void ServerLogging(ILoggingBuilder logging);

/// <summary>
/// The commands a server is given. The page's <see cref="ITaskCommands"/> are the server's wrapping of these, so
/// they are not registered as that. A server with none only shows.
/// </summary>
public sealed record ServedCommands(ITaskCommands Commands);

public static class ServedRegistrations
{
    /// <summary>Registers the commands, and what of the server's own work they can do for plans.</summary>
    public static IServiceCollection AddServedCommands(this IServiceCollection services, ITaskCommands commands)
    {
        services.AddSingleton(new ServedCommands(commands));
        if (commands is IPlanCommands plans)
        {
            services.AddSingleton(plans);
        }

        if (commands is IPlanTaskEnding ending)
        {
            services.AddSingleton(ending);
        }

        return services;
    }
}

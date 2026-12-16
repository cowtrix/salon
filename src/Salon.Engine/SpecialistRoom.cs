using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// One active Specialist as the engine sees it: where its conversation and notes are kept on the machine, what a
/// session of it is told, and its tools. It gives no turn: whoever gives one first asks
/// <see cref="SpendingLimit.NewWorkRefusal"/>.
/// </summary>
public sealed class SpecialistRoom
{
    public const string FolderName = "specialists";

    private readonly TimeProvider _time;
    private readonly SpecialistListeners _listeners;
    private readonly IRepository _repository;
    private readonly SpecialistDispatch _dispatch;

    /// <exception cref="SalonSetupException">Nothing may run on the Specialist on this machine.</exception>
    internal SpecialistRoom(
        string dataFolder, string repository, string repositoryRoot, string name, string model, ISourceControl sourceControl,
        TimeProvider time, SalonConfig? config, SpecialistLaunching? launching)
    {
        _time = time;
        var opened = SourceRepositories.OpenOrThrow(sourceControl, repositoryRoot);
        var standing = new SpecialistActivations(dataFolder).Look(opened, name);
        if (standing.Effective is not { } grant)
        {
            var why = !standing.Active ? "It is not active." : $"Its committed definition does not hold. {string.Join(" ", standing.Problems)}".TrimEnd();
            throw new SalonSetupException(SetupError.NothingToActOn, $"Nothing may run on the Specialist {standing.Name} on this machine. {why}");
        }

        Name = grant.Definition.Name;
        var folder = Folder(dataFolder, repository, Name);
        var head = opened.Head();
        var plans = opened.ListFilesAt(head, Plans.Folder)
            .Where(path => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && !PlanFiles.IsFinished(path))
            .Where(path => SpecialistAgent.Holds(opened.ReadFileAt(head, path)?.TrimStart('﻿') ?? "", Name))
            .Order(StringComparer.Ordinal)
            .ToList();
        var checkout = opened.MainRootFolder;
        _listeners = new SpecialistListeners(dataFolder, time);
        _repository = opened;
        _dispatch = new SpecialistDispatch(folder, Name, opened, launching, time);
        var listening = _listeners.Inspect(opened, Name).Rules;
        Settings = new ConversationSettings(
            folder, checkout, model, SpecialistAgent.Standing(repository, checkout, grant, listening, plans, NotesText(folder)), config?.CompressAt);
    }

    /// <summary>The name as the definition writes it.</summary>
    public string Name { get; }

    public ConversationSettings Settings { get; }

    /// <summary>
    /// Where a Specialist's conversation and notes are kept. The repository's key and the name are its whole identity,
    /// so they outlast any change to the definition. Names that differ only in case are one.
    /// </summary>
    public static string Folder(string dataFolder, string repository, string name) =>
        Path.Combine(dataFolder, FolderName, repository, name.ToLowerInvariant());

    /// <summary>The Specialist's tools for one turn.</summary>
    public IStepTools Tools(ConversationHost host) => new SpecialistTools(this, host);

    private DeskNotes Notes(string folder) => DeskNotes.OfSpecialist(folder, Name, _time);

    private string NotesText(string folder)
    {
        try
        {
            var notes = Notes(folder);
            return notes.Read().Count == 0 ? "" : notes.Render(DeskRoom.NotesLimit);
        }
        catch (DeskNotesException e)
        {
            return $"Your notes could not be read: {e.Message.ReplaceLineEndings(" ")}";
        }
    }

    private sealed class SpecialistTools(SpecialistRoom room, ConversationHost host) : IStepTools
    {
        public IReadOnlyList<string> Names => SpecialistAgent.Tools;

        public async Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
        {
            var given = string.Join(" | ", select.Select(s => s.ReplaceLineEndings(" ")));
            host.Record(room.Settings, new TurnToolCall
            {
                Turn = ConversationHost.Read(room.Settings.Directory).OpenTurn ?? 0,
                Name = tool.Length <= 40 ? tool : tool[..40],
                Input = given.Length <= 500 ? given : given[..500],
            });
            if (tool == SpecialistAgent.StartTask && select.Count == 4)
            {
                var (done, message) = await room._dispatch.DispatchAsync(select[0], select[1], select[2], select[3] == "yes", cancellationToken);
                return done ? new(message, null) : Refused(message);
            }

            return tool switch
            {
                SpecialistAgent.OwnTasks when select.Count == 0 => new(room._dispatch.Own(), null),
                Desk.Note when select.Count is 2 or 3 =>
                    DeskRoom.KeepNote(room.Notes(room.Settings.Directory), select[0], select[1], select.Count == 3 ? select[2] : "", _ => null),
                SpecialistListening.Tool when select.Count == 6 => Listeners(select),
                Desk.Note or SpecialistListening.Tool or SpecialistAgent.StartTask or SpecialistAgent.OwnTasks => Refused("That is not how this tool is called."),
                _ => Refused("There is no such tool."),
            };
        }

        private static ToolCallResult Refused(string why) => new($"Refused: {why}", null, Refused: true);

        private ToolCallResult Listeners(IReadOnlyList<string> select)
        {
            var other = select[1].Trim();
            if (other.Length > 0 && !string.Equals(other, room.Name, StringComparison.OrdinalIgnoreCase))
            {
                return Refused("A Specialist inspects and edits its own listeners only.");
            }

            try
            {
                return room._listeners.Call(room._repository, room.Name, $"the Specialist {room.Name}", select);
            }
            catch (Exception e) when (e is SpecialistActivationException or SourceControlException)
            {
                return Refused($"The listeners could not be read or kept: {e.Message}");
            }
        }
    }
}

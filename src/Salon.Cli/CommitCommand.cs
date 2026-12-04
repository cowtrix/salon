using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Cli;

/// <summary><c>salon commit</c>: commits what is staged, by the person, with a message of the same form as salon's.</summary>
public static class CommitCommand
{
    private const string Form = "salon commit <kind> [--for <address>]... -m <what changed> [-m <more>]";
    private const string Example = "salon commit docs --for SAL-PL-13 -m \"Say how commits are written\"";
    private const string Forms = "Name a task as in `SAL-TK-136`, a plan as in `SAL-PL-13`, or a step as in `SAL-PL-13a`.";
    private const string OneOfEach = "Give --for at most one task, and either one plan or steps of one plan, as in `--for SAL-TK-136 --for SAL-PL-13a --for SAL-PL-13b`.";

    public static int Run(string folder, IReadOnlyList<string> arguments, TextWriter output, ISourceControl? sourceControl = null)
    {
        CommitMessage message;
        try
        {
            if (Read(arguments, output) is not { } read)
            {
                return Program.Invalid;
            }

            read.Check(CommitBy.Hand);
            message = read;
        }
        catch (CommitMessageException e)
        {
            output.WriteLine(e.Message);
            return Program.Invalid;
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        if (NotGiven(repository, message, sourceControl) is { } refusal)
        {
            output.WriteLine(refusal);
            return Program.Invalid;
        }

        try
        {
            if (repository.CommitStaged(message) is not { } commit)
            {
                output.WriteLine($"Nothing is staged, and no merge is being concluded. Stage what to commit with `git add <path>`, then: {Form}");
                return Program.Invalid;
            }

            output.WriteLine($"{commit[..Math.Min(12, commit.Length)]} {repository.Describe(commit).Subject}");
            return Program.Ok;
        }
        catch (SourceControlException e)
        {
            output.WriteLine(e.Message);
            return Program.SetupFailed;
        }
    }

    /// <summary>The message the arguments give; null, with the refusal written, where they give none.</summary>
    private static CommitMessage? Read(IReadOnlyList<string> arguments, TextWriter output)
    {
        CommitMessage? Refuse(string why)
        {
            output.WriteLine(why);
            return null;
        }

        if (arguments.Count == 0)
        {
            return Refuse($"A commit needs a kind and what changed: {Form}, as in `{Example}`.");
        }

        var kind = CommitKinds.Read(arguments[0], CommitBy.Hand);
        var named = new List<string>();
        var said = new List<string>();
        for (var i = 1; i < arguments.Count; i += 2)
        {
            var into = arguments[i] switch { "--for" => named, "-m" => said, _ => null };
            if (into is null)
            {
                return Refuse($"`{arguments[i]}` is not part of the command. Use {Form}, as in `{Example}`.");
            }

            if (i + 1 == arguments.Count)
            {
                return Refuse($"`{arguments[i]}` is given nothing. Use {Form}, as in `{Example}`.");
            }

            into.Add(arguments[i + 1]);
        }

        if (said.Count is 0 or > 2)
        {
            return Refuse($"Give -m once for the line of what changed, and a second time for the body where there is one: {Form}, as in `{Example}`.");
        }

        Address? task = null;
        Address? plan = null;
        var steps = new List<StepAddress>();
        foreach (var text in named)
        {
            if (Addresses.ParseAfter(text) is not { } read)
            {
                return Refuse($"`{text}` is not an address. {Forms}");
            }

            if (read.Step is { } step)
            {
                steps.Add(step);
            }
            else if (read.Thing.Kind == Addresses.Task)
            {
                if (task is not null)
                {
                    return Refuse($"`{task}` and `{read.Thing}` are two tasks. {OneOfEach}");
                }

                task = read.Thing;
            }
            else if (read.Thing.Kind == Addresses.Plan)
            {
                if (plan is not null)
                {
                    return Refuse($"`{plan}` and `{read.Thing}` are two plans named whole. {OneOfEach}");
                }

                plan = read.Thing;
            }
            else
            {
                return Refuse($"`{read.Thing}` is neither a task's, a plan's nor a step's address. {Forms}");
            }
        }

        // A plan beside its own step is the message's own to refuse.
        if (plan is { } whole && steps.Where(step => step.Plan != whole).ToList() is [var other, ..])
        {
            return Refuse($"`{whole}` is a plan and `{other}` is a step of another. {OneOfEach}");
        }

        return new CommitMessage(kind, said[0]) { Task = task, Plan = plan, Steps = steps, Body = said.Count > 1 ? said[1] : null };
    }

    /// <summary>The refusal of the first address of the message that names nothing here, or null where every one does.</summary>
    private static string? NotGiven(IRepository repository, CommitMessage message, ISourceControl? sourceControl)
    {
        if (message.Task is null && message.Plan is null && message.Steps.Count == 0)
        {
            return null;
        }

        var main = repository.MainRootFolder;
        var prefix = Addresses.PrefixFor(ConfigLoader.Load(main).Prefix, Path.GetFileName(main));
        var catalogue = new Catalogue(main, prefix, sourceControl);
        var named = new[] { message.Task, message.Plan }.OfType<Address>().Concat(message.Steps.Select(step => step.Plan));
        foreach (var address in named)
        {
            if (!catalogue.HasGiven(address))
            {
                return $"`{address}` has not been given: {Catalogue.RelativePath} holds no such address. Name one that has been, as in `{prefix}-{address.Kind}-1`.";
            }
        }

        foreach (var step in message.Steps)
        {
            if (PlanFiles.PathsOf(repository.RootFolder, step.Plan) is not [var path])
            {
                return $"`{step}` cannot be looked up: this checkout has no one document of {step.Plan} in {Plans.Folder}. Name the plan alone, as in `--for {step.Plan}`.";
            }

            if (Plans.Read(step.Plan, File.ReadAllText(Path.Combine(repository.RootFolder, path))).Find(step.Letter) is null)
            {
                return $"`{step}` is not a step: {path} has no step {step.Letter}. Name a letter the document has, or the plan alone, as in `--for {step.Plan}`.";
            }
        }

        return null;
    }
}

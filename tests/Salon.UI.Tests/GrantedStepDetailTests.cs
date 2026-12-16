using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class ReportedModelStepDetailTests : BunitContext
{
    public ReportedModelStepDetailTests()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData("model-b", false)]
    [InlineData("model-x", true)]
    public void A_steps_details_name_the_model_reported_only_where_it_is_not_the_one_asked_for(string reported, bool named)
    {
        var step = new StepView
        {
            Step = new Step { Id = "implement", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"] },
            Status = StepStatus.Running,
            Model = "model-b",
            Attempts = [new AttemptView { Number = 1, StartedAt = DateTimeOffset.UnixEpoch, Model = "model-b", ReportedModels = [reported] }],
        };

        var cut = Render<StepDetail>(p => p.Add(x => x.Step, step));

        var fact = cut.FindAll(".facts div").First(d => d.QuerySelector("dt")!.TextContent == "Model");
        Assert.Equal(named, fact.QuerySelector("dd")!.TextContent.Contains($"reported {reported}", StringComparison.Ordinal));
    }
}

public class GrantedStepDetailTests : BunitContext
{
    public GrantedStepDetailTests()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<StepDetail> Render(params StepRight[] granted)
    {
        var step = new StepView
        {
            Step = new Step { Id = "implement", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"] },
            Status = StepStatus.Running,
            Attempts = [new AttemptView { Number = 1, StartedAt = DateTimeOffset.UnixEpoch, Granted = granted }],
        };
        return Render<StepDetail>(p => p.Add(x => x.Step, step));
    }

    [Fact]
    public void A_steps_details_name_the_rights_it_was_granted()
    {
        var cut = Render(new StepRight { Name = "web-read", Hosts = ["docs.example.com"] });

        var fact = cut.FindAll(".attempt .facts div").Single(d => d.QuerySelector("dt")!.TextContent == "Rights");
        Assert.Equal("web-read", fact.QuerySelector("dd")!.TextContent);
    }

    [Fact]
    public void A_step_granted_nothing_has_no_line_of_rights()
    {
        var cut = Render();

        Assert.DoesNotContain(cut.FindAll(".facts dt"), d => d.TextContent == "Rights");
    }
}

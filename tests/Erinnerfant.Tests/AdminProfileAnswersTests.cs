using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>In-memory <see cref="IProfileAnswerRepository"/> for admin dashboard tests.</summary>
internal sealed class ProfileAnswerRepositoryStub(params ProfileAnswerRecord[] records) : IProfileAnswerRepository
{
    public List<ProfileAnswerRecord> Records { get; } = [.. records];

    public Task AddAsync(ProfileAnswerRecord record)
    {
        Records.Add(record);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ProfileAnswerRecord>> GetAllAsync() =>
        Task.FromResult<IReadOnlyList<ProfileAnswerRecord>>(Records.OrderByDescending(r => r.AnsweredAtUtc).ToList());

    public Task<ProfileAnswerRecord?> GetLatestAsync(string questionId) =>
        Task.FromResult(Records.Where(r => r.QuestionId == questionId).OrderByDescending(r => r.AnsweredAtUtc).FirstOrDefault());

    public Task<IReadOnlyDictionary<string, DateTime>> GetLastAnsweredAsync() =>
        Task.FromResult<IReadOnlyDictionary<string, DateTime>>(new Dictionary<string, DateTime>());

    public Task<(int Compared, int Consistent)> GetStabilityCountsAsync() => Task.FromResult((0, 0));
}

/// <summary>Covers the collected profile answers of the "Durchgerüttelt" on the admin dashboard (issues #32, #35).</summary>
public sealed class AdminProfileAnswersTests : IAsyncDisposable
{
    private static readonly DateTime Now = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
    private readonly TestDatabase _db = new();

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    private static ProfileAnswerRecord Answer(string questionId, string answer, int minutesAgo) => new()
    {
        Id = Guid.NewGuid(),
        QuestionId = questionId,
        ProfileField = ProfileQuestionCatalog.Find(questionId)?.ProfileField ?? string.Empty,
        Answer = answer,
        AnsweredAtUtc = Now.AddMinutes(-minutesAgo)
    };

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("...", false)]
    [InlineData("unbekannt", false)]
    [InlineData(" Unbekannt. ", false)]
    [InlineData("UNBEKANNT!", false)]
    [InlineData("Graz", true)]
    [InlineData("nicht unbekannt", true)]
    public void OnlyRealAnswers_AreShown(string? answer, bool expected) =>
        Assert.Equal(expected, ProfileAnswerOverview.IsRealAnswer(answer));

    [Fact]
    public void Overview_KeepsTheLatestRealAnswerPerQuestionAndDropsUnansweredEmptyAndUnknownOnes()
    {
        var records = new[]
        {
            Answer("P001", "Maria", 50),
            Answer("P001", "Marie", 10),
            Answer("P002", "Huber", 40),
            Answer("P002", "unbekannt", 5),
            Answer("P003", "  ", 30),
            Answer("P004", "Unbekannt", 20),
            Answer("P999", "verwaiste Frage", 1)
        };

        var overview = ProfileAnswerOverview.Build(records);

        Assert.Equal(["P001", "P002"], overview.Select(s => s.Question.Id));
        Assert.Equal("Marie", overview[0].Answer);
        Assert.Equal(Now.AddMinutes(-10), overview[0].AnsweredAtUtc);
        Assert.Equal("Huber", overview[1].Answer);
        Assert.Equal(ProfileQuestionCatalog.Find("P001")!.QuestionText, overview[0].Question.QuestionText);
    }

    [Fact]
    public async Task Repository_ReadsEveryStoredAnswerNewestFirst()
    {
        await _db.ProfileAnswers.AddAsync(Answer("P001", "Maria", 30));
        await _db.ProfileAnswers.AddAsync(Answer("P002", "Graz", 5));

        var all = await _db.ProfileAnswers.GetAllAsync();

        Assert.Equal(["Graz", "Maria"], all.Select(r => r.Answer));
    }

    [Fact]
    public async Task Dashboard_ListsTheAnsweredProfileQuestionsWithCategoryQuestionAnswerAndTime()
    {
        var admin = new FakeAdminSession { IsAdminUnlocked = true };
        var repository = new ProfileAnswerRepositoryStub(
            Answer("P001", "Maria", 20),
            Answer("P006", "Graz", 10),
            Answer("P003", "unbekannt", 5),
            Answer("P004", "", 5));
        var viewModel = new AdminDashboardViewModel(new AdminMetricsTests.MetricsStub(), repository, admin, NullLogger<AdminDashboardViewModel>.Instance);

        Assert.True(viewModel.IsProfileEmpty);
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasProfileAnswers);
        Assert.False(viewModel.IsProfileEmpty);
        Assert.Equal(2, viewModel.ProfileAnswers.Count);
        var first = viewModel.ProfileAnswers[0];
        Assert.Equal(AppResources.AdminDashboardProfileCategoryBasicData, first.Category);
        Assert.Equal(ProfileQuestionCatalog.Find("P001")!.QuestionText, first.Question);
        Assert.Equal(ProfileQuestionCatalog.Find("P001")!.ProfileField, first.ProfileField);
        Assert.Equal(string.Format(AppResources.AdminDashboardProfileAnswerFormat, "Maria"), first.Answer);
        Assert.Contains("Graz", viewModel.ProfileAnswers[1].Answer, StringComparison.Ordinal);
        Assert.StartsWith(first.AnsweredAt[..13], first.AnsweredAt, StringComparison.Ordinal);
        Assert.Equal(string.Format(AppResources.AdminDashboardProfileCountFormat, 2), viewModel.ProfileCountText);
    }

    [Fact]
    public async Task Dashboard_StaysEmptyWithoutRealProfileAnswers()
    {
        var admin = new FakeAdminSession { IsAdminUnlocked = true };
        var viewModel = new AdminDashboardViewModel(
            new AdminMetricsTests.MetricsStub(),
            new ProfileAnswerRepositoryStub(Answer("P001", "unbekannt", 3), Answer("P002", " ", 2)),
            admin,
            NullLogger<AdminDashboardViewModel>.Instance);

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Empty(viewModel.ProfileAnswers);
        Assert.True(viewModel.IsProfileEmpty);
    }
}

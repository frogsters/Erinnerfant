using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="RecallQuizViewModel"/>, kept apart to keep the rest MAUI-free.</summary>
public partial class RecallQuizViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query) => Initialize(QuizLaunchRequest.Parse(query, Today));
}

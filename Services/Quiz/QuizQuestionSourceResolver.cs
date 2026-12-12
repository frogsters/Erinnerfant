using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>Default <see cref="IQuizQuestionSourceResolver"/> over the registered sources.</summary>
public sealed class QuizQuestionSourceResolver : IQuizQuestionSourceResolver
{
    private readonly Dictionary<QuizQuestionSourceKind, IQuizQuestionSource> _sources;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuizQuestionSourceResolver"/> class.
    /// </summary>
    /// <param name="sources">The registered sources; one of them must be the catalog.</param>
    public QuizQuestionSourceResolver(IEnumerable<IQuizQuestionSource> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        _sources = new Dictionary<QuizQuestionSourceKind, IQuizQuestionSource>();
        foreach (var source in sources)
        {
            _sources.TryAdd(source.Kind, source);
        }

        if (!_sources.ContainsKey(QuizQuestionSourceKind.Catalog))
        {
            throw new ArgumentException("The catalog source must be registered as the fallback.", nameof(sources));
        }
    }

    /// <inheritdoc />
    public IQuizQuestionSource Resolve(QuizQuestionSourceKind kind) =>
        _sources.GetValueOrDefault(kind) ?? _sources[QuizQuestionSourceKind.Catalog];
}

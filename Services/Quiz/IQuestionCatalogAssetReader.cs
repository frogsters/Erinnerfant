namespace Erinnerfant.Services.Quiz;

/// <summary>Opens the bundled question catalog asset (issue #44).</summary>
public interface IQuestionCatalogAssetReader
{
    /// <summary>Opens the JSON asset for reading.</summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    Task<Stream> OpenAsync(CancellationToken cancellationToken = default);
}

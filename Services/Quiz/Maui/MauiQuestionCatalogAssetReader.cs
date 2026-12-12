namespace Erinnerfant.Services.Quiz.Maui;

/// <summary>Opens the bundled question catalog from the app package (issue #44).</summary>
public sealed class MauiQuestionCatalogAssetReader : IQuestionCatalogAssetReader
{
    /// <inheritdoc />
    public Task<Stream> OpenAsync(CancellationToken cancellationToken = default) =>
        FileSystem.OpenAppPackageFileAsync(QuestionCatalogParser.AssetName);
}

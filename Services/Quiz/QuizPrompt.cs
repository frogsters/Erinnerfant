using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// One normalized prompt of a <see cref="IQuizQuestionSource"/> (issues #49, #141): an instruction, the prompt text and
/// two to four tappable options, exactly one of them right. Picture riddle prompts additionally carry an image path (or
/// per-option image paths), the source photo id and support for the neutral "Kenne ich nicht" button.
/// </summary>
/// <param name="Id">A stable identifier, unique within a round, e.g. the catalog id, diary entry or photo id.</param>
/// <param name="Kind">The prompt type.</param>
/// <param name="Instruction">The short instruction, e.g. "Was passt in die Lücke?".</param>
/// <param name="Text">The question or the sentence with the blank.</param>
/// <param name="Options">The distinct options in display order.</param>
/// <param name="CorrectIndex">The index of the right option.</param>
/// <param name="ImagePath">Optional local file path of a photo shown with the question (issue #141).</param>
/// <param name="OptionImagePaths">Optional per-option local photo file paths for <see cref="QuizPromptKind.PictureMatch"/>.</param>
/// <param name="PhotoId">Optional identifier of the <see cref="Models.Galleries.GalleryPhoto"/> this prompt is about.</param>
/// <param name="SupportsDontKnow">Whether the UI should offer the neutral "Kenne ich nicht" action that excludes the photo.</param>
public sealed record QuizPrompt(
    string Id,
    QuizPromptKind Kind,
    string Instruction,
    string Text,
    IReadOnlyList<string> Options,
    int CorrectIndex,
    string? ImagePath = null,
    IReadOnlyList<string?>? OptionImagePaths = null,
    Guid? PhotoId = null,
    bool SupportsDontKnow = false)
{
    /// <summary>Gets the right option.</summary>
    public string CorrectOption => Options[CorrectIndex];

    /// <summary>Gets a value indicating whether this prompt displays a photo above the options.</summary>
    public bool HasImage => !string.IsNullOrEmpty(ImagePath);

    /// <summary>Gets a value indicating whether the options themselves are photos to tap.</summary>
    public bool HasOptionImages => OptionImagePaths is not null && OptionImagePaths.Count == Options.Count && OptionImagePaths.Any(p => !string.IsNullOrEmpty(p));
}

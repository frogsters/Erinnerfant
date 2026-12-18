using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Covers photos shared with Erinnerfant from other apps (issue #105).</summary>
public class SharedPhotoImportTests
{
    private readonly RecordingStore _store = new();
    private readonly SwitchableAdminSession _admin = new();

    [Fact]
    public async Task Offer_ImportsAtOnceWhileTheCaregiverTierIsUnlocked()
    {
        _admin.Unlocked = true;
        var service = CreateService();

        var offer = await service.OfferAsync([Photo("a.jpg"), Photo("b.jpg")]);

        Assert.Equal(SharedPhotoStatus.Imported, offer.Status);
        Assert.Equal(2, offer.Import?.Imported);
        Assert.Equal(2, _store.Imported.Count);
    }

    [Fact]
    public async Task Offer_WaitsForTheCaregiverTierAndImportsAfterItIsUnlocked()
    {
        var service = CreateService();
        PhotoImportResult? deferred = null;
        service.DeferredImportCompleted += (_, result) => deferred = result;

        var offer = await service.OfferAsync([Photo("a.jpg"), Photo("b.jpg"), Photo("c.jpg")]);

        Assert.Equal(SharedPhotoStatus.WaitingForCaregiver, offer.Status);
        Assert.Empty(_store.Imported);

        _admin.SetUnlocked(true);

        Assert.Equal(3, _store.Imported.Count);
        Assert.Equal(3, deferred?.Imported);
    }

    [Fact]
    public async Task DiscardWaiting_DropsPhotosThatWaitForTheCaregiverTier()
    {
        var service = CreateService();
        await service.OfferAsync([Photo("a.jpg")]);

        service.DiscardWaiting();
        _admin.SetUnlocked(true);

        Assert.Empty(_store.Imported);
    }

    [Fact]
    public async Task Offer_ReportsNothingSharedForAnEmptyList()
    {
        _admin.Unlocked = true;

        var offer = await CreateService().OfferAsync([]);

        Assert.Equal(SharedPhotoStatus.NothingShared, offer.Status);
        Assert.Empty(_store.Imported);
    }

    [Fact]
    public async Task Offer_ReportsAFailedImportInsteadOfThrowing()
    {
        _admin.Unlocked = true;
        _store.Failure = new IOException("disk full");

        var offer = await CreateService().OfferAsync([Photo("a.jpg")]);

        Assert.Equal(SharedPhotoStatus.Imported, offer.Status);
        Assert.Equal(new PhotoImportResult(0, 0, 1), offer.Import);
    }

    [Theory]
    [InlineData(0, "Es wurde kein Foto hinzugefügt.")]
    [InlineData(1, "1 Foto hinzugefügt")]
    [InlineData(3, "3 Fotos hinzugefügt")]
    public void Messages_CountTheAddedPhotos(int imported, string expected)
    {
        Assert.Equal(expected, SharedPhotoMessages.ForImport(new PhotoImportResult(imported, 0, 0)));
    }

    [Fact]
    public void Manifest_OffersErinnerfantForSharedImages()
    {
        var manifest = File.ReadAllText(Path.Combine(RepositoryRoot(), "Platforms", "Android", "MainActivity.cs"));

        Assert.Contains("Intent.ActionSend]", manifest, StringComparison.Ordinal);
        Assert.Contains("Intent.ActionSendMultiple]", manifest, StringComparison.Ordinal);
        Assert.Equal(2, manifest.Split("DataMimeType = \"image/*\"").Length - 1);
    }

    private SharedPhotoImportService CreateService() =>
        new(_store, _admin, NullLogger<SharedPhotoImportService>.Instance);

    private static PickedPhotoFile Photo(string name) =>
        new(name, _ => Task.FromResult<Stream>(new MemoryStream([1, 2, 3])));

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Erinnerfant.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("The repository root was not found.");
    }

    private sealed class RecordingStore : IPickedPhotoStore
    {
        public List<PickedPhotoFile> Imported { get; } = [];

        public Exception? Failure { get; set; }

        public Task<IReadOnlyList<PhotoCandidate>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PhotoCandidate>>([]);

        public Task<PhotoImportResult> ImportAsync(IReadOnlyList<PickedPhotoFile> files, CancellationToken cancellationToken = default)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            Imported.AddRange(files);
            return Task.FromResult(new PhotoImportResult(files.Count, 0, 0));
        }

        public Task ClearAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class SwitchableAdminSession : IAdminSessionService
    {
        public bool Unlocked { get; set; }

        public bool IsAdminUnlocked => Unlocked;

        public event EventHandler? StateChanged;

        public void SetUnlocked(bool unlocked)
        {
            Unlocked = unlocked;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public Task<bool> IsAdminPinConfiguredAsync() => Task.FromResult(true);

        public Task<PinVerificationResult> UnlockAsync(string adminPin) => throw new NotSupportedException();

        public Task<PinChangeResult> CreateAdminPinAndUnlockAsync(string adminPin) => throw new NotSupportedException();

        public void Lock(AdminLockReason reason) => SetUnlocked(false);

        public void CheckInactivity()
        {
        }
    }
}

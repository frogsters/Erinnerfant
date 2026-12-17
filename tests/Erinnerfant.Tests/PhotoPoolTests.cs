using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Covers the central photo pool of issue #34.</summary>
public class PhotoPoolTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeSettingsService _settings = new();
    private readonly FakePickedPhotoStore _picked = new();
    private readonly FakeImageSizeReader _sizes = new();
    private readonly List<SocialContact> _contacts = [];

    [Theory]
    [InlineData("Screenshot_20261211-101500.png")]
    [InlineData("screenshot.jpg")]
    [InlineData("IMG_SCREENSHOT_1.JPG")]
    [InlineData("Screen Shot 2026-12-11 at 10.00.png")]
    [InlineData("Bildschirmfoto 2026-12-11.png")]
    public void ScreenshotFilter_RecognizesScreenshotFileNames(string fileName)
    {
        Assert.True(ScreenshotFilter.IsScreenshotName(fileName));
        Assert.True(ScreenshotFilter.IsScreenshot(Candidate("x", fileName: fileName)));
    }

    [Theory]
    [InlineData("DCIM/Screenshots/")]
    [InlineData("Pictures/Screenshots/")]
    [InlineData("/storage/emulated/0/dcim/screenshots")]
    [InlineData(@"Pictures\Screenshots")]
    public void ScreenshotFilter_RecognizesScreenshotFolders(string folder)
    {
        Assert.True(ScreenshotFilter.IsScreenshotFolder(folder));
        Assert.True(ScreenshotFilter.IsScreenshot(Candidate("x", folder: folder)));
    }

    [Theory]
    [InlineData("IMG_20261211_101500.jpg", "DCIM/Camera/")]
    [InlineData("20261211_101500.jpg", "Pictures/WhatsApp/")]
    [InlineData(null, null)]
    public void ScreenshotFilter_KeepsOrdinaryPhotos(string? fileName, string? folder)
    {
        Assert.False(ScreenshotFilter.IsScreenshot(Candidate("x", fileName: fileName, folder: folder)));
    }

    [Fact]
    public void ScreenshotFilter_HonorsThePlatformScreenshotMark()
    {
        Assert.True(ScreenshotFilter.IsScreenshot(Candidate("x") with { IsMarkedAsScreenshot = true }));
    }

    [Fact]
    public void Selector_TakesTheNewestFirst()
    {
        var selected = PhotoPoolSelector.SelectNewest([Candidate("old", age: 3), Candidate("new", age: 0), Candidate("mid", age: 1)], null);

        Assert.Equal(["new", "mid", "old"], selected.Select(c => c.Source));
    }

    [Fact]
    public void Selector_LeavesOutScreenshotsBeforeTheLimitIsApplied()
    {
        var candidates = new[]
        {
            Candidate("shot1", age: 0, fileName: "Screenshot_1.png"),
            Candidate("shot2", age: 0, folder: "DCIM/Screenshots/"),
            Candidate("a", age: 1),
            Candidate("b", age: 2),
            Candidate("c", age: 3)
        };

        var selected = PhotoPoolSelector.SelectNewest(candidates, 2);

        Assert.Equal(["a", "b"], selected.Select(c => c.Source));
    }

    [Fact]
    public void Selector_DropsDuplicatesAndEmptySources()
    {
        var selected = PhotoPoolSelector.SelectNewest([Candidate("a", age: 0), Candidate("a", age: 1), Candidate(" ", age: 0)], null);

        Assert.Equal(["a"], selected.Select(c => c.Source));
    }

    [Fact]
    public void PoolSize_OffersPresetsAndAll()
    {
        Assert.Equal([10, 20, 50, PhotoPoolSize.All], PhotoPoolSize.Presets);
        Assert.Equal(20, new AppSettings().PhotoPoolSize);
        Assert.Null(PhotoPoolSize.ToLimit(PhotoPoolSize.All));
        Assert.Equal(50, PhotoPoolSize.ToLimit(50));
        Assert.False(PhotoPoolSize.IsValid(7));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(PhotoPoolSize.All)]
    public void PoolSettings_RoundTripThroughTheirOwnKeys(int size)
    {
        var stored = AppSettingsStorage.ToStoredValues(new AppSettings(PhotoPoolSize: size));

        var read = AppSettingsStorage.FromStoredValues(k => stored.TryGetValue(k, out var v) ? v : null, NullLogger.Instance);

        Assert.Equal(size, read.PhotoPoolSize);
    }

    [Fact]
    public void PoolSettings_FallBackForInvalidOrMissingValues()
    {
        var read = AppSettingsStorage.FromStoredValues(k => k == AppSettingsStorage.PhotoPoolSizeKey ? "7" : null, NullLogger.Instance);

        Assert.Equal(PhotoPoolSize.Default, read.PhotoPoolSize);
    }

    [Fact]
    public void PoolSettings_IgnoreTheStoredGalleryFlagOfEarlierVersions()
    {
        var read = AppSettingsStorage.FromStoredValues(k => k == "settings.useDeviceGallery" ? "true" : null, NullLogger.Instance);

        Assert.Equal(new AppSettings(), read);
    }

    [Fact]
    public async Task OwnPhotos_AreCappedByTheConfiguredPoolSize()
    {
        _settings.Save(new AppSettings(PhotoPoolSize: 10));
        _picked.Photos.AddRange(Enumerable.Range(0, 30).Select(i => Candidate($"p{i}", age: i)));

        var photos = await Pool().GetOwnPhotosAsync(new OwnPhotoRequest(100, FillWithPlaceholders: false));

        Assert.Equal(Enumerable.Range(0, 10).Select(i => $"p{i}"), photos.Select(p => p.Source));
    }

    [Fact]
    public async Task OwnPhotos_IncludeEveryPhotoWhenThePoolSizeIsAll()
    {
        _settings.Save(new AppSettings(PhotoPoolSize: PhotoPoolSize.All));
        _picked.Photos.AddRange(Enumerable.Range(0, 80).Select(i => Candidate($"p{i}", age: i)));

        Assert.Equal(80, (await Pool().GetOwnPhotosAsync(new OwnPhotoRequest(100, FillWithPlaceholders: false))).Count);
    }

    [Fact]
    public async Task OwnPhotos_NeverLetScreenshotsTakeAPlaceOfThePool()
    {
        _settings.Save(new AppSettings(PhotoPoolSize: 10));
        _picked.Photos.AddRange(Enumerable.Range(0, 10).Select(i => Candidate($"shot{i}", age: i, fileName: $"Screenshot_{i}.png")));
        _picked.Photos.Add(Candidate("real", age: 20));

        var photos = await Pool().GetOwnPhotosAsync(new OwnPhotoRequest(5, FillWithPlaceholders: false));

        Assert.Equal(["real"], photos.Select(p => p.Source));
    }

    [Fact]
    public async Task OwnPhotos_KeepOnlyPhotosReachingTheMinimumSide()
    {
        _picked.Photos.AddRange([Candidate("small", age: 0), Candidate("wide", age: 1), Candidate("big", age: 2), Candidate("known", age: 3) with { Width = 1600, Height = 1200 }]);
        _sizes.Sizes["small"] = new PhotoSize(640, 480);
        _sizes.Sizes["wide"] = new PhotoSize(3000, 799);
        _sizes.Sizes["big"] = new PhotoSize(4000, 3000);

        var photos = await Pool().GetOwnPhotosAsync(new OwnPhotoRequest(5, PhotoSize.MinimumPuzzleSide, FillWithPlaceholders: false));

        Assert.Equal(["big", "known"], photos.Select(p => p.Source));
        Assert.DoesNotContain("known", _sizes.Reads);
    }

    [Fact]
    public async Task OwnPhotos_AreFilledUpWithTheTenPlaceholderScenes()
    {
        _picked.Photos.Add(Candidate("own", age: 0));
        _sizes.Sizes["own"] = new PhotoSize(2000, 2000);

        var photos = await Pool().GetOwnPhotosAsync(new OwnPhotoRequest(10, PhotoSize.MinimumPuzzleSide));

        Assert.Equal(10, photos.Count);
        Assert.Equal(new PoolPhoto("own", PoolPhotoKind.OwnPhoto, AddedAt: Now), photos[0]);
        Assert.Equal(BundledPhotos.PlaceholderPhotos.Take(9), photos.Skip(1).Select(p => p.Source));
        Assert.All(photos.Skip(1), p => Assert.Equal(PoolPhotoKind.PlaceholderPhoto, p.Kind));
    }

    [Fact]
    public async Task OwnPhotos_WithoutAnyRealPhotoAreTheTenPlaceholderScenes()
    {
        var photos = await Pool().GetOwnPhotosAsync(new OwnPhotoRequest(20));

        Assert.Equal(BundledPhotos.PlaceholderPhotos, photos.Select(p => p.Source));
        Assert.Equal(10, BundledPhotos.PlaceholderPhotos.Distinct().Count());
    }

    [Fact]
    public async Task OwnPhotos_NeverIncludeContactPhotosOrComicPortraits()
    {
        AddContact("Anna", "content://contacts/anna");

        var photos = await Pool().GetOwnPhotosAsync(new OwnPhotoRequest(20));

        Assert.All(photos, p => Assert.Contains(p.Kind, new[] { PoolPhotoKind.OwnPhoto, PoolPhotoKind.PlaceholderPhoto }));
    }

    [Fact]
    public async Task OwnPhotos_KeepWorkingWhenThePickedPhotosFail()
    {
        _picked.Failure = new InvalidOperationException("store broken");

        Assert.Empty(await Pool().GetOwnPhotosAsync(new OwnPhotoRequest(5, FillWithPlaceholders: false)));
    }

    [Fact]
    public async Task ContactPhotos_IgnoreTheMinimumSizeAndComeFirst()
    {
        AddContact("Anna", "content://contacts/anna");
        AddContact("Bert", "content://contacts/bert");
        _sizes.Sizes["content://contacts/anna"] = new PhotoSize(96, 96);

        var photos = await Pool().GetContactPhotosAsync(new ContactPhotoRequest(4));

        Assert.Equal(4, photos.Count);
        Assert.Equal(["Anna", "Bert"], photos.Take(2).Select(p => p.DisplayName));
        Assert.All(photos.Take(2), p => Assert.Equal(PoolPhotoKind.ContactPhoto, p.Kind));
        Assert.Empty(_sizes.Reads);
    }

    [Fact]
    public async Task ContactPhotos_AreFilledUpWithComicPortraits()
    {
        AddContact("Anna", "content://contacts/anna");
        AddContact("Ohne Foto", null);

        var photos = await Pool().GetContactPhotosAsync(new ContactPhotoRequest(5));

        Assert.Equal(["Anna", "Hugo", "Frieda", "Otto", "Klara"], photos.Select(p => p.DisplayName));
        Assert.All(photos.Skip(1), p => Assert.Equal(PoolPhotoKind.ComicPortrait, p.Kind));
        Assert.All(photos.Skip(1), p => Assert.True(p.IsBundled));
    }

    [Fact]
    public async Task ContactPhotos_WithEnoughRealPhotosNeedNoPortraits()
    {
        AddContact("Anna", "content://contacts/anna");
        AddContact("Bert", "content://contacts/bert");

        var photos = await Pool().GetContactPhotosAsync(new ContactPhotoRequest(2));

        Assert.All(photos, p => Assert.Equal(PoolPhotoKind.ContactPhoto, p.Kind));
    }

    [Fact]
    public async Task ContactPhotos_CanLeaveOutThePortraits()
    {
        AddContact("Anna", "content://contacts/anna");

        Assert.Single(await Pool().GetContactPhotosAsync(new ContactPhotoRequest(5, FillWithComicPortraits: false)));
    }

    [Fact]
    public void BundledPhotos_AreShippedWithTheApp()
    {
        var raw = Path.Combine(RepositoryRoot(), "Resources", "Raw");

        Assert.Equal(10, BundledPhotos.PlaceholderPhotos.Count);
        Assert.Equal(10, BundledPhotos.ComicPortraits.Count);
        Assert.Equal(10, BundledPhotos.ComicPortraits.Select(p => p.DisplayName).Distinct().Count());
        Assert.All(BundledPhotos.PlaceholderPhotos.Concat(BundledPhotos.ComicPortraits.Select(p => p.Source)),
            asset => Assert.True(File.Exists(Path.Combine(raw, asset)), asset));
    }

    [Fact]
    public async Task PuzzleProvider_OffersOwnPhotosThenPlaceholdersButNeverPortraits()
    {
        AddContact("Anna", "content://contacts/anna");
        _picked.Photos.AddRange([Candidate("small", age: 0), Candidate("big", age: 1)]);
        _sizes.Sizes["small"] = new PhotoSize(320, 320);
        _sizes.Sizes["big"] = new PhotoSize(3000, 2000);

        var candidates = await new UserPhotoPoolPuzzleProvider(Pool()).GetCandidatesAsync();

        Assert.Equal(new PuzzlePhoto("big", PuzzlePhotoKind.DiaryPhoto), candidates[0]);
        Assert.All(candidates.Skip(1), p => Assert.Equal(PuzzlePhotoKind.BuiltIn, p.Kind));
        Assert.DoesNotContain(candidates, p => p.Source.StartsWith("contacts/", StringComparison.Ordinal) || p.Source.StartsWith("content://contacts", StringComparison.Ordinal));
    }

    [Fact]
    public async Task PuzzleSource_UsesTheNewestOwnPhotoOfThePool()
    {
        _picked.Photos.Add(Candidate("own", age: 0));
        _sizes.Sizes["own"] = new PhotoSize(1200, 1200);

        var photo = await PuzzleSource(0.99).PickAsync();

        Assert.Equal(new PuzzlePhoto("own", PuzzlePhotoKind.DiaryPhoto), photo);
    }

    [Fact]
    public async Task PuzzleSource_FallsBackToTheTenPlaceholderScenes()
    {
        _picked.Photos.Add(Candidate("tiny", age: 0));
        _sizes.Sizes["tiny"] = new PhotoSize(400, 400);

        var first = await PuzzleSource(0).PickAsync();
        var last = await PuzzleSource(0.99).PickAsync();

        Assert.Equal(new PuzzlePhoto(BundledPhotos.PlaceholderPhotos[0], PuzzlePhotoKind.BuiltIn), first);
        Assert.Equal(new PuzzlePhoto(BundledPhotos.PlaceholderPhotos[9], PuzzlePhotoKind.BuiltIn), last);
    }

    [Fact]
    public async Task PickedStore_CopiesPhotosAndLeavesOutScreenshots()
    {
        var folder = Path.Combine(Path.GetTempPath(), "erinnerfant-photos-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new FilePickedPhotoStore(new PhotoStorageOptions(folder), new FixedTimeProvider(Now), NullLogger<FilePickedPhotoStore>.Instance);

            var result = await store.ImportAsync([Picked("IMG_1.jpg"), Picked("Screenshot_2.png"), Picked("notes.txt"), Picked("IMG_3.HEIC")]);
            var stored = await store.GetAllAsync();

            Assert.Equal(new PhotoImportResult(2, 1, 1), result);
            Assert.Equal(2, stored.Count);
            Assert.All(stored, p => Assert.Equal(Now, p.AddedAt));

            await store.ClearAsync();
            Assert.Empty(await store.GetAllAsync());
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public async Task PickedStore_ReportsAFailedCopyWithoutThrowing()
    {
        var folder = Path.Combine(Path.GetTempPath(), "erinnerfant-photos-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new FilePickedPhotoStore(new PhotoStorageOptions(folder), new FixedTimeProvider(Now), NullLogger<FilePickedPhotoStore>.Instance);
            var broken = new PickedPhotoFile("IMG_1.jpg", _ => Task.FromException<Stream>(new IOException("gone")));

            Assert.Equal(new PhotoImportResult(0, 0, 1), await store.ImportAsync([broken]));
            Assert.Empty(await store.GetAllAsync());
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public async Task Settings_AddPhotosImportsThePickedPhotos()
    {
        var picker = new FakePhotoPicker { Files = [Picked("IMG_1.jpg"), Picked("Screenshot_1.png")] };
        var vm = SettingsViewModel(picker);

        await vm.AddPhotosCommand.ExecuteAsync(null);

        Assert.Equal(1, vm.PickedCount);
        Assert.True(vm.HasStatusMessage);
    }

    [Fact]
    public void Settings_SavesThePoolSize()
    {
        var vm = SettingsViewModel(new FakePhotoPicker());

        vm.PoolSizeGroup.Options.Single(o => (int)o.Value == 50).SelectCommand.Execute(null);

        Assert.Equal(50, _settings.Current.PhotoPoolSize);
    }

    private static PhotoCandidate Candidate(string source, int age = 0, string? fileName = null, string? folder = null) =>
        new(source, fileName ?? source + ".jpg", folder ?? "DCIM/Camera/", Now.AddDays(-age));

    private static PickedPhotoFile Picked(string name) =>
        new(name, _ => Task.FromResult<Stream>(new MemoryStream([1, 2, 3])));

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !System.IO.File.Exists(Path.Combine(directory.FullName, "Erinnerfant.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("The repository root was not found.");
    }

    private void AddContact(string name, string? photo) =>
        _contacts.Add(new SocialContact { Id = Guid.NewGuid(), DisplayName = name, PhotoUri = photo });

    private UserPhotoPoolService Pool() =>
        new(_settings, _picked, new ContactListService(_contacts), _sizes, NullLogger<UserPhotoPoolService>.Instance);

    private PuzzlePhotoSource PuzzleSource(double random) =>
        new([new UserPhotoPoolPuzzleProvider(Pool())], new FixedRandomProvider(random), NullLogger<PuzzlePhotoSource>.Instance);

    [Fact]
    public void PoolSizeChoice_IsASegmentedRowWithShortLabels()
    {
        var viewModel = SettingsViewModel(new FakePhotoPicker());

        Assert.True(viewModel.PoolSizeGroup.UsesSegmentedRow);
        Assert.Equal(["10", "20", "50", "Alle"], viewModel.PoolSizeGroup.Options.Select(o => o.ShortTitle));
        Assert.Equal(["10 Fotos", "20 Fotos", "50 Fotos", "Alle"], viewModel.PoolSizeGroup.Options.Select(o => o.Title));
    }

    private PhotoSettingsViewModel SettingsViewModel(FakePhotoPicker picker)
    {
        var folder = Path.Combine(Path.GetTempPath(), "erinnerfant-photos-" + Guid.NewGuid().ToString("N"));
        var store = new FilePickedPhotoStore(new PhotoStorageOptions(folder), new FixedTimeProvider(Now), NullLogger<FilePickedPhotoStore>.Instance);
        return new(_settings, store, picker, new FakeDialogService(), new FakeAdminSession(), NullLogger<PhotoSettingsViewModel>.Instance);
    }

    [Fact]
    public void Manifest_DeclaresNoPhotoOrStoragePermission()
    {
        var permissions = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Android", "AndroidManifest.xml")).Root!
            .Elements("uses-permission")
            .Select(e => (string)e.Attribute(XName.Get("name", "http://schemas.android.com/apk/res/android"))!)
            .ToList();

        Assert.DoesNotContain("android.permission.READ_MEDIA_IMAGES", permissions);
        Assert.DoesNotContain("android.permission.READ_EXTERNAL_STORAGE", permissions);
        Assert.DoesNotContain("android.permission.READ_MEDIA_VISUAL_USER_SELECTED", permissions);
    }

    private sealed class FakePickedPhotoStore : IPickedPhotoStore
    {
        public List<PhotoCandidate> Photos { get; } = [];

        public Exception? Failure { get; set; }

        public Task<IReadOnlyList<PhotoCandidate>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Failure is not null
                ? Task.FromException<IReadOnlyList<PhotoCandidate>>(Failure)
                : Task.FromResult<IReadOnlyList<PhotoCandidate>>(Photos.ToList());

        public Task<PhotoImportResult> ImportAsync(IReadOnlyList<PickedPhotoFile> files, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task ClearAsync(CancellationToken cancellationToken = default)
        {
            Photos.Clear();
            return Task.CompletedTask;
        }
    }

    private sealed class FakePhotoPicker : IPhotoPicker
    {
        public IReadOnlyList<PickedPhotoFile> Files { get; init; } = [];

        public Task<IReadOnlyList<PickedPhotoFile>> PickAsync(CancellationToken cancellationToken = default) => Task.FromResult(Files);
    }

    private sealed class ContactListService(List<SocialContact> contacts) : IContactService
    {
        public Task<IReadOnlyList<SocialContact>> GetContactsAsync() => Task.FromResult<IReadOnlyList<SocialContact>>(contacts.ToList());

        public Task<IReadOnlyList<ContactPhoneNumber>> GetAllPhoneNumbersAsync() => throw new NotSupportedException();

        public Task<SocialContactDetails?> GetContactAsync(Guid id) => throw new NotSupportedException();

        public Task<SocialContactDetails?> GetContactByDeviceIdAsync(string deviceContactId) => throw new NotSupportedException();

        public Task<SocialContact?> SaveFromAddressBookAsync(string deviceContactId, string displayName, IReadOnlyList<string> phoneNumbers, ContactGroup? group) =>
            throw new NotSupportedException();

        public Task SetGroupAsync(Guid id, ContactGroup? group) => throw new NotSupportedException();

        public Task SetImportanceAsync(Guid id, ContactImportance importance) => throw new NotSupportedException();

        public Task DeleteContactAsync(Guid id) => throw new NotSupportedException();
    }
}

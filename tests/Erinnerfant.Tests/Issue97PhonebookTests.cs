using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The phonebook of the own phone function: listing, finding and editing address book contacts (issue #97).</summary>
public sealed class Issue97PhonebookTests
{
    private readonly FakeDeviceContactReader _reader = new();
    private readonly FakeDeviceContactWriter _writer = new();
    private readonly FakeContactPermissionService _permissions;
    private readonly PhonebookService _phonebook;

    public Issue97PhonebookTests()
    {
        _permissions = new FakeContactPermissionService(_reader, _writer);
        _phonebook = new PhonebookService(_reader, _writer, _permissions, NullLogger<PhonebookService>.Instance);
    }

    [Theory]
    [InlineData("0664 1234567", true)]
    [InlineData("+43 (664) 123-45/67", true)]
    [InlineData("112", true)]
    [InlineData("*100#", true)]
    [InlineData("12", false)]
    [InlineData("0664 12a4567", false)]
    [InlineData("43+664", false)]
    [InlineData("", false)]
    public void Numbers_AreCheckedForDialableCharacters(string number, bool valid)
    {
        Assert.Equal(valid, PhonebookValidation.IsValidNumber(number));
    }

    [Fact]
    public void Numbers_AndNames_AreTrimmedAndCollapsed()
    {
        Assert.Equal("0664 123", PhonebookValidation.NormalizeNumber("  0664   123 "));
        Assert.Equal("Anna Huber", PhonebookValidation.NormalizeName(" Anna \t Huber "));
        Assert.Equal(string.Empty, PhonebookValidation.NormalizeName(null));
    }

    [Fact]
    public void Validate_NamesTheFirstProblem()
    {
        Assert.Equal(PhonebookDraftError.NameMissing, PhonebookValidation.Validate(Draft(" ", "0664 1234567")));
        Assert.Equal(PhonebookDraftError.NumberMissing, PhonebookValidation.Validate(Draft("Anna", " ")));
        Assert.Equal(PhonebookDraftError.NumberInvalid, PhonebookValidation.Validate(Draft("Anna", "0664 1234567", "abc")));
        Assert.Equal(PhonebookDraftError.None, PhonebookValidation.Validate(Draft("Anna", "0664 1234567", "")));
    }

    [Fact]
    public void EditPlan_WritesOnlyWhatChanged()
    {
        var stored = new PhonebookContactDetails("k1", "Anna", [new PhonebookNumber(1, "0664 111"), new PhonebookNumber(2, "01 222"), new PhonebookNumber(3, "0676 333")]);
        var draft = new PhonebookContactDraft(
            "Anna Huber",
            [new PhonebookNumberDraft(1, "0664 111"), new PhonebookNumberDraft(2, "01 2222"), new PhonebookNumberDraft(null, "0699 444"), new PhonebookNumberDraft(null, " ")]);

        var plan = PhonebookEditPlan.Create(stored, draft);

        Assert.Equal("Anna Huber", plan.NewDisplayName);
        Assert.Equal([new PhonebookNumber(2, "01 2222")], plan.Updated);
        Assert.Equal([3L], plan.Removed);
        Assert.Equal(["0699 444"], plan.Added);
    }

    [Fact]
    public void EditPlan_OfAnUnchangedContact_IsEmpty()
    {
        var stored = new PhonebookContactDetails("k1", "Anna", [new PhonebookNumber(1, "0664 111")]);

        var plan = PhonebookEditPlan.Create(stored, new PhonebookContactDraft(" Anna ", [new PhonebookNumberDraft(1, "0664  111")]));

        Assert.True(plan.IsEmpty);
    }

    [Fact]
    public void EditPlan_TreatsAnUnknownOrRepeatedRowAsANewNumber()
    {
        var stored = new PhonebookContactDetails("k1", "Anna", [new PhonebookNumber(1, "0664 111")]);

        var plan = PhonebookEditPlan.Create(
            stored,
            new PhonebookContactDraft("Anna", [new PhonebookNumberDraft(1, "0664 111"), new PhonebookNumberDraft(1, "0664 999"), new PhonebookNumberDraft(77, "01 555")]));

        Assert.Empty(plan.Removed);
        Assert.Equal(["0664 999", "01 555"], plan.Added);
    }

    [Fact]
    public async Task Entries_AreSortedByName_WithoutContactsLackingANumber_AndWithoutRepeatedLines()
    {
        _reader.Contacts.Add(new DeviceContact("z", "Zora", ["0664 1234567", "+43 664 1234567"]));
        _reader.Contacts.Add(new DeviceContact("m", "Mail only", []));
        _reader.Contacts.Add(new DeviceContact("a", "anna", ["01 2345678"]));

        var entries = await _phonebook.GetEntriesAsync();

        Assert.Equal(["anna", "Zora"], entries.Select(e => e.DisplayName));
        Assert.Single(entries[1].PhoneNumbers);
    }

    [Fact]
    public async Task Entries_AreCachedUntilRefreshOrAChange()
    {
        _reader.Contacts.Add(new DeviceContact("a", "Anna", ["01 2345678"]));

        await _phonebook.GetEntriesAsync();
        await _phonebook.GetEntriesAsync();
        Assert.Equal(1, _reader.ReadCount);

        await _phonebook.GetEntriesAsync(refresh: true);
        Assert.Equal(2, _reader.ReadCount);
    }

    [Fact]
    public async Task WithoutReadAccess_ThePhonebookIsEmpty()
    {
        _reader.HasAccess = false;
        _reader.Contacts.Add(new DeviceContact("a", "Anna", ["01 2345678"]));

        Assert.Empty(await _phonebook.GetEntriesAsync());
        Assert.Equal(0, _reader.ReadCount);
    }

    [Fact]
    public async Task FindByNumber_MatchesAnyNotation_OfTheContactsReadLast()
    {
        _reader.Contacts.Add(new DeviceContact("a", "Anna", ["0664 1234567"]));
        Assert.Null(_phonebook.FindByNumber("+436641234567"));

        await _phonebook.GetEntriesAsync();

        Assert.Equal("Anna", _phonebook.FindByNumber("+436641234567")?.DisplayName);
        Assert.Null(_phonebook.FindByNumber("0699 7654321"));
        Assert.Null(_phonebook.FindByNumber(null));
    }

    [Fact]
    public async Task Save_OfAnIncompleteContact_WritesNothing()
    {
        var result = await _phonebook.SaveAsync(null, Draft("", "0664 1234567"));

        Assert.Equal(PhonebookChangeStatus.Invalid, result.Status);
        Assert.Equal(PhonebookDraftError.NameMissing, result.Error);
        Assert.Empty(_writer.Created);
    }

    [Fact]
    public async Task Save_OfANewContact_CreatesItWithCleanedUpValues_AndRaisesChanged()
    {
        var changed = 0;
        _phonebook.Changed += (_, _) => changed++;

        var result = await _phonebook.SaveAsync(null, Draft(" Anna  Huber ", " 0664 1234567 ", ""));

        Assert.True(result.Succeeded);
        Assert.Equal("new-1", result.ContactId);
        var created = Assert.Single(_writer.Created);
        Assert.Equal("Anna Huber", created.Name);
        Assert.Equal(["0664 1234567"], created.Numbers);
        Assert.Equal(1, changed);
    }

    [Fact]
    public async Task Save_WithoutWriteAccess_AsksOnce_AndReportsARefusal()
    {
        _writer.HasWriteAccess = false;
        _permissions.GrantWrite = false;

        var result = await _phonebook.SaveAsync(null, Draft("Anna", "0664 1234567"));

        Assert.Equal(PhonebookChangeStatus.PermissionDenied, result.Status);
        Assert.Equal(1, _permissions.WriteRequests);
        Assert.Empty(_writer.Created);
    }

    [Fact]
    public async Task Save_WithoutWriteAccess_ContinuesOnceGranted()
    {
        _writer.HasWriteAccess = false;

        var result = await _phonebook.SaveAsync(null, Draft("Anna", "0664 1234567"));

        Assert.True(result.Succeeded);
        Assert.Equal(1, _permissions.WriteRequests);
    }

    [Fact]
    public async Task Save_OfAnExistingContact_AppliesThePlan()
    {
        _writer.Stored["k1"] = new PhonebookContactDetails("k1", "Anna", [new PhonebookNumber(5, "0664 111")]);

        var result = await _phonebook.SaveAsync("k1", new PhonebookContactDraft("Anna", [new PhonebookNumberDraft(5, "0664 1112")]));

        Assert.True(result.Succeeded);
        var (id, plan) = Assert.Single(_writer.Applied);
        Assert.Equal("k1", id);
        Assert.Equal([new PhonebookNumber(5, "0664 1112")], plan.Updated);
    }

    [Fact]
    public async Task Save_WithoutChanges_WritesNothing()
    {
        _writer.Stored["k1"] = new PhonebookContactDetails("k1", "Anna", [new PhonebookNumber(5, "0664 111")]);

        var result = await _phonebook.SaveAsync("k1", new PhonebookContactDraft("Anna", [new PhonebookNumberDraft(5, "0664 111")]));

        Assert.True(result.Succeeded);
        Assert.Empty(_writer.Applied);
    }

    [Fact]
    public async Task Save_OfAContactDeletedMeanwhile_ReportsNotFound()
    {
        var result = await _phonebook.SaveAsync("gone", Draft("Anna", "0664 1234567"));

        Assert.Equal(PhonebookChangeStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Save_WhenWritingFails_ReportsAFailureWithoutThrowing()
    {
        _writer.ThrowOnWrite = true;

        var result = await _phonebook.SaveAsync(null, Draft("Anna", "0664 1234567"));

        Assert.Equal(PhonebookChangeStatus.Failed, result.Status);
    }

    [Fact]
    public async Task Delete_RemovesTheContact_AndReportsAMissingOne()
    {
        _writer.Stored["k1"] = new PhonebookContactDetails("k1", "Anna", []);

        Assert.Equal(PhonebookChangeStatus.Done, await _phonebook.DeleteAsync("k1"));
        Assert.Equal(PhonebookChangeStatus.NotFound, await _phonebook.DeleteAsync("k1"));

        _writer.ThrowOnWrite = true;
        Assert.Equal(PhonebookChangeStatus.Failed, await _phonebook.DeleteAsync("k2"));
    }

    [Fact]
    public async Task OnAPlatformWithoutWriter_NothingCanBeChanged()
    {
        _writer.IsSupported = false;

        Assert.False(_phonebook.CanEdit);
        Assert.Equal(PhonebookChangeStatus.PermissionDenied, await _phonebook.DeleteAsync("k1"));
        Assert.Equal(0, _permissions.WriteRequests);
    }

    [Fact]
    public void Manifest_DeclaresWriteContacts_AndCouplesReadCallLogToDialer()
    {
        var manifest = File.ReadAllText(Path.Combine(RepositoryRoot(), "Platforms", "Android", "AndroidManifest.xml"));
        var inCall = File.ReadAllText(Path.Combine(RepositoryRoot(), "Platforms", "Android", "Services", "Phone", "ErinnerfantInCallService.cs"));

        Assert.Contains("android.permission.WRITE_CONTACTS", manifest, StringComparison.Ordinal);
        if (manifest.Contains("READ_CALL_LOG\"", StringComparison.Ordinal))
        {
            Assert.Contains("BIND_INCALL_SERVICE", inCall, StringComparison.Ordinal);
            Assert.Contains("READ_CALL_LOG", Models.PermissionOverview.PermissionCatalog.CatalogedManifestPermissions);
        }
    }

    internal static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Erinnerfant.csproj")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("The repository root was not found.");
    }

    private static PhonebookContactDraft Draft(string name, params string[] numbers) =>
        new(name, numbers.Select(n => new PhonebookNumberDraft(null, n)).ToList());
}

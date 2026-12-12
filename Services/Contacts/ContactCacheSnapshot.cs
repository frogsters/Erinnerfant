using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// The contacts as last loaded by the <see cref="IContactCacheService"/>.
/// </summary>
/// <param name="Contacts">The stored contacts.</param>
/// <param name="LoadedAtUtc">When they were loaded.</param>
public sealed record ContactCacheSnapshot(IReadOnlyList<SocialContact> Contacts, DateTimeOffset LoadedAtUtc);

/// <summary>
/// The result of <see cref="IContactCacheService.RefreshAsync"/>.
/// </summary>
/// <param name="Snapshot">The freshly loaded contacts.</param>
/// <param name="Changed">Whether anything shown on the start page differs from the previous snapshot.</param>
public sealed record ContactCacheRefresh(ContactCacheSnapshot Snapshot, bool Changed);

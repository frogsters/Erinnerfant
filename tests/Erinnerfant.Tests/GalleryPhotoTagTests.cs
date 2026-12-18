using Erinnerfant.Data;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Models.Knowledge;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Knowledge;
using Erinnerfant.Services.Photos;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class GalleryPhotoTagTests
{
    [Fact]
    public async Task AddAndRemovePhotoTags_DeduplicatesAndSyncsKnowledgeDatabase()
    {
        await using var db = new TestDatabase();
        var tempDir = Path.Combine(Path.GetTempPath(), $"erinnerfant-tags-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var galleryRepo = new PhotoGalleryRepository(db.Provider);
            var tagRepo = new GalleryPhotoTagRepository(db.Provider);
            var knowledgeRepo = new KnowledgeRepository(db.Provider);
            var writer = new KnowledgeWriter(knowledgeRepo, TimeProvider.System, new FakeSettingsService(), NullLogger<KnowledgeWriter>.Instance);
            var service = new PhotoGalleryService(
                galleryRepo,
                new GalleryStorageOptions(tempDir),
                TimeProvider.System,
                NullLogger<PhotoGalleryService>.Instance,
                tagRepo,
                writer);

            var gallery = await service.CreateGalleryAsync("Familie");
            gallery.IsEnabledForGames = true;
            await service.UpdateGalleryAsync(gallery);

            var import = await service.AddPhotosAsync(gallery.Id, [
                new PickedPhotoFile("pic.jpg", _ => Task.FromResult<Stream>(new MemoryStream([1, 2, 3, 4])))
            ]);
            var photoId = import.Added[0].Photo.Id;

            var t1 = await service.AddPhotoTagAsync(photoId, GalleryPhotoTagKind.Person, "Anna");
            var dup = await service.AddPhotoTagAsync(photoId, GalleryPhotoTagKind.Person, " anna ");
            var t2 = await service.AddPhotoTagAsync(photoId, GalleryPhotoTagKind.Place, "Stadtpark");

            Assert.NotNull(t1);
            Assert.NotNull(dup);
            Assert.NotNull(t2);
            Assert.Equal(t1.Id, dup.Id);

            var tags = await service.GetPhotoTagsAsync(photoId);
            Assert.Equal(2, tags.Count);

            var entry = await knowledgeRepo.GetBySourceAsync(KnowledgeSourceKind.Galleries, photoId);
            Assert.NotNull(entry);
            var ctx = KnowledgeContext.FromJson(entry.ContextJson);
            Assert.Contains("Anna", ctx.PersonNames!);
            Assert.Contains("Stadtpark", ctx.PlaceNames!);

            await service.RemovePhotoTagAsync(t1.Id);
            var remaining = await service.GetPhotoTagsAsync(photoId);
            Assert.Single(remaining);
            Assert.Equal(GalleryPhotoTagKind.Place, remaining[0].Kind);

            await service.DeletePhotoAsync(photoId);
            Assert.Empty(await tagRepo.GetTagsForPhotoAsync(photoId));
            Assert.Null(await knowledgeRepo.GetBySourceAsync(KnowledgeSourceKind.Galleries, photoId));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}

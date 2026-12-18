using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class PictureRiddleQuestionSourceTests
{
    [Fact]
    public async Task GetPrompts_OnlyUsesKnownNonExcludedGamePhotos_AndBuildsPersonPlaceAndGalleryQuestions()
    {
        await using var db = new TestDatabase();
        var tempDir = Path.Combine(Path.GetTempPath(), $"erinnerfant-riddle-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var galleryRepo = new PhotoGalleryRepository(db.Provider);
            var tagRepo = new GalleryPhotoTagRepository(db.Provider);
            var viewRepo = new PhotoViewRepository(db.Provider);
            var personRepo = new PersonRepository(db.Provider);
            var placeRepo = new PlaceRepository(db.Provider);
            var gallerySvc = new PhotoGalleryService(
                galleryRepo,
                new GalleryStorageOptions(tempDir),
                TimeProvider.System,
                NullLogger<PhotoGalleryService>.Instance,
                tagRepo,
                photoViews: viewRepo);

            await personRepo.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Anna", Relationship = "Tochter" });
            await personRepo.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Peter", Relationship = "Sohn" });
            await placeRepo.SavePlaceAsync(new Place { Id = Guid.NewGuid(), Name = "Stadtpark" });
            await placeRepo.SavePlaceAsync(new Place { Id = Guid.NewGuid(), Name = "See" });

            var fam = await gallerySvc.CreateGalleryAsync("Familie");
            fam.IsEnabledForGames = true;
            await gallerySvc.UpdateGalleryAsync(fam);

            var priv = await gallerySvc.CreateGalleryAsync("Privat");
            priv.IsEnabledForGames = false;
            await gallerySvc.UpdateGalleryAsync(priv);

            var impFam = await gallerySvc.AddPhotosAsync(fam.Id, [
                new PickedPhotoFile("a.jpg", _ => Task.FromResult<Stream>(new MemoryStream([1, 2, 3]))),
                new PickedPhotoFile("b.jpg", _ => Task.FromResult<Stream>(new MemoryStream([4, 5, 6]))),
                new PickedPhotoFile("c.jpg", _ => Task.FromResult<Stream>(new MemoryStream([7, 8, 9]))),
                new PickedPhotoFile("d.jpg", _ => Task.FromResult<Stream>(new MemoryStream([10, 11, 12]))),
            ]);
            var impPriv = await gallerySvc.AddPhotosAsync(priv.Id, [
                new PickedPhotoFile("p.jpg", _ => Task.FromResult<Stream>(new MemoryStream([13, 14, 15]))),
            ]);

            var p1 = impFam.Added[0].Photo.Id; // Person tag, 3 views -> eligible
            var p2 = impFam.Added[1].Photo.Id; // Place tag, 3 views -> eligible
            var p3 = impFam.Added[2].Photo.Id; // Only 2 views -> NOT eligible
            var p4 = impFam.Added[3].Photo.Id; // 5 views, excluded ("Kenne ich nicht") -> NOT eligible
            var pPriv = impPriv.Added[0].Photo.Id; // 5 views, gallery not enabled -> NOT eligible

            await gallerySvc.AddPhotoTagAsync(p1, GalleryPhotoTagKind.Person, "Anna");
            await gallerySvc.AddPhotoTagAsync(p2, GalleryPhotoTagKind.Place, "Stadtpark");
            await gallerySvc.AddPhotoTagAsync(p3, GalleryPhotoTagKind.Person, "Peter");
            await gallerySvc.AddPhotoTagAsync(p4, GalleryPhotoTagKind.Person, "Anna");
            await gallerySvc.AddPhotoTagAsync(pPriv, GalleryPhotoTagKind.Person, "Anna");

            await viewRepo.SaveAsync(new PhotoViewRecord { PhotoId = p1, ViewCount = 3 });
            await viewRepo.SaveAsync(new PhotoViewRecord { PhotoId = p2, ViewCount = 4 });
            await viewRepo.SaveAsync(new PhotoViewRecord { PhotoId = p3, ViewCount = 2 });
            await viewRepo.SaveAsync(new PhotoViewRecord { PhotoId = p4, ViewCount = 5, IsExcludedFromRiddle = true });
            await viewRepo.SaveAsync(new PhotoViewRecord { PhotoId = pPriv, ViewCount = 5 });

            var source = new PictureRiddleQuestionSource(
                gallerySvc,
                viewRepo,
                personRepo,
                placeRepo,
                NullLogger<PictureRiddleQuestionSource>.Instance);

            var prompts = await source.GetPromptsAsync(new QuizQuestionRequest(new DateOnly(2026, 12, 18), Count: 5));

            Assert.Equal(2, prompts.Count);
            Assert.All(prompts, p =>
            {
                Assert.True(p.SupportsDontKnow);
                Assert.True(p.PhotoId == p1 || p.PhotoId == p2);
                Assert.True(p.HasImage || p.HasOptionImages);
            });
            Assert.Contains(prompts, p => p.PhotoId == p1 && p.CorrectOption == "Anna");
            Assert.Contains(prompts, p => p.PhotoId == p2 && p.CorrectOption == "Stadtpark");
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

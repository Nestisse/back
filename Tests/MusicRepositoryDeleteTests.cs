using Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Tests;

public class MusicRepositoryDeleteTests : IDisposable
{
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly AppDB _db;
    private readonly MusicRepository _repository;

    public MusicRepositoryDeleteTests()
    {
        (_connection, _db) = SqliteCatalogTestDb.Create();
        _repository = new MusicRepository(_db);
    }

    [Fact]
    public async Task DeleteAsync_RemovesMusic_AndFingerprintsViaForeignKeyCascade()
    {
        var artist = new ArtistEntity { Name = "Cascade Artist" };
        _db.Artists.Add(artist);
        await _db.SaveChangesAsync();

        var album = new AlbumEntity
        {
            Title = "Cascade Album",
            ArtistId = artist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2024,
        };
        _db.Albums.Add(album);
        await _db.SaveChangesAsync();

        var music = new MusicEntity
        {
            Title = "Cascade Track",
            Duration = 180,
            AlbumId = album.Id,
        };
        _db.Musics.Add(music);
        await _db.SaveChangesAsync();

        _db.Fingerprints.AddRange(
            new FingerprintEntity { MusicId = music.Id, Token = 42, AnchorTime = 100 },
            new FingerprintEntity { MusicId = music.Id, Token = 99, AnchorTime = 200 });
        await _db.SaveChangesAsync();

        (await _db.Fingerprints.CountAsync(f => f.MusicId == music.Id)).Should().Be(2);

        await _repository.DeleteAsync(music.Id);

        (await _db.Musics.FindAsync(music.Id)).Should().BeNull();
        (await _db.Fingerprints.CountAsync(f => f.MusicId == music.Id)).Should().Be(0);
    }

    [Fact]
    public async Task DeleteAsync_PrunesFeaturingOnlyArtist()
    {
        var mainArtist = new ArtistEntity { Name = "Main" };
        var guest = new ArtistEntity { Name = "Guest" };
        _db.Artists.AddRange(mainArtist, guest);
        await _db.SaveChangesAsync();

        var album = new AlbumEntity
        {
            Title = "LP",
            ArtistId = mainArtist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2024,
        };
        _db.Albums.Add(album);
        await _db.SaveChangesAsync();

        var music = new MusicEntity
        {
            Title = "Feat Track",
            Duration = 90,
            AlbumId = album.Id,
            FeaturingArtists = [guest],
        };
        _db.Musics.Add(music);
        await _db.SaveChangesAsync();

        await _repository.DeleteAsync(music.Id);

        (await _db.Artists.AsNoTracking().AnyAsync(a => a.Id == guest.Id)).Should().BeFalse();
        (await _db.Artists.AsNoTracking().AnyAsync(a => a.Id == mainArtist.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_WhenMusicMissing_IsNoOp()
    {
        await _repository.DeleteAsync(999_999);

        (await _db.Fingerprints.CountAsync()).Should().Be(0);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}

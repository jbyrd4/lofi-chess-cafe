// The library database (library.db in the library folder).
//
// The schema is built from the classes in Entities/ and kept up to date with EF Core
// migrations (Migrations/), so an existing library is upgraded in place when the app updates.
// To change the schema: edit an entity, then run from the repository folder
//   dotnet ef migrations add <Name> --project src/ChessLoFi.Data
// (the design doc asks that schema changes after phase 1 are agreed first).

using ChessLoFi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChessLoFi.Data;

public class LibraryDbContext : DbContext
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options) : base(options)
    {
    }

    public DbSet<Game> Games => Set<Game>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<PlayerAlias> PlayerAliases => Set<PlayerAlias>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<GameTag> GameTags => Set<GameTag>();
    public DbSet<GamePlaylist> GamePlaylists => Set<GamePlaylist>();
    public DbSet<GamePlaylistItem> GamePlaylistItems => Set<GamePlaylistItem>();
    public DbSet<GameUsage> GameUsages => Set<GameUsage>();
    public DbSet<Track> Tracks => Set<Track>();
    public DbSet<MusicPlaylist> MusicPlaylists => Set<MusicPlaylist>();
    public DbSet<MusicPlaylistItem> MusicPlaylistItems => Set<MusicPlaylistItem>();
    public DbSet<ImageAsset> Images => Set<ImageAsset>();

    /// <summary>Opens (and creates or upgrades) the database file at the given path.</summary>
    public static LibraryDbContext Open(string databaseFile)
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseSqlite($"Data Source={databaseFile}")
            .Options;
        var db = new LibraryDbContext(options);
        db.Database.Migrate();
        return db;
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Game>(game =>
        {
            game.HasOne(g => g.White).WithMany().HasForeignKey(g => g.WhiteId).OnDelete(DeleteBehavior.Restrict);
            game.HasOne(g => g.Black).WithMany().HasForeignKey(g => g.BlackId).OnDelete(DeleteBehavior.Restrict);
            game.HasOne(g => g.Event).WithMany(e => e.Games).HasForeignKey(g => g.EventId).OnDelete(DeleteBehavior.SetNull);
            game.HasIndex(g => g.DuplicateKey);
            game.HasIndex(g => g.Year);
            game.HasIndex(g => g.Eco);
        });

        model.Entity<Player>().HasIndex(p => p.Name).IsUnique();
        model.Entity<PlayerAlias>().HasIndex(a => a.Alias).IsUnique();
        model.Entity<Event>().HasIndex(e => new { e.Name, e.StartYear });
        model.Entity<Tag>().HasIndex(t => t.Name).IsUnique();

        model.Entity<GameTag>().HasKey(gt => new { gt.GameId, gt.TagId });

        model.Entity<GamePlaylistItem>().HasIndex(i => new { i.PlaylistId, i.Position });
        model.Entity<GameUsage>().HasIndex(u => new { u.GameId, u.PlayedAt });

        model.Entity<Track>().HasIndex(t => t.FilePath).IsUnique();
        model.Entity<Track>().HasIndex(t => t.Style);
        model.Entity<MusicPlaylistItem>().HasIndex(i => new { i.PlaylistId, i.Position });
        model.Entity<ImageAsset>().HasIndex(i => i.FilePath).IsUnique();
    }
}

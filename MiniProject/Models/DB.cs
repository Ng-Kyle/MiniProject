using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniProject.Models;

#nullable disable warnings

public class DB(DbContextOptions options) : DbContext(options)
{
    public DbSet<User> Users {  get; set; }
    public DbSet<Member> Members { get; set; }
    public DbSet<Admin> Admins { get; set; }
    public DbSet<SupAdmin> SupAdmin { get; set; }
    public DbSet<Subscription> Subscriptions { get; set; }
    public DbSet<Bookmark> Bookmarks { get; set; }
    public DbSet<ReadingHistory> ReadingHistories { get; set; }
    public DbSet<Comment> Comments { get; set; }
    public DbSet<Genre> Genres { get; set; }
    public DbSet<ArticleImage> ArticleImages { get; set; }
    public DbSet<Advertisement> Advertisements { get; set; }
    public DbSet<Article> Articles { get; set; }
    public DbSet<Reporter> Reporters { get; set; }
}

public class User
{
    public int UserId { get; set; }
    [MaxLength(100)]
    public string FirstName { get; set; }
    [MaxLength(100)]
    public string LastName { get; set; }
    [MaxLength(255)]
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public string Role => GetType().Name;
    [MaxLength(64)]
    public string? ResetTokenHash { get; set; }
    public DateTime? ResetTokenExpiry { get; set; }

}

public class Member : User 
{
    public Subscription? Subscription { get; set; }
    public List<Comment> Comments { get; set; } = [];
    public List<Bookmark> Bookmark { get; set; } = [];
    public List<ReadingHistory> ReadingHistory { get; set; } = [];
    public bool IsBlocked { get; set; }


}

public class SupAdmin : User { }

public class Admin : User { }
public class Reporter : User 
{
    public List<Article> Articles { get; set; } = [];
}

public class Subscription
{
    public int SubscriptionId { get; set; }
    public bool IsActive {  get; set; }
    public int UserId { get; set; }
    [ForeignKey("UserId")]
    public Member Member { get; set; }
}
public class Advertisement
{
    public int AdvertisementId { get; set; }
    public string Title { get; set; }
    public string ImageLink { get; set; }
    public string TargetURL { get; set; }
    public string Position { get; set; }
    public bool IsActive { get; set; }
}

public class Genre
{
    public int GenreId { get; set; }
    public string Name { get; set; }
    public List<Article> Articles { get; set; } = [];
}
public class ArticleImage
{
    public int ArticleImageId { get; set; }
    public string ImageLink { get; set; }
    public Article Article { get; set; }
}
public class Article
{
    public int ArticleId { get; set; }
    public string Title { get; set; }
    public string HTMLContent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string Status { get; set; }
    public Reporter Reporter { get; set; }
    public List<Bookmark> Bookmarks { get; set; } = [];
    public List<ReadingHistory> ReadingHistory { get; set; } = [];
    public Genre Genre { get; set; }
    public List<ArticleImage> ArticleImages { get; set; } = [];
    public List<Comment> Comments { get; set; } = [];
}
public class Bookmark
{
    public int BookmarkId { get; set; }
    public Article Article { get; set; }
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public Member Member { get; set; }
}
public class ReadingHistory
{
    public int ReadingHistoryId { get; set; }
    public Article Article { get; set; }
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public Member Member { get; set; }
}
public class Comment
{
    public int CommentId { get; set; }
    public string Text { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Article Article { get; set; }
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public Member? Member { get; set; }
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public Reporter? Reporter { get; set; }
    public int? ParentCommentId { get; set; }
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public Comment? ParentComment { get; set; }
    public List<Comment> Replies { get; set; } = [];
}
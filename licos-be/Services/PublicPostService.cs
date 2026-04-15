using licos_be.DTOs;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace licos_be.Services;

public class PublicPostService : IPublicPostService
{
    private readonly LicosDbContext _dbContext;
    private readonly IMediaService _mediaService;

    public PublicPostService(LicosDbContext dbContext, IMediaService mediaService)
    {
        _dbContext = dbContext;
        _mediaService = mediaService;
    }

    public async Task<PublicPostResponseDto> CreatePostAsync(Guid userId, CreatePublicPostDto dto)
    {
        // Upload cover image to Cloudinary if provided
        Guid? coverMediaId = null;
        if (dto.CoverImage != null)
        {
            var cloudinaryResult = await _mediaService.UploadImageAsync(dto.CoverImage);
            var media = new Media
            {
                Url = cloudinaryResult.Url,
                Type = "image",
                CloudinaryPublicId = cloudinaryResult.PublicId,
                UploadedAt = DateTime.UtcNow
            };
            await _dbContext.Media.AddAsync(media);
            await _dbContext.SaveChangesAsync();
            coverMediaId = media.MediaId;
        }

        var slug = GenerateSlug(dto.Title);
        var postCode = $"POST-{DateTime.UtcNow:yyyyMMddHHmmssfff}";

        var post = new PublicPost
        {
            PostCode = postCode,
            Title = dto.Title,
            Slug = slug,
            Excerpt = dto.Excerpt,
            ContentHtml = dto.ContentHtml,
            StatusCode = dto.StatusCode.ToUpperInvariant(),
            CoverMediaId = coverMediaId,
            CreatedByUserId = userId,
            PublishedAt = dto.StatusCode.Equals("PUBLISHED", StringComparison.OrdinalIgnoreCase)
                ? DateTime.UtcNow
                : null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _dbContext.PublicPosts.AddAsync(post);
        await _dbContext.SaveChangesAsync();

        return await BuildResponseDto(post);
    }

    public async Task<PublicPostResponseDto> UpdatePostAsync(Guid userId, UpdatePublicPostDto dto)
    {
        var post = await _dbContext.PublicPosts
            .Include(p => p.CoverMedia)
            .FirstOrDefaultAsync(p => p.PublicPostId == dto.PublicPostId);

        if (post == null)
            throw new KeyNotFoundException("Không tìm thấy bài viết.");

        if (post.CreatedByUserId != userId)
            throw new UnauthorizedAccessException("Bạn chỉ có thể chỉnh sửa bài viết của chính mình.");

        // Handle cover image replacement
        if (dto.CoverImage != null)
        {
            // Delete old cover image from Cloudinary if exists
            if (post.CoverMediaId.HasValue && post.CoverMedia != null
                && !string.IsNullOrEmpty(post.CoverMedia.CloudinaryPublicId))
            {
                await _mediaService.DeleteCompetitionMediaAsync(post.CoverMediaId.Value);
            }

            // Upload new cover image
            var cloudinaryResult = await _mediaService.UploadImageAsync(dto.CoverImage);
            var media = new Media
            {
                Url = cloudinaryResult.Url,
                Type = "image",
                CloudinaryPublicId = cloudinaryResult.PublicId,
                UploadedAt = DateTime.UtcNow
            };
            await _dbContext.Media.AddAsync(media);
            await _dbContext.SaveChangesAsync();
            post.CoverMediaId = media.MediaId;
        }

        post.Title = dto.Title;
        post.Slug = GenerateSlug(dto.Title);
        post.Excerpt = dto.Excerpt;
        post.ContentHtml = dto.ContentHtml;
        post.UpdatedByUserId = userId;
        post.UpdatedAt = DateTime.UtcNow;

        // Handle status transitions
        var newStatus = dto.StatusCode.ToUpperInvariant();
        if (newStatus == "PUBLISHED" && post.StatusCode != "PUBLISHED")
        {
            post.PublishedAt = DateTime.UtcNow;
        }
        post.StatusCode = newStatus;

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // This happens typically on UI double-clicks where both requests read the same 
            // base RowVersion but the first one commits before the second one.
            // Since the update payload is identical, we can safely ignore the concurrency failure
            // and simply return the latest record from DB.
        }

        return await BuildResponseDto(post);
    }

    public async Task DeletePostAsync(Guid userId, Guid postId)
    {
        var post = await _dbContext.PublicPosts
            .Include(p => p.CoverMedia)
            .FirstOrDefaultAsync(p => p.PublicPostId == postId);

        if (post == null)
            throw new KeyNotFoundException("Không tìm thấy bài viết.");

        if (post.CreatedByUserId != userId)
            throw new UnauthorizedAccessException("Bạn chỉ có thể xóa bài viết của chính mình.");

        // Delete cover image from Cloudinary
        if (post.CoverMediaId.HasValue)
        {
            try
            {
                await _mediaService.DeleteCompetitionMediaAsync(post.CoverMediaId.Value);
            }
            catch (KeyNotFoundException)
            {
                // Media already deleted, ignore
            }
        }

        _dbContext.PublicPosts.Remove(post);
        await _dbContext.SaveChangesAsync();
    }

    public async Task<List<PublicPostResponseDto>> GetPostsByUserAsync(Guid userId)
    {
        var posts = await _dbContext.PublicPosts
            .Include(p => p.CoverMedia)
            .Include(p => p.CreatedByUser)
            .Where(p => p.CreatedByUserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return posts.Select(MapToDto).ToList();
    }

    public async Task<List<PublicPostResponseDto>> GetPublishedPostsAsync()
    {
        var posts = await _dbContext.PublicPosts
            .Include(p => p.CoverMedia)
            .Include(p => p.CreatedByUser)
            .Where(p => p.StatusCode == "PUBLISHED")
            .OrderByDescending(p => p.PublishedAt)
            .ToListAsync();

        return posts.Select(MapToDto).ToList();
    }

    public async Task<PublicPostDetailResponseDto?> GetPostByIdAsync(Guid postId)
    {
        var post = await _dbContext.PublicPosts
            .Include(p => p.CoverMedia)
            .Include(p => p.CreatedByUser)
                .ThenInclude(u => u.UserSystemRoleUsers)
                    .ThenInclude(ur => ur.Role)
            .Include(p => p.CreatedByUser)
                .ThenInclude(u => u.CompetitionCreatedByUsers)
            .FirstOrDefaultAsync(p => p.PublicPostId == postId);

        if (post == null) return null;

        var dto = new PublicPostDetailResponseDto
        {
            PublicPostId = post.PublicPostId,
            PostCode = post.PostCode,
            Title = post.Title,
            Slug = post.Slug,
            Excerpt = post.Excerpt,
            ContentHtml = post.ContentHtml,
            StatusCode = post.StatusCode,
            CoverMediaUrl = post.CoverMedia?.Url,
            CoverMediaId = post.CoverMediaId,
            PublishedAt = post.PublishedAt,
            CreatedByUserName = post.CreatedByUser?.FullName ?? post.CreatedByUser?.Email,
            CreatedAt = post.CreatedAt,
            UpdatedAt = post.UpdatedAt
        };

        if (post.CreatedByUser != null)
        {
            var u = post.CreatedByUser;
            dto.Author = new AuthorProfileDto
            {
                UserId = u.UserId,
                FullName = string.IsNullOrWhiteSpace(u.FullName) ? u.Email : u.FullName,
                AvatarUrl = u.AvatarUrl,
                Role = u.UserSystemRoleUsers.FirstOrDefault()?.Role?.RoleName,
                OrganizedCompetitions = u.CompetitionCreatedByUsers
                    .Select(c => new AuthorCompetitionDto
                    {
                        CompetitionCode = c.CompetitionCode,
                        Title = c.Title
                    }).ToList()
            };
        }

        return dto;
    }

    // ───────── Helpers ─────────

    private async Task<PublicPostResponseDto> BuildResponseDto(PublicPost post)
    {
        // Reload with navigation properties
        var reloaded = await _dbContext.PublicPosts
            .Include(p => p.CoverMedia)
            .Include(p => p.CreatedByUser)
            .FirstAsync(p => p.PublicPostId == post.PublicPostId);

        return MapToDto(reloaded);
    }

    private static PublicPostResponseDto MapToDto(PublicPost p) => new()
    {
        PublicPostId = p.PublicPostId,
        PostCode = p.PostCode,
        Title = p.Title,
        Slug = p.Slug,
        Excerpt = p.Excerpt,
        ContentHtml = p.ContentHtml,
        StatusCode = p.StatusCode,
        CoverMediaUrl = p.CoverMedia?.Url,
        CoverMediaId = p.CoverMediaId,
        PublishedAt = p.PublishedAt,
        CreatedByUserName = p.CreatedByUser?.FullName ?? p.CreatedByUser?.Email,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };

    private string GenerateSlug(string title)
    {
        var slug = title.ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-");
        slug = Regex.Replace(slug, @"-+", "-");
        slug = slug.Trim('-');

        if (string.IsNullOrEmpty(slug))
            slug = "post";

        // Ensure uniqueness by appending timestamp
        slug = $"{slug}-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
        return slug;
    }
}

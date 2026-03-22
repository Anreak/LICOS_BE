using licos_be.DTOs;

namespace licos_be.Interfaces.IServices;

public interface IPublicPostService
{
    Task<PublicPostResponseDto> CreatePostAsync(Guid userId, CreatePublicPostDto dto);
    Task<PublicPostResponseDto> UpdatePostAsync(Guid userId, UpdatePublicPostDto dto);
    Task DeletePostAsync(Guid userId, Guid postId);
    Task<List<PublicPostResponseDto>> GetPostsByUserAsync(Guid userId);
    Task<List<PublicPostResponseDto>> GetPublishedPostsAsync();
    Task<PublicPostDetailResponseDto?> GetPostByIdAsync(Guid postId);
}

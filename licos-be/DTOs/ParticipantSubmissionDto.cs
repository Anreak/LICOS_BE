using System;

namespace licos_be.DTOs
{
    public class ParticipantSubmissionDto
    {
        public Guid SubmissionId { get; set; }
        public Guid? TeamId { get; set; }
        public string? TeamName { get; set; }
        public Guid? UserId { get; set; }
        public string? UserName { get; set; }
    }
}

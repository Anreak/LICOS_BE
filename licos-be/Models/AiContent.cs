using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class AiContent
{
    public Guid ContentId { get; set; }

    public Guid? CompetitionId { get; set; }

    public string? PromptUsed { get; set; }

    public string? GeneratedOutput { get; set; }

    public string? Type { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Competition? Competition { get; set; }
}

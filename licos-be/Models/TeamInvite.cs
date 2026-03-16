using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace licos_be.Models;

public partial class TeamInvite
{
    public Guid InviteId { get; set; }
    
    public Guid TeamId { get; set; }
    
    public Guid ReceiverId { get; set; }
    
    public byte State { get; set; } // 0 = Pending, 1 = Accepted, 2 = Declined, 3 = Voided
    
    public DateTime InvitedAt { get; set; }
    
    public virtual User Receiver { get; set; } = null!;

    public virtual Team Team { get; set; } = null!;
    public virtual User Receiver { get; set; } = null!;
}

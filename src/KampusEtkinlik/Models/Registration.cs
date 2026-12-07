using System;
using System.Collections.Generic;

namespace KampusEtkinlik.Models;

public partial class Registration
{
    public int EventId { get; set; }

    public int UserId { get; set; }

    public DateTime RegisteredAtUtc { get; set; }

    public virtual Event Event { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}

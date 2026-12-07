using System;
using System.Collections.Generic;

namespace KampusEtkinlik.Models;

public partial class Event
{
    public int Id { get; set; }

    public int ClubId { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Location { get; set; } = null!;

    public DateTime StartsAtUtc { get; set; }

    public DateTime EndsAtUtc { get; set; }

    public int Capacity { get; set; }

    public virtual Club Club { get; set; } = null!;

    public virtual ICollection<Registration> Registrations { get; set; } = new List<Registration>();
}

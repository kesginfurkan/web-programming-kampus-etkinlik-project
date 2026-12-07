using System;
using System.Collections.Generic;

namespace KampusEtkinlik.Models;

public partial class Role
{
    public string Code { get; set; } = null!;

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}

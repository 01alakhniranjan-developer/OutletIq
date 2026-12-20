using OutletIQ.Domain.Common;

namespace OutletIQ.Domain.Entities;

public class Category : Entity
{
    private Category() { }

    public Category(string name) => Name = name.Trim();

    public string Name { get; private set; } = null!;
}

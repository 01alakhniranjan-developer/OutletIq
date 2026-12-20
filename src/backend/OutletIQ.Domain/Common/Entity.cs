namespace OutletIQ.Domain.Common;

/// <summary>
/// Base class for every entity. Ids are GUIDs so that offline clients (POS devices)
/// can create records with their final identity before they ever talk to the server.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}

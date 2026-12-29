namespace Notifications.Core;

// The connections through which signed-in users receive notifications right now.
public interface IOpenConnections
{
    void CloseAll(Guid userId);
}

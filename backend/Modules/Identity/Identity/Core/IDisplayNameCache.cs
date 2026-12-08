namespace Identity.Core;

// Display names by user, kept for a short time so that modules showing names next to their
// content do not query Identity's database on every display. Only the display name is cached;
// roles, the e-mail address and whether a user exists never are.
internal interface IDisplayNameCache
{
    string? Find(Guid userId);

    void Store(Guid userId, string displayName);
}

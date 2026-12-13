using Chats.Core.Chats;
using Chats.Core.Messages;
using Notifications.Contracts;
using Shared.Domain.Exceptions;

namespace Chats.Core.ChatModeration;

// The caller's administrator role arrives as a plain bool from the controller; who is privileged
// is decided by ChatPrivilegesLookup, never by the chat itself.
// Muting and unmuting notify the target after the save, in the Notifications module's own transaction:
// if sending fails, the mute stays saved and the moderator gets the error.
public sealed class ChatModerationService
{
    private const string ModerationNotificationType = "chats.moderation";

    private readonly IChatRepository _chatRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly ChatPrivilegesLookup _privilegesLookup;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public ChatModerationService(
        IChatRepository chatRepository,
        IMessageRepository messageRepository,
        ChatPrivilegesLookup privilegesLookup,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _chatRepository = chatRepository;
        _messageRepository = messageRepository;
        _privilegesLookup = privilegesLookup;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task DeleteMessageAsync(Subject subject, Guid messageId, Guid moderatorId, bool moderatorIsAdministrator)
    {
        var chat = await GetChatAsync(subject);
        var message = await _messageRepository.GetByIdAsync(messageId);
        if (message is null || message.ChatId != chat.Id)
        {
            throw new NotFoundException("The message does not exist in this chat.");
        }

        var privileges = await _privilegesLookup.GetAsync(subject, moderatorId, moderatorIsAdministrator);
        privileges.EnsureCanModerate(moderatorId, message.SenderId);

        _messageRepository.Remove(message);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MuteUserAsync(Subject subject, Guid userId, Guid moderatorId, bool moderatorIsAdministrator)
    {
        var chat = await GetChatAsync(subject);
        var privileges = await _privilegesLookup.GetAsync(subject, moderatorId, moderatorIsAdministrator);

        var muted = chat.Mute(moderatorId, userId, privileges);
        await _unitOfWork.SaveChangesAsync();

        if (muted)
        {
            await _notificationsApi.SendAsync(
                userId, ModerationNotificationType, "You were muted in a chat",
                "A moderator muted you. You can still read the messages, but you cannot write.",
                ChatPageLink(subject));
        }
    }

    public async Task UnmuteUserAsync(Subject subject, Guid userId, Guid moderatorId, bool moderatorIsAdministrator)
    {
        var chat = await GetChatAsync(subject);
        var privileges = await _privilegesLookup.GetAsync(subject, moderatorId, moderatorIsAdministrator);

        var unmuted = chat.Unmute(moderatorId, userId, privileges);
        await _unitOfWork.SaveChangesAsync();

        if (unmuted)
        {
            await _notificationsApi.SendAsync(
                userId, ModerationNotificationType, "You are no longer muted in a chat",
                "A moderator unmuted you. You can write messages again.",
                ChatPageLink(subject));
        }
    }

    private async Task<Chat> GetChatAsync(Subject subject)
    {
        return await _chatRepository.GetBySubjectAsync(subject)
            ?? throw new NotFoundException("The chat does not exist.");
    }

    // The address of the chat page in the client; the text names no tour, because IExplorationApi offers no name.
    private static string ChatPageLink(Subject subject)
    {
        return subject.Kind switch
        {
            SubjectKind.Tour => $"/chat/tours/{subject.FirstId}",
            SubjectKind.Challenge => $"/chat/challenges/{subject.FirstId}",
            _ => $"/chat/users/{subject.FirstId}/{subject.SecondId}"
        };
    }
}

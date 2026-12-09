using System.Net;
using Chats.Infrastructure.Persistence;
using Chats.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Core;
using Notifications.Infrastructure.Persistence;
using Shared.Tests;
using Xunit;

namespace Chats.Tests.Integration.ChatModeration;

public class ChatModerationCommandTests : BaseIntegrationTest
{
    public ChatModerationCommandTests(ChatsApiFactory factory) : base(factory) { }

    private FakeNotificationDelivery Delivery() =>
        (FakeNotificationDelivery)Factory.Services.GetRequiredService<INotificationDelivery>();

    [Fact]
    public async Task Tour_author_deletes_someone_elses_message_and_it_disappears()
    {
        var chat = ChatSeed.FortressWalkChatWithMutedThirdExplorer;
        var message = MessageSeed.SecondExplorerWritesInFortressWalkChat;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/chat/tours/{chat.Subject.FirstId}/messages/{message.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ChatsDbContext>();
        (await context.Messages.AnyAsync(stored => stored.Id == message.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task User_who_is_not_privileged_cannot_delete_a_message_and_it_remains()
    {
        var chat = ChatSeed.TourChatWithTwoMessages;
        var message = MessageSeed.ExplorerAsksInTourChat;
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.DeleteAsync($"/api/chat/tours/{chat.Subject.FirstId}/messages/{message.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<ChatsDbContext>();
        (await context.Messages.AnyAsync(stored => stored.Id == message.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task Message_of_another_chat_cannot_be_deleted_through_this_chat()
    {
        var chat = ChatSeed.ChallengeChatWithMutedSecondExplorer;
        var messageOfAnotherChat = MessageSeed.ExplorerAsksInTourChat;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync(
            $"/api/chat/challenges/{chat.Subject.FirstId}/messages/{messageOfAnotherChat.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<ChatsDbContext>();
        (await context.Messages.AnyAsync(stored => stored.Id == messageOfAnotherChat.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task Administrator_mutes_a_user_in_a_challenge_chat_and_the_user_is_among_the_muted()
    {
        var chat = ChatSeed.ChallengeChatWithMutedSecondExplorer;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(
            $"/api/chat/challenges/{chat.Subject.FirstId}/muted-users/{WellKnownUsers.Explorer}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ChatsDbContext>();
        var stored = await context.Chats.SingleAsync(stored => stored.Id == chat.Id);
        stored.MutedUserIds.Should().Contain(WellKnownUsers.Explorer);
    }

    [Fact]
    public async Task Tour_author_mutes_a_user_and_the_user_gets_an_unread_notification_linking_to_that_chat()
    {
        var chat = ChatSeed.FortressWalkChatWithMutedThirdExplorer;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync(
            $"/api/chat/tours/{chat.Subject.FirstId}/muted-users/{WellKnownUsers.SecondExplorer}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        var notification = await context.Notifications.SingleAsync(
            stored => stored.RecipientId == WellKnownUsers.SecondExplorer);
        notification.Type.Key.Should().Be("chats.moderation");
        notification.Link!.Value.Should().Be($"/chat/tours/{chat.Subject.FirstId}");
        notification.ReadAt.Should().BeNull();
    }

    [Fact]
    public async Task Tour_author_mutes_a_user_and_the_notification_is_delivered_once_to_that_user_only()
    {
        var chat = ChatSeed.FortressWalkChatWithMutedThirdExplorer;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var deliveriesBefore = Delivery().Deliveries.Count;

        var response = await client.PostAsync(
            $"/api/chat/tours/{chat.Subject.FirstId}/muted-users/{WellKnownUsers.SecondExplorer}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        var stored = await context.Notifications.SingleAsync(
            notification => notification.RecipientId == WellKnownUsers.SecondExplorer);
        var delivery = Delivery().Deliveries.Skip(deliveriesBefore).Should().ContainSingle().Subject;
        delivery.RecipientId.Should().Be(WellKnownUsers.SecondExplorer);
        delivery.Notification.Id.Should().Be(stored.Id);
        delivery.Notification.IsRead.Should().BeFalse();
    }

    [Fact]
    public async Task Failed_delivery_reports_an_error_to_the_author_but_the_notification_stays_saved()
    {
        var chat = ChatSeed.FortressWalkChatWithMutedThirdExplorer;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync(
            $"/api/chat/tours/{chat.Subject.FirstId}/muted-users/{FakeNotificationDelivery.UnreachableRecipient}", null);

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        (await context.Notifications.AnyAsync(
            notification => notification.RecipientId == FakeNotificationDelivery.UnreachableRecipient))
            .Should().BeTrue();
    }

    [Fact]
    public async Task Muting_an_already_muted_user_sends_no_new_notification()
    {
        var chat = ChatSeed.FortressWalkChatWithMutedThirdExplorer;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        int countBefore;
        using (var arrangeContext = Factory.CreateContext<NotificationsDbContext>())
        {
            countBefore = await arrangeContext.Notifications.CountAsync(
                stored => stored.RecipientId == WellKnownUsers.ThirdExplorer);
        }

        var response = await client.PostAsync(
            $"/api/chat/tours/{chat.Subject.FirstId}/muted-users/{WellKnownUsers.ThirdExplorer}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        var countAfter = await context.Notifications.CountAsync(
            stored => stored.RecipientId == WellKnownUsers.ThirdExplorer);
        countAfter.Should().Be(countBefore);
    }

    [Fact]
    public async Task User_who_disabled_chat_moderation_is_muted_and_gets_no_notification()
    {
        var chat = ChatSeed.FortressWalkChatWithMutedThirdExplorer;
        var userId = NotificationPreferenceSeed.FifthExplorerWithChatModerationDisabled.UserId;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        int countBefore;
        int unreadBefore;
        using (var arrangeContext = Factory.CreateContext<NotificationsDbContext>())
        {
            countBefore = await arrangeContext.Notifications.CountAsync(stored => stored.RecipientId == userId);
            unreadBefore = await arrangeContext.Notifications.CountAsync(
                stored => stored.RecipientId == userId && stored.ReadAt == null);
        }

        var response = await client.PostAsync($"/api/chat/tours/{chat.Subject.FirstId}/muted-users/{userId}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<NotificationsDbContext>();
        (await context.Notifications.CountAsync(stored => stored.RecipientId == userId)).Should().Be(countBefore);
        (await context.Notifications.CountAsync(stored => stored.RecipientId == userId && stored.ReadAt == null))
            .Should().Be(unreadBefore);
    }

    [Fact]
    public async Task Tour_author_unmutes_a_user_and_the_user_is_no_longer_muted()
    {
        var chat = ChatSeed.FortressWalkChatWithMutedThirdExplorer;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync(
            $"/api/chat/tours/{chat.Subject.FirstId}/muted-users/{WellKnownUsers.ThirdExplorer}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ChatsDbContext>();
        var stored = await context.Chats.SingleAsync(stored => stored.Id == chat.Id);
        stored.MutedUserIds.Should().NotContain(WellKnownUsers.ThirdExplorer);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_message()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync(
            $"/api/chat/tours/{ChatSeed.TourChatWithTwoMessages.Subject.FirstId}/messages/{MessageSeed.ExplorerAsksInTourChat.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_user_cannot_mute_a_user()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/chat/challenges/{ChatSeed.ChallengeChatWithMutedSecondExplorer.Subject.FirstId}/muted-users/{WellKnownUsers.Explorer}",
            null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_user_cannot_unmute_a_user()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync(
            $"/api/chat/challenges/{ChatSeed.ChallengeChatWithMutedSecondExplorer.Subject.FirstId}/muted-users/{WellKnownUsers.SecondExplorer}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

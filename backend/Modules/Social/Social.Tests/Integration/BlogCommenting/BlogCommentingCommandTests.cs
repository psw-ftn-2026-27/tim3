using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.BlogCommenting;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.BlogCommenting;

public class BlogCommentingCommandTests : BaseIntegrationTest
{
    public BlogCommentingCommandTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_comments_on_a_published_blog()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateCommentDto("Odličan blog!");

        var response = await client.PostAsJsonAsync($"/api/social/blogs/{BlogSeed.PublishedRiverbank.Id}/comments",
            request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Blogs.Single(blog => blog.Id == BlogSeed.PublishedRiverbank.Id);
        stored.Comments.Should().ContainSingle(comment =>
            comment.UserId == WellKnownUsers.Administrator && comment.Text == "Odličan blog!");
    }

    [Fact]
    public async Task User_edits_their_own_comment()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var commentId = BlogSeed.CommentedMuseumVisit.Comments.Single().Id;
        var request = new UpdateCommentDto("Ipak prosečan blog.");

        var response = await client.PutAsJsonAsync(
            $"/api/social/blogs/{BlogSeed.CommentedMuseumVisit.Id}/comments/{commentId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Blogs.Single(blog => blog.Id == BlogSeed.CommentedMuseumVisit.Id);
        stored.Comments.Single().Text.Should().Be("Ipak prosečan blog.");
    }

    [Fact]
    public async Task Editing_a_comment_records_a_new_last_modified_date()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var commentId = BlogSeed.CommentedMuseumVisit.Comments.Single().Id;
        var request = new UpdateCommentDto("Ipak prosečan blog.");

        var response = await client.PutAsJsonAsync(
            $"/api/social/blogs/{BlogSeed.CommentedMuseumVisit.Id}/comments/{commentId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Blogs.Single(blog => blog.Id == BlogSeed.CommentedMuseumVisit.Id);
        var comment = stored.Comments.Single();
        comment.LastModifiedAt.Should().BeAfter(comment.CreatedAt);
    }

    [Fact]
    public async Task Anonymous_user_cannot_edit_a_comment()
    {
        var client = Factory.CreateClient();
        var commentId = BlogSeed.CommentedMuseumVisit.Comments.Single().Id;
        var request = new UpdateCommentDto("Anonimna izmena.");

        var response = await client.PutAsJsonAsync(
            $"/api/social/blogs/{BlogSeed.CommentedMuseumVisit.Id}/comments/{commentId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_comment()
    {
        var client = Factory.CreateClient();
        var commentId = BlogSeed.CommentedMuseumVisit.Comments.Single().Id;

        var response = await client.DeleteAsync(
            $"/api/social/blogs/{BlogSeed.CommentedMuseumVisit.Id}/comments/{commentId}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task User_cannot_edit_another_users_comment()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        var commentId = BlogSeed.CommentedMuseumVisit.Comments.Single().Id;
        var request = new UpdateCommentDto("Izmena tuđeg komentara.");

        var response = await client.PutAsJsonAsync(
            $"/api/social/blogs/{BlogSeed.CommentedMuseumVisit.Id}/comments/{commentId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Blogs.Single(blog => blog.Id == BlogSeed.CommentedMuseumVisit.Id);
        stored.Comments.Single().Text.Should().Be("Odlična preporuka!");
    }

    [Fact]
    public async Task User_deletes_their_own_comment()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var commentId = BlogSeed.CommentedMuseumVisit.Comments.Single().Id;

        var response = await client.DeleteAsync(
            $"/api/social/blogs/{BlogSeed.CommentedMuseumVisit.Id}/comments/{commentId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Blogs.Single(blog => blog.Id == BlogSeed.CommentedMuseumVisit.Id);
        stored.Comments.Should().BeEmpty();
    }

    [Fact]
    public async Task Commenting_on_a_blog_notifies_its_author()
    {
        // PublishedRiverbank is authored by Explorer; SecondExplorer comments on it.
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var before = await UnreadCountAsync(WellKnownUsers.Explorer);

        var response = await client.PostAsJsonAsync(
            $"/api/social/blogs/{BlogSeed.PublishedRiverbank.Id}/comments", new CreateCommentDto("Sjajno!"));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await UnreadCountAsync(WellKnownUsers.Explorer)).Should().Be(before + 1);
        var newest = await NewestNotificationAsync(WellKnownUsers.Explorer);
        newest.Title.Should().Be("New comment on your blog");
        newest.Link.Should().Be($"/social/{BlogSeed.PublishedRiverbank.Id}");
    }

    [Fact]
    public async Task Commenting_on_your_own_blog_does_not_notify_you()
    {
        // PublishedRiverbank is authored by Explorer, who comments on it here.
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var before = await UnreadCountAsync(WellKnownUsers.Explorer);

        var response = await client.PostAsJsonAsync(
            $"/api/social/blogs/{BlogSeed.PublishedRiverbank.Id}/comments", new CreateCommentDto("Hvala na posetama!"));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await UnreadCountAsync(WellKnownUsers.Explorer)).Should().Be(before);
    }

    private async Task<int> UnreadCountAsync(Guid userId)
    {
        var client = Factory.CreateClientFor(userId, "explorer");
        var response = await client.GetAsync("/api/notifications/unread-count");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UnreadCountResponse>(JsonOptions);
        return body!.Count;
    }

    private async Task<NotificationItem> NewestNotificationAsync(Guid userId)
    {
        var client = Factory.CreateClientFor(userId, "explorer");
        var response = await client.GetAsync("/api/notifications?page=1&pageSize=20");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<NotificationsPage>(JsonOptions);
        return page!.Items[0];
    }

    private sealed record UnreadCountResponse(int Count);
    private sealed record NotificationsPage(List<NotificationItem> Items);
    private sealed record NotificationItem(string Title, string Text, string? Link);
}

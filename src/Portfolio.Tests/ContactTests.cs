using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Portfolio.Application.Abstractions;
using Portfolio.Application.Facades;
using Portfolio.Controllers;
using Portfolio.Domain.Entities;
using Portfolio.Infrastructure.Email;
using Portfolio.Models;
using Portfolio.Tests.Fakes;
using Xunit;

namespace Portfolio.Tests;

public class ContactTests
{
    private sealed class FakeSender : IEmailSender
    {
        public bool IsConfigured { get; set; } = true;
        public bool Accepts { get; set; } = true;
        public List<OwnerEmail> Sent { get; } = [];
        public Task<bool> SendAsync(OwnerEmail email, CancellationToken ct = default) { Sent.Add(email); return Task.FromResult(Accepts); }
    }

    private readonly FakeSender _sender = new();
    private readonly Bio _bio = new() { FullName = "Shoaib", Email = "me@x.dev" };

    private ContactController Sut(string? to = null)
    {
        var bios = new FakeRepository<Bio>();
        bios.Items.Add(_bio);
        var content = new PublicContentFacade(
            bios, new FakeRepository<Service>(), new FakeRepository<Experience>(), new FakeRepository<Project>(),
            new FakeRepository<Skill>(), new FakeRepository<Testimonial>(), new FakeRepository<Education>(),
            new FakeRepository<Certification>(), new FakeRepository<ProjectMedia>(), new FakeRepository<Article>());
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Email:To"] = to }).Build();
        return new ContactController(content, _sender, config) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
    }

    private static ContactForm Form() => new() { Name = "Ada\r\nBcc: x", Email = "ada@y.dev", Message = "Hello" };

    [Fact]
    public async Task Send_EmailsTheOwner_AndRepliesGoToTheVisitor()
    {
        Assert.IsType<RedirectToActionResult>(await Sut().Send(Form(), default));
        var mail = Assert.Single(_sender.Sent);
        Assert.Equal(("me@x.dev", "ada@y.dev", "Message from Ada Bcc: x"), (mail.To, mail.ReplyTo, mail.Subject));
        Assert.StartsWith("Hello", mail.Text);
        await Sut("other@x.dev").Send(Form(), default);
        Assert.Equal("other@x.dev", _sender.Sent[1].To);
    }

    [Fact]
    public async Task AFailure_KeepsWhatWasTyped()
    {
        _sender.Accepts = false;
        var model = Assert.IsType<ContactViewModel>(Assert.IsType<ViewResult>(await Sut().Send(Form(), default)).Model);
        Assert.True(model.Failed);
        Assert.Equal("Hello", model.Form.Message);
    }

    [Fact]
    public async Task Bots_AndOtherSites_SendNothing()
    {
        var bot = Form(); bot.Website = "http://spam";
        Assert.IsType<RedirectToActionResult>(await Sut().Send(bot, default));
        var other = Sut();
        other.Request.Headers["Sec-Fetch-Site"] = "cross-site";
        Assert.Equal(403, Assert.IsType<StatusCodeResult>(await other.Send(Form(), default)).StatusCode);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task WithoutSetup_ThePageDoesNotExist()
    {
        _sender.IsConfigured = false;
        Assert.IsType<NotFoundResult>(await Sut().Index(false, default));
        Assert.IsType<NotFoundResult>(await Sut().Send(Form(), default));
        _sender.IsConfigured = true;
        _bio.Email = "";
        Assert.IsType<NotFoundResult>(await Sut().Index(false, default));
    }

    [Theory]
    [InlineData("a@b.co", true)]
    [InlineData("a@b", false)]
    [InlineData("a b@c.co", false)]
    [InlineData("a@b.co,c@d.co", false)]
    [InlineData("a@b.co\nx", false)]
    public void Addresses_AreChecked(string address, bool ok)
    {
        var form = Form(); form.Email = address;
        Assert.Equal(ok, System.ComponentModel.DataAnnotations.Validator.TryValidateObject(form, new(form), null, true));
    }

    private sealed class Handler(Func<HttpResponseMessage> answer) : HttpMessageHandler
    {
        public string? Body, Auth; public Uri? Url;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            Body = await r.Content!.ReadAsStringAsync(ct); Auth = r.Headers.Authorization?.ToString(); Url = r.RequestUri;
            return answer();
        }
    }

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) => new(status) { Content = new StringContent(body) };
    private static CloudflareEmailSender Cloudflare(Handler h, string? token = "k")
        => new(new HttpClient(h), new EmailOptions("acc", token, "contact@x.dev"), NullLogger<CloudflareEmailSender>.Instance);
    private static readonly OwnerEmail Mail = new("me@x.dev", "ada@y.dev", "Hi", "Text");

    [Fact]
    public async Task Cloudflare_GetsTheMessageInItsFormat()
    {
        var h = new Handler(() => Json("""{"success":true,"errors":[],"result":{"delivered":["me@x.dev"],"permanent_bounces":[]}}"""));
        Assert.True(await Cloudflare(h).SendAsync(Mail));
        Assert.Equal(("Bearer k", "https://api.cloudflare.com/client/v4/accounts/acc/email/sending/send"), (h.Auth, h.Url!.ToString()));
        var json = JsonDocument.Parse(h.Body!).RootElement;
        Assert.Equal(("contact@x.dev", "x.dev"), (json.GetProperty("from").GetProperty("address").GetString(), json.GetProperty("from").GetProperty("name").GetString()));
        Assert.Equal(("me@x.dev", "ada@y.dev", "Hi", "Text"), (json.GetProperty("to").GetString(), json.GetProperty("reply_to").GetString(), json.GetProperty("subject").GetString(), json.GetProperty("text").GetString()));
    }

    [Theory]
    [InlineData("""{"success":false,"errors":[{"code":10102,"message":"no"}],"result":null}""", 403)]
    [InlineData("""{"success":true,"errors":[],"result":{"permanent_bounces":["me@x.dev"]}}""", 200)]
    [InlineData("""{"success":true,"errors":[],"result":{"suppressed_recipients":["me@x.dev"]}}""", 200)]
    [InlineData("<html>bad gateway</html>", 502)]
    [InlineData("[]", 200)]
    public async Task Cloudflare_Refusals_AreReported(string body, int status)
        => Assert.False(await Cloudflare(new Handler(() => Json(body, (HttpStatusCode)status))).SendAsync(Mail));

    [Fact]
    public async Task Cloudflare_ConnectionProblems_AreReported_AndNothingIsSentWithoutAToken()
    {
        Assert.False(await Cloudflare(new Handler(() => throw new HttpRequestException("down"))).SendAsync(Mail));
        Assert.False(await Cloudflare(new Handler(() => throw new TaskCanceledException())).SendAsync(Mail));
        var off = new Handler(() => Json("{}"));
        Assert.False(await Cloudflare(off, " ").SendAsync(Mail));
        Assert.Null(off.Url);
    }
}

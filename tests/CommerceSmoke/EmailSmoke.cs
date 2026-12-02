using System.Net;
using System.Text.Json;
using AdGestionHub.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Resend;

internal static class EmailSmoke
{
    public static async Task RunAsync()
    {
        var handler = new RecordingHandler();
        var client = ResendClient.Create(new ResendClientOptions { ApiToken = "test-key" }, new HttpClient(handler));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Resend:ApiKey"] = "test-key" }).Build();
        var service = new EmailService(client, config, NullLogger<EmailService>.Instance);
        var result = await service.SendDocumentAsync("recipient@example.test", "<Boutique>", "FAC-1", [37, 80, 68, 70]);
        Assert(result.Accepted && result.MessageId == RecordingHandler.Id, "Resend accepted message id");
        using (var body = JsonDocument.Parse(handler.Body!))
        {
            var root = body.RootElement;
            Assert(root.GetProperty("from").GetString()!.Contains("noreply@adhilix.com"), "sender");
            Assert(root.GetProperty("html").GetString()!.Contains("&lt;Boutique&gt;"), "escaped content");
            Assert(root.GetProperty("attachments")[0].GetProperty("content").GetString() == "JVBERg==", "PDF attachment encoded");
        }
        Assert((await service.SendLowStockBatchAsync("admin@example.test", "Ma boutique", [new LowStockChange("Produit <A>", 2)])).Accepted, "stock alert accepted");
        using (var alert = JsonDocument.Parse(handler.Body!))
            Assert(alert.RootElement.GetProperty("html").GetString()!.Contains("&lt;A&gt;"), "stock names escaped");
        Assert((await service.SendPasswordResetAsync("recipient@example.test", "https://example.test/reset?code=abc&v=1")).Accepted, "reset accepted");
        using (var reset = JsonDocument.Parse(handler.Body!))
            Assert(reset.RootElement.GetProperty("html").GetString()!.Contains("&amp;v=1"), "reset URL escaped");
        handler.Fail = true;
        Assert(!(await service.SendEmailAsync("recipient@example.test", "Test", "<p>test</p>")).Accepted, "failure does not throw");
        handler.Fail = false;
        var noKey = new EmailService(client, new ConfigurationBuilder().Build(), NullLogger<EmailService>.Instance);
        var count = handler.Count;
        Assert(!(await noKey.SendEmailAsync("recipient@example.test", "Test", "test")).Accepted && handler.Count == count, "missing key does not send");
    }

    private static void Assert(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException("Email test failed: " + name);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public static readonly Guid Id = Guid.Parse("3fb518c6-8fce-430d-9a44-2f536d3a56aa");
        public string? Body { get; private set; }
        public bool Fail { get; set; }
        public int Count { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Count++;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return Fail
                ? new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent("{\"name\":\"validation_error\",\"message\":\"failure\",\"statusCode\":400}") }
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent($"{{\"id\":\"{Id}\"}}") };
        }
    }
}

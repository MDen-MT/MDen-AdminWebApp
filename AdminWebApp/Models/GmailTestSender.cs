using System.Net.Mail;
using System.Text;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Google.Apis.Services;
using Google.Apis.Util.Store;

public sealed class GmailTestSender
{
    public static async Task SendVerificationAsync(string toEmail, string verifyUrl, CancellationToken ct = default)
    {
        var secretPath = Path.Combine(AppContext.BaseDirectory, "secrets", "secret.json");
        await using var stream = File.OpenRead(secretPath);

        var secrets = (await GoogleClientSecrets.FromStreamAsync(stream, ct)).Secrets;

        var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
            secrets,
            [GmailService.Scope.GmailSend],
            user: "test-sender",
            ct,
            new FileDataStore("gmail-token", fullPath: true));

        using var gmail = new GmailService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "AuthTest"
        });

        var mime =
            $"To: {SanitizeHeader(toEmail)}\r\n" +
            "Subject: Verify your email\r\n" +
            "MIME-Version: 1.0\r\n" +
            "Content-Type: text/plain; charset=utf-8\r\n\r\n" +
            $"Confirm here: {verifyUrl}";

        var raw = Encoding.UTF8.GetBytes(mime);
        var message = new Message
        {
            Raw = Base64UrlEncode(raw)
        };

        await gmail.Users.Messages.Send(message, "me").ExecuteAsync(ct);
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static string SanitizeHeader(string value) =>
        value.Replace("\r", "").Replace("\n", "");
}
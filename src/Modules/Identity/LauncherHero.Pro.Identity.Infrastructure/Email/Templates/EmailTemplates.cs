namespace LauncherHero.Pro.Identity.Infrastructure.Email.Templates;

internal static class EmailTemplates
{
    private const string WelcomeHtml = """
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="UTF-8" />
          <meta name="viewport" content="width=device-width, initial-scale=1.0" />
          <title>Welcome to LauncherHero</title>
          <style>
            body  { margin:0; padding:0; background:#f4f4f7; font-family:Arial,Helvetica,sans-serif; }
            .wrap { max-width:600px; margin:40px auto; background:#ffffff; border-radius:8px;
                    box-shadow:0 2px 8px rgba(0,0,0,.08); overflow:hidden; }
            .header { background:#4f46e5; padding:32px 40px; text-align:center; }
            .header h1 { margin:0; color:#ffffff; font-size:26px; letter-spacing:.5px; }
            .body   { padding:40px; color:#374151; line-height:1.6; }
            .body h2 { margin-top:0; font-size:20px; color:#111827; }
            .cta    { display:inline-block; margin-top:24px; padding:12px 28px;
                      background:#4f46e5; color:#ffffff; text-decoration:none;
                      border-radius:6px; font-size:15px; font-weight:600; }
            .footer { padding:24px 40px; background:#f9fafb; text-align:center;
                      font-size:12px; color:#9ca3af; }
          </style>
        </head>
        <body>
          <div class="wrap">
            <div class="header">
              <h1>LauncherHero</h1>
            </div>
            <div class="body">
              <h2>Welcome, {{FirstName}}!</h2>
              <p>
                We're thrilled to have you on board. Your account has been successfully
                created and you're all set to start launching great projects.
              </p>
              <p>
                If you have any questions, simply reply to this email — we're always
                happy to help.
              </p>
              <a class="cta" href="https://launcherhero.com/dashboard">Go to Dashboard</a>
            </div>
            <div class="footer">
              &copy; {{Year}} LauncherHero. All rights reserved.<br />
              You're receiving this email because you signed up at launcherhero.com.
            </div>
          </div>
        </body>
        </html>
        """;

    public static string Welcome(string firstName) =>
        WelcomeHtml
            .Replace("{{FirstName}}", firstName)
            .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());
}

using System.Net;
using System.Net.Mail;

namespace IndustrialMonitoring.Api.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(
            IConfiguration configuration
        )
        {
            _configuration = configuration;
        }

        public async Task SendPasswordResetEmail(
            string toEmail,
            string resetLink
        )
        {
            var smtpServer =
                _configuration["Email:SmtpServer"];

            var port =
                int.Parse(
                    _configuration["Email:Port"]
                );

            var username =
                _configuration["Email:Username"];

            var password =
                _configuration["Email:Password"];

            var from =
                _configuration["Email:From"];

            using var client =
                new SmtpClient(
                    smtpServer,
                    port
                )
                {
                    Credentials =
                        new NetworkCredential(
                            username,
                            password
                        ),

                    EnableSsl = true
                };

            var mail =
                new MailMessage
                {
                    From =
                        new MailAddress(
                            username!,
                            from
                        ),

                    Subject =
                        "Reset Password",
                    Body =
$@"
<!DOCTYPE html>

<html>

<head>
<meta charset='UTF-8' />

<style>

body {{
    background: #f1f5f9;
    padding: 40px;
    font-family:
        Arial,
        Helvetica,
        sans-serif;
}}

.container {{
    max-width: 620px;
    margin: auto;
    background: white;
    border-radius: 20px;
    overflow: hidden;
    box-shadow:
        0 10px 35px rgba(0,0,0,0.08);
}}

.header {{
    background:
        linear-gradient(
            135deg,
            #0f172a,
            #111827
        );

    padding: 40px;
    text-align: center;
}}

.header h1 {{
    color: white;
    margin: 0;
    font-size: 30px;
}}

.content {{
    padding: 40px;
}}

.content p {{
    color: #334155;
    line-height: 1.7;
    font-size: 15px;
}}

.button-wrapper {{
    text-align: center;
    margin: 40px 0;
}}

.reset-button {{
    display: inline-block;
    padding:
        16px 34px;

    background:
        linear-gradient(
            135deg,
            #22c55e,
            #16a34a
        );

    color: white !important;

    text-decoration: none;

    border-radius: 12px;

    font-weight: 700;

    font-size: 15px;

    box-shadow:
        0 6px 18px rgba(34,197,94,0.25);
}}

.warning {{
    margin-top: 28px;

    padding: 18px;

    border-radius: 12px;

    background:
        rgba(239,68,68,0.08);

    color: #991b1b;

    font-size: 14px;
}}

.footer {{
    padding: 24px;
    text-align: center;
    color: #94a3b8;
    font-size: 13px;
}}

</style>
</head>

<body>

<div class='container'>

<div class='header'>

<h1>
Industrial Monitoring
</h1>

</div>

<div class='content'>

<p>
Hai richiesto il reset della password
del tuo account.
</p>

<p>
Per motivi di sicurezza il link sarà
valido solo per 15 minuti.
</p>

<div class='button-wrapper'>

<a
    href='{resetLink}'
    class='reset-button'
>
    Reimposta Password
</a>

</div>

<p>
Se non hai richiesto questa operazione,
ignora questa email.
</p>

<div class='warning'>

⚠️ Per sicurezza non condividere questo link
con altre persone.

</div>

</div>

<div class='footer'>

Industrial Monitoring Platform

</div>

</div>

</body>

</html>
",

                    IsBodyHtml = true
                };

            mail.To.Add(toEmail);

            await client.SendMailAsync(mail);
        }
    }
}
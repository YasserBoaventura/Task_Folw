using System;

namespace TaskFlow.Infrastructure.Email;

public  static class EmailTemplates{


    public static string Notification(
        string title,
        string message)
    {
        return $"""
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="UTF-8">
        </head>
        <body style="font-family: Arial, sans-serif; background: #f4f4f4; padding: 30px;">
            <div style="max-width: 600px; margin: auto; background: white;
                        padding: 30px; border-radius: 10px;">

                <h2 style="color: #2563eb;">TaskFlow</h2>

                <h3>{System.Net.WebUtility.HtmlEncode(title)}</h3>

                <p style="color: #444; line-height: 1.6;">
                    {System.Net.WebUtility.HtmlEncode(message)}
                </p>

                <hr style="border: 0; border-top: 1px solid #eee;">

                <p style="font-size: 12px; color: #888;">
                    Esta é uma notificação automática do TaskFlow.
                </p>
            </div>
        </body>
        </html>
        """;
    }


}

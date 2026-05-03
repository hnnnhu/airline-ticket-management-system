using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Services // Đảm bảo namespace khớp với tên dự án
{
    public class EmailService
    {
        public async Task<bool> SendTicketConfirmationAsync(string toEmail, string subject, string htmlContent)
        {
            try
            {
                // Thông tin cấu hình (Nên đưa vào appsettings.json sau này)
                var smtpClient = new SmtpClient("smtp.gmail.com")
                {
                    Port = 587,
                    Credentials = new NetworkCredential("your-email@gmail.com", "your-app-password"),
                    EnableSsl = true,
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress("your-email@gmail.com", "AeroGate System"),
                    Subject = subject,
                    Body = htmlContent,
                    IsBodyHtml = true,
                };
                mailMessage.To.Add(toEmail);

                await smtpClient.SendMailAsync(mailMessage);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
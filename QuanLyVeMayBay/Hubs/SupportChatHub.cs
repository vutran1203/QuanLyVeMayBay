using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;
using QuanLyVeMayBay.Models; // Namespace chứa các Model
using System.Data.Entity;
using System;
using System.Linq;

// Kế thừa từ Hub
public class SupportChatHub : Hub
{
    // Sửa tên Context của bạn ở đây
    private AirCloudEntities db = new AirCloudEntities();

    // Giả lập AccountId cho Staff/Admin
    private const int STAFF_ACCOUNT_ID = 99;

    // 1. Phương thức Client gọi để gửi tin nhắn
    public async Task SendMessage(int ticketId, string messageContent, string senderRole)
    {
        // Kiểm tra đầu vào
        if (string.IsNullOrWhiteSpace(messageContent)) return;

        // Xác định AccountId để lưu vào DB (Nếu là Staff, dùng ID giả định)

        int userIdFromContext;

        int? accountId = (senderRole == "User")
            ? (int.TryParse(Context.User.Identity.Name, out userIdFromContext) ? (int?)userIdFromContext : null) 
            : (int?)STAFF_ACCOUNT_ID;

        // 1. Lưu tin nhắn vào DB
        var newMessage = new TicketMessage
        {
            TicketId = ticketId,
            AccountId = accountId,
            SenderRole = senderRole,
            MessageContent = messageContent,
            SentAt = System.DateTime.Now
        };
        db.TicketMessages.Add(newMessage);
        await db.SaveChangesAsync();

        // 2. PHÁT SÓNG tin nhắn đến tất cả các client trong nhóm TicketId
        var messageTime = newMessage.SentAt.Value.ToString("HH:mm");

        // Gửi đến nhóm (Group) TicketId
        Clients.Group(ticketId.ToString()).receiveMessage(
            ticketId,
            senderRole,
            messageContent,
            messageTime
        );
    }

    // 2. Phương thức Client gọi khi mở cửa sổ chat (Tham gia Group)
    public Task JoinChat(int ticketId)
    {
        // Thêm client hiện tại vào nhóm chat của Ticket này
        return Groups.Add(Context.ConnectionId, ticketId.ToString());
    }

    // 3. Phương thức Client gọi khi đóng cửa sổ chat (Rời Group)
    public Task LeaveChat(int ticketId)
    {
        return Groups.Remove(Context.ConnectionId, ticketId.ToString());
    }
}
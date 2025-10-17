// File: Repositories/BookingRepository.cs

using QuanLyVeMayBay.Models; // Thay thế bằng namespace Models thực tế của bạn
using System.Linq;
using System.Data.Entity;
using System;

public class BookingRepository
{
    private AirCloudEntities db = new AirCloudEntities(); // Khởi tạo DbContext

    // Lấy lịch sử đặt chỗ (có liên quan đến nhiều bảng)
    public IQueryable<Booking> GetBookingHistoryByAccount(int accountId)
    {
        return db.Bookings
                 .Include(b => b.BookingFlights)
                 .Include("BookingFlights.FlightInstance") // Dùng string Include nếu cần cấp sâu hơn
                 .Where(b => b.AccountId == accountId)
                 .OrderByDescending(b => b.CreatedAt);
    }

    // Lấy lịch sử giao dịch
    public IQueryable<Payment> GetTransactionHistoryByAccount(int accountId)
    {
        // Truy vấn 2 bước: lấy BookingIds của User, sau đó lấy Payments
        var bookingIds = db.Bookings.Where(b => b.AccountId == accountId).Select(b => b.BookingId);

        return db.Payments
                 .Where(p => bookingIds.Contains(p.BookingId))
                 .OrderByDescending(p => p.PaidAt);
    }

    // Tìm Promotion và kiểm tra tính hợp lệ
    public Promotion GetValidPromotionByCode(string code)
    {
        DateTime now = DateTime.Now;
        return db.Promotions
                 .FirstOrDefault(p => p.Code == code &&
                                      p.IsActive == true &&
                                      p.StartDate <= now &&
                                      p.EndDate >= now);
    }

    // Tìm Ticket theo AccountId
    public IQueryable<SupportTicket> GetTicketsByAccount(int accountId)
    {
        return db.SupportTickets
                 .Where(t => t.AccountId == accountId)
                 .OrderByDescending(t => t.CreatedAt);
    }
}
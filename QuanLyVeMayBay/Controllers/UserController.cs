// File: Controllers/UserController.cs

using QuanLyVeMayBay.Models;
using System;
using System.Linq;
using System.Web.Mvc;   

public class UserController : Controller
{
    private AirCloudEntities db = new AirCloudEntities();
    public ActionResult Index()
    {
        // Có thể tải dữ liệu banner, thông báo, v.v. tại đây
        return View();
    }

    private BookingRepository _repo = new BookingRepository();
    // Giả lập AccountId. THỰC TẾ phải lấy từ Session/Authentication.
    private int _currentAccountId = 1;

    // 1. GET: /User/History (Trang giao diện chính)
    public ActionResult History()
    {
        // Trong đồ án, bạn có thể tạo một user mẫu với AccountId = 1 để test
        ViewBag.AccountId = _currentAccountId;
        return View();
    }

    // 2. AJAX GET: Lấy dữ liệu Lịch sử Chuyến bay
    [HttpGet]
    public JsonResult GetBookingHistory()
    {
        var bookings = _repo.GetBookingHistoryByAccount(_currentAccountId)
                           .ToList()
                           .Select(b => new
                           {
                               b.BookingCode,
                               CreatedAt = b.CreatedAt.Value.ToString("dd/MM/yyyy HH:mm"),
                               TotalAmount = b.TotalAmount.ToString("N0"), // Format tiền tệ
                               b.BookingStatus,
                               FlightDetails = b.BookingFlights.Select(bf => new {
                                   bf.PassengerName,
                                   bf.FlightInstance.DepartureTime
                               })
                           });

        // Trả về Json cho FE
        return Json(bookings, JsonRequestBehavior.AllowGet);
    }

    // 3. AJAX GET: Lấy dữ liệu Lịch sử Giao dịch
    [HttpGet]
    public JsonResult GetTransactionHistory()
    {
        
        var transactions = _repo.GetTransactionHistoryByAccount(_currentAccountId)
                                .ToList()
                                .Select(p => new
                                {
                                    p.PaymentId,
                                    Amount = p.Amount.Value.ToString("N0"),
                                    p.PaymentMethod,
                                    PaidAt = p.PaidAt.Value.ToString("dd/MM/yyyy HH:mm"),
                                    p.Status
                                });

        return Json(transactions, JsonRequestBehavior.AllowGet);
    }

    // GET: /User/PromotionsPublic (Trang hiển thị khuyến mãi công khai)
    public ActionResult PromotionsPublic()
    {
        // Lấy tất cả các khuyến mãi đang hoạt động và chưa hết hạn
        var now = DateTime.Now;
        var activePromotions = db.Promotions
                                 .Where(p => p.IsActive == true && p.EndDate >= now)
                                 .OrderByDescending(p => p.StartDate)
                                 .ToList();

        return View(activePromotions);
    }
}
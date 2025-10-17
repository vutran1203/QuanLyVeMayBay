// File: Controllers/BookingController.cs

using System.Web.Mvc;
using System.Net;
using QuanLyVeMayBay.Models; // Đảm bảo namespace này đúng với Models của bạn
using System;
using System.Linq;

public class BookingController : Controller
{
    // SỬA TÊN CONTEXT TẠI ĐÂY (VÍ DỤ: QuanLyVeMayBayEntities)
    private AirCloudEntities db = new AirCloudEntities();
    private BookingRepository _repo = new BookingRepository();

    // Giả lập AccountId. THỰC TẾ: Lấy từ Session/Identity
    private int _currentAccountId = 1;

    public ActionResult Checkout()
    {
        // Bước quan trọng: Lấy Booking ID và thông tin ban đầu để truyền vào View.
        // Dùng Booking ID giả lập để test nhanh:
        int bookingIdToTest = 1;

        var booking = db.Bookings.Find(bookingIdToTest);

        if (booking == null)
        {
            // Trả về một trang thông báo lỗi hoặc chuyển hướng
            ViewBag.Message = "Không tìm thấy đơn đặt chỗ để thanh toán.";
            return View("Error");
        }

        // Truyền thông tin booking vào View
        return View(booking);
    }

    // POST: Xử lý áp dụng mã ưu đãi (gọi bằng AJAX từ FE)
    [HttpPost]
    public JsonResult ApplyPromotion(string code, int bookingId)
    {
        // 1. Tìm Promotion và kiểm tra hợp lệ
        var promotion = _repo.GetValidPromotionByCode(code);

        if (promotion == null)
        {
            Response.StatusCode = (int)HttpStatusCode.NotFound;
            return Json(new { success = false, message = "Mã ưu đãi không hợp lệ, không còn hiệu lực, hoặc đã hết hạn." });
        }

        // 2. Lấy Booking hiện tại
        var booking = db.Bookings.Find(bookingId);
        if (booking == null || booking.AccountId != _currentAccountId)
        {
            Response.StatusCode = (int)HttpStatusCode.NotFound;
            return Json(new { success = false, message = "Không tìm thấy đơn đặt chỗ hợp lệ." });
        }

        // 3. Logic tính toán giảm giá
        decimal discountAmount = 0;
        decimal originalTotal = booking.TotalAmount;

        if (promotion.DiscountPercent.HasValue)
        {
            discountAmount = originalTotal * (promotion.DiscountPercent.Value / 100);
        }
        else if (promotion.DiscountAmount.HasValue)
        {
            discountAmount = promotion.DiscountAmount.Value;
        }

        decimal newTotal = Math.Max(0, originalTotal - discountAmount);

        // 4. Cập nhật vào DB 
        booking.PromotionId = promotion.PromotionId;
        booking.DiscountAmountApplied = discountAmount;
        db.Entry(booking).State = System.Data.Entity.EntityState.Modified;
        db.SaveChanges();

        // 5. Trả về JSON cho FE
        return Json(new
        {
            success = true,
            discount = discountAmount.ToString("N0"),
            newTotal = newTotal.ToString("N0"),
            originalTotal = originalTotal.ToString("N0"),
            message = $"Đã áp dụng mã {code}. Giảm: {discountAmount.ToString("N0")} VND."
        });
    }

    // POST: Xử lý thanh toán
    [HttpPost]
    public JsonResult FinalizePayment(int bookingId, string paymentMethod, decimal finalAmount)
    {
        var booking = db.Bookings.Find(bookingId);

        // 1. TẠO bản ghi Payment với Status='Pending'
        var payment = new Payment
        {
            BookingId = bookingId,
            Amount = finalAmount,
            PaymentMethod = paymentMethod,
            Status = "Pending",
            PaidAt = DateTime.Now
        };
        db.Payments.Add(payment);
        db.SaveChanges();

        // 2. MÔ PHỎNG TÍCH HỢP CỔNG THANH TOÁN (cho đồ án)
        bool isSuccess = new Random().Next(1, 10) <= 8;
        string redirectUrl = Url.Action("PaymentCallback", "Booking", new { paymentId = payment.PaymentId, status = isSuccess ? "success" : "failed" });

        return Json(new { success = true, redirectUrl = redirectUrl });
    }

    // GET: Callback/Xử lý kết quả từ cổng thanh toán
    public ActionResult PaymentCallback(int paymentId, string status)
    {
        var payment = db.Payments.Find(paymentId);
        if (payment == null)
        {
            ViewBag.Message = "Lỗi: Không tìm thấy giao dịch.";
            return View("PaymentStatus");
        }

        if (status.Equals("success", StringComparison.OrdinalIgnoreCase))
        {
            payment.Status = "Success";
            payment.Booking.BookingStatus = "Confirmed";
            ViewBag.Message = $"Thanh toán thành công! Mã giao dịch: {payment.PaymentId}, Mã đặt chỗ: {payment.Booking.BookingCode}";
            ViewBag.IsSuccess = true;
        }
        else
        {
            payment.Status = "Failed";
            payment.Booking.BookingStatus = "Pending";
            ViewBag.Message = $"Thanh toán thất bại. Mã giao dịch: {payment.PaymentId}. Vui lòng thử lại.";
            ViewBag.IsSuccess = false;
        }

        db.SaveChanges();
        return View("PaymentStatus");
    }
}
// File: Controllers/AdminController.cs

using QuanLyVeMayBay.Models;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;



public class AdminController : Controller
{
    // Sửa tên Context của bạn ở đây
    private AirCloudEntities db = new AirCloudEntities();

    // CHỈ DÙNG CHO ĐỒ ÁN: Tránh người dùng thường truy cập trang Admin
    // [Authorize(Roles = "Admin, Staff")] // Thêm khi bạn có hệ thống đăng nhập

    // GET: /Admin/Dashboard (Trang chủ Admin)
    public ActionResult Dashboard()
    {
        ViewBag.OpenTicketsCount = db.SupportTickets.Count(t => t.Status == "Open");
        ViewBag.TotalPromotions = db.Promotions.Count();
        return View();
    }

    // -------------------------------------------------------------------
    // QUẢN LÝ KHUYẾN MÃI (PROMOTION)
    // -------------------------------------------------------------------

    // GET: /Admin/Promotions (Danh sách Khuyến mãi)
    public ActionResult Promotions()
    {
        var promotions = db.Promotions.ToList();
        return View(promotions);
    }

    // GET: /Admin/CreatePromotion (Form tạo mới)
    public ActionResult CreatePromotion()
    {
        return View();
    }

    // POST: /Admin/CreatePromotion
    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult CreatePromotion(Promotion promotion)
    {
        // LẤY FILE TRỰC TIẾP TỪ HTTP REQUEST BẰNG NAME ATTRIBUTE TRONG FORM
        HttpPostedFileBase ImageFile = Request.Files["ImageFile"]; // <-- Đảm bảo name="ImageFile" trong form

        // Loại bỏ ImageUrl khỏi [Bind] là đúng, vì giá trị URL sẽ được tạo và gán ở đây.

        if (ModelState.IsValid)
        {
            // LOGIC CHỈ XỬ LÝ KHI CÓ FILE
            if (ImageFile != null && ImageFile.ContentLength > 0)
            {
                // Xử lý lưu File
                string folderPath = Server.MapPath("~/Images/Promotions");
                string uniqueFileName = Guid.NewGuid().ToString() + Path.GetFileName(ImageFile.FileName);
                string filePath = Path.Combine(folderPath, uniqueFileName);

                Directory.CreateDirectory(folderPath);
                ImageFile.SaveAs(filePath); // <-- LƯU VÀO ĐĨA

                // Gán đường dẫn vào Model
                promotion.ImageUrl = "/Images/Promotions/" + uniqueFileName;
            }
            else
            {
                // KHÔNG CÓ FILE: Đảm bảo ImageUrl là NULL 
                promotion.ImageUrl = null;
            }

            db.Promotions.Add(promotion);
            db.SaveChanges(); // LƯU VÀO DB

            TempData["Message"] = "Thêm khuyến mãi thành công!";
            return RedirectToAction("Promotions");
        }
        return View(promotion);
    }
    // GET: /Admin/EditPromotion/5
    public ActionResult EditPromotion(int? id)
    {
        if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        Promotion promotion = db.Promotions.Find(id);
        if (promotion == null) return HttpNotFound();
        return View(promotion);
    }

    // POST: /Admin/EditPromotion/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult EditPromotion([Bind(Include = "PromotionId,Code,Description,DiscountPercent,DiscountAmount,StartDate,EndDate,IsActive")] Promotion promotion)
    {
        if (ModelState.IsValid)
        {
            db.Entry(promotion).State = EntityState.Modified;
            db.SaveChanges();
            TempData["Message"] = "Cập nhật khuyến mãi thành công!";
            return RedirectToAction("Promotions");
        }
        return View(promotion);
    }

    // GET: /Admin/DeletePromotion/5 (Trang xác nhận xóa)
    public ActionResult DeletePromotion(int? id)
    {
        if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        Promotion promotion = db.Promotions.Find(id);
        if (promotion == null) return HttpNotFound();
        return View(promotion);
    }

    // POST: /Admin/DeletePromotion/5 (Thực hiện xóa)
    [HttpPost, ActionName("DeletePromotion")]
    [ValidateAntiForgeryToken]
    public ActionResult DeletePromotionConfirmed(int id)
    {
        Promotion promotion = db.Promotions.Find(id);
        if (promotion != null)
        {
            db.Promotions.Remove(promotion);
            db.SaveChanges();
            TempData["Message"] = "Xóa khuyến mãi thành công!";
        }
        return RedirectToAction("Promotions");
    }

    // -------------------------------------------------------------------
    // QUẢN LÝ HỖ TRỢ (TICKET)
    // -------------------------------------------------------------------

    // GET: /Admin/Tickets (Danh sách tất cả Ticket)
    public ActionResult Tickets()
    {
        // Lấy tất cả ticket, sắp xếp theo trạng thái Open lên đầu
        var tickets = db.SupportTickets
                        .OrderBy(t => t.Status == "Open" ? 0 : 1)
                        .ThenByDescending(t => t.CreatedAt)
                        .ToList();
        return View(tickets);
    }

    // GET: /Admin/TicketChat/5 (Hiển thị giao diện Chat)
    public ActionResult TicketChat(int? id)
    {
        if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

        // Lấy Ticket và tất cả các tin nhắn liên quan (JOIN)
        var ticket = db.SupportTickets
                       .Include(t => t.TicketMessages) // <-- PHẢI CÓ DÒNG NÀY
                       .FirstOrDefault(t => t.TicketId == id);

        if (ticket == null) return HttpNotFound();

        // Cập nhật trạng thái thành Đang xử lý nếu nó vẫn đang Mở
        if (ticket.Status == "Open")
        {
            ticket.Status = "InProgress";
            db.Entry(ticket).State = EntityState.Modified;
            db.SaveChanges();
        }

        // Trả về Model Ticket kèm theo lịch sử tin nhắn
        return View(ticket);
    }

}
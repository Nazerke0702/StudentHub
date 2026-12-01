using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentHub.Data;
using StudentHub.Models;
using StudentHub.Services;
using StudentHub.ViewModels;

namespace StudentHub.Controllers;

[Authorize]
public sealed class StudentsController(ApplicationDbContext db, IImageUploadService images, ILogger<StudentsController> logger) : Controller
{
    private const int PageSize = 5;

    public async Task<IActionResult> Index(string? searchString, int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        var search = searchString?.Trim() ?? string.Empty;
        var query = db.Students.AsNoTracking();
        if (search.Length > 0)
        {
            var pattern = $"%{search}%";
            query = query.Where(s => EF.Functions.Like(s.FirstName, pattern) || EF.Functions.Like(s.LastName, pattern) || EF.Functions.Like(s.Specialty, pattern));
        }
        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(totalCount / (double)PageSize);
        pageNumber = Math.Max(1, pageNumber);
        if (totalPages > 0) pageNumber = Math.Min(pageNumber, totalPages);
        var students = await query.OrderBy(s => s.Id).Skip((pageNumber - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
        return View(new StudentListViewModel
        {
            Students = students, SearchString = search, CurrentPage = pageNumber,
            PageSize = PageSize, TotalCount = totalCount, TotalPages = totalPages
        });
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        return student is null ? NotFound() : View(student);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View(new StudentFormViewModel());

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken, RequestSizeLimit(2_200_000)]
    public async Task<IActionResult> Create(StudentFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        ImageUploadResult? upload = null;
        if (model.ProfileImage is not null)
        {
            upload = await images.SaveAsync(model.ProfileImage, cancellationToken);
            if (!upload.IsSuccess) ModelState.AddModelError(nameof(model.ProfileImage), upload.Error!);
        }
        if (!ModelState.IsValid) return View(model);
        var student = Map(model);
        student.ProfileImagePath = upload?.WebPath;
        db.Add(student);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch { await images.DeleteAsync(upload?.WebPath, cancellationToken); throw; }
        TempData["Success"] = "Студент сәтті қосылды.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        return student is null ? NotFound() : View(Map(student));
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken, RequestSizeLimit(2_200_000)]
    public async Task<IActionResult> Edit(int id, StudentFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id) return BadRequest();
        var student = await db.Students.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (student is null) return NotFound();
        model.ExistingImagePath = student.ProfileImagePath;
        if (!ModelState.IsValid) return View(model);
        ImageUploadResult? upload = null;
        if (model.ProfileImage is not null)
        {
            upload = await images.SaveAsync(model.ProfileImage, cancellationToken);
            if (!upload.IsSuccess) ModelState.AddModelError(nameof(model.ProfileImage), upload.Error!);
        }
        if (!ModelState.IsValid) return View(model);
        var oldImage = student.ProfileImagePath;
        student.FirstName = model.FirstName.Trim(); student.LastName = model.LastName.Trim();
        student.Specialty = model.Specialty.Trim(); student.Email = model.Email.Trim(); student.Course = model.Course;
        if (upload?.IsSuccess == true) student.ProfileImagePath = upload.WebPath;
        try { await db.SaveChangesAsync(cancellationToken); }
        catch { await images.DeleteAsync(upload?.WebPath, cancellationToken); throw; }
        if (upload?.IsSuccess == true) await images.DeleteAsync(oldImage, cancellationToken);
        TempData["Success"] = "Студент деректері жаңартылды.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        return student is null ? NotFound() : View(student);
    }

    [HttpPost, ActionName("Delete"), Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var student = await db.Students.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (student is null) return NotFound();
        db.Students.Remove(student);
        await db.SaveChangesAsync(cancellationToken);
        try { await images.DeleteAsync(student.ProfileImagePath, cancellationToken); }
        catch (Exception ex) { logger.LogError(ex, "Student {StudentId} avatar cleanup failed", id); }
        TempData["Success"] = "Студент жойылды.";
        return RedirectToAction(nameof(Index));
    }

    private static Student Map(StudentFormViewModel model) => new()
    {
        FirstName = model.FirstName.Trim(), LastName = model.LastName.Trim(), Specialty = model.Specialty.Trim(),
        Email = model.Email.Trim(), Course = model.Course
    };
    private static StudentFormViewModel Map(Student model) => new()
    {
        Id = model.Id, FirstName = model.FirstName, LastName = model.LastName, Specialty = model.Specialty,
        Email = model.Email, Course = model.Course, ExistingImagePath = model.ProfileImagePath
    };
}

using Microsoft.AspNetCore.Authorization;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using StudentHub.Controllers;
using StudentHub.Data;
using StudentHub.Models;
using StudentHub.Services;
using StudentHub.ViewModels;
using Xunit;

namespace StudentHub.Tests;

public sealed class StudentsControllerTests
{
    [Fact]
    public async Task Index_UsesFiveItemPages()
    {
        await using var db = CreateDb(); await Seed(db);
        var model = await Model(db, null, 1);
        Assert.Equal(5, model.Students.Count); Assert.Equal(12, model.TotalCount); Assert.Equal(3, model.TotalPages);
    }

    [Fact]
    public async Task Index_SearchesFirstName_AndTrimsInput()
    {
        await using var db = CreateDb(); await Seed(db);
        var model = await Model(db, "  Айдана  ", 1);
        Assert.Single(model.Students); Assert.Equal("Айдана", model.Students[0].FirstName); Assert.Equal("Айдана", model.SearchString);
    }

    [Fact]
    public async Task Index_SearchesLastName()
    {
        await using var db = CreateDb(); await Seed(db);
        Assert.Single((await Model(db, "Омаров", 1)).Students);
    }

    [Fact]
    public async Task Index_SearchesSpecialty_AndPreservesPage()
    {
        await using var db = CreateDb(); await Seed(db);
        var model = await Model(db, "ИТ", 2);
        Assert.Equal(2, model.CurrentPage); Assert.Equal("ИТ", model.SearchString); Assert.Equal(7, model.TotalCount); Assert.Equal(2, model.Students.Count);
    }

    [Fact]
    public async Task Index_EmptySearchReturnsAll()
    {
        await using var db = CreateDb(); await Seed(db);
        Assert.Equal(12, (await Model(db, "   ", 1)).TotalCount);
    }

    [Fact]
    public async Task Index_ClampsInvalidPageNumbers()
    {
        await using var db = CreateDb(); await Seed(db);
        Assert.Equal(1, (await Model(db, null, -4)).CurrentPage);
        Assert.Equal(3, (await Model(db, null, 99)).CurrentPage);
    }

    [Fact]
    public void ControllerAndMutations_AreRoleProtected()
    {
        Assert.NotNull(typeof(StudentsController).GetCustomAttributes(typeof(AuthorizeAttribute), true).SingleOrDefault());
        foreach (var name in new[] { "Create", "Edit", "Delete" })
            Assert.Contains(typeof(StudentsController).GetMethods().Where(m => m.Name == name).SelectMany(m => m.GetCustomAttributes<AuthorizeAttribute>()), a => a.Roles == "Admin");
    }

    private static async Task<StudentListViewModel> Model(ApplicationDbContext db, string? search, int page)
    {
        var controller = new StudentsController(db, new FakeImages(), NullLogger<StudentsController>.Instance);
        var result = Assert.IsType<ViewResult>(await controller.Index(search, page));
        return Assert.IsType<StudentListViewModel>(result.Model);
    }
    private static ApplicationDbContext CreateDb() => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private static async Task Seed(ApplicationDbContext db)
    {
        for(var i=1;i<=12;i++) db.Students.Add(new Student { FirstName=i==1?"Айдана":$"Аты{i}", LastName=i==2?"Омаров":$"Тегі{i}", Specialty=i<=7?"ИТ":"Дизайн", Email=$"s{i}@test.kz", Course=1 });
        await db.SaveChangesAsync();
    }
    private sealed class FakeImages : IImageUploadService
    {
        public Task<ImageUploadResult> SaveAsync(Microsoft.AspNetCore.Http.IFormFile file, CancellationToken cancellationToken=default) => Task.FromResult(ImageUploadResult.Failure("unused"));
        public Task DeleteAsync(string? webPath, CancellationToken cancellationToken=default) => Task.CompletedTask;
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TaskManagmentSystem.Data;
using TaskManagmentSystem.Models;
using TaskManagmentSystem.ViewModels;

namespace TaskManagmentSystem.Controllers
{
    [Authorize]
    public class ProjectController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProjectController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            IQueryable<Project> query = _context.Projects.Include(p => p.Manager);

            // Members only see projects assigned to them
            if (User.IsInRole("Member"))
            {
                query = query
                    .Include(p => p.AssignedMembers)
                    .Where(p => p.AssignedMembers.Any(m => m.Id == currentUser!.Id));
            }

            var projects = await query.ToListAsync();
            return View(projects);
        }

        public async Task<IActionResult> Details(int id)
        {
            var project = await _context.Projects
                .Include(p => p.Manager)
                .Include(p => p.AssignedMembers)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (project == null)
                return NotFound();

            // Members can only view projects assigned to them
            if (User.IsInRole("Member"))
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (!project.AssignedMembers.Any(m => m.Id == currentUser!.Id))
                    return Forbid();
            }

            return View(project);
        }

        [Authorize(Roles = "Admin,ProjectManager")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var managers = await _userManager.GetUsersInRoleAsync("ProjectManager");
            ViewBag.Managers = new SelectList(managers, "Id", "FullName");
            return View();
        }

        [Authorize(Roles = "Admin,ProjectManager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProjectViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var managers = await _userManager.GetUsersInRoleAsync("ProjectManager");
                ViewBag.Managers = new SelectList(managers, "Id", "FullName");
                return View(model);
            }

            var project = new Project
            {
                Name = model.Name,
                Description = model.Description,
                ManagerId = model.ManagerId
            };

            _context.Projects.Add(project);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,ProjectManager")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var project = await _context.Projects.FindAsync(id);
            if (project == null)
                return NotFound();

            var model = new ProjectViewModel
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                ManagerId = project.ManagerId
            };

            var managers = await _userManager.GetUsersInRoleAsync("ProjectManager");
            ViewBag.Managers = new SelectList(managers, "Id", "FullName", project.ManagerId);
            return View(model);
        }

        [Authorize(Roles = "Admin,ProjectManager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProjectViewModel model)
        {
            if (id != model.Id)
                return NotFound();

            if (!ModelState.IsValid)
            {
                var managers = await _userManager.GetUsersInRoleAsync("ProjectManager");
                ViewBag.Managers = new SelectList(managers, "Id", "FullName", model.ManagerId);
                return View(model);
            }

            var project = await _context.Projects.FindAsync(id);
            if (project == null)
                return NotFound();

            project.Name = model.Name;
            project.Description = model.Description;
            project.ManagerId = model.ManagerId;

            _context.Projects.Update(project);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,ProjectManager")]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var project = await _context.Projects
                .Include(p => p.Manager)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (project == null)
                return NotFound();

            return View(project);
        }

        [Authorize(Roles = "Admin,ProjectManager")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var project = await _context.Projects.FindAsync(id);
            if (project == null)
                return NotFound();

            _context.Projects.Remove(project);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,ProjectManager")]
        [HttpGet]
        public async Task<IActionResult> AssignMembers(int id)
        {
            var project = await _context.Projects
                .Include(p => p.AssignedMembers)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (project == null)
                return NotFound();

            var allMembers = await _userManager.GetUsersInRoleAsync("Member");
            var assignedIds = project.AssignedMembers.Select(m => m.Id).ToHashSet();

            var model = new AssignMembersViewModel
            {
                ProjectId = project.Id,
                ProjectName = project.Name,
                Members = allMembers.Select(m => new MemberSelection
                {
                    UserId = m.Id,
                    FullName = m.FullName,
                    Email = m.Email!,
                    IsSelected = assignedIds.Contains(m.Id)
                }).ToList()
            };

            return View(model);
        }

        [Authorize(Roles = "Admin,ProjectManager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignMembers(AssignMembersViewModel model)
        {
            var project = await _context.Projects
                .Include(p => p.AssignedMembers)
                .FirstOrDefaultAsync(p => p.Id == model.ProjectId);

            if (project == null)
                return NotFound();

            project.AssignedMembers.Clear();

            var selectedIds = model.Members
                .Where(m => m.IsSelected)
                .Select(m => m.UserId)
                .ToList();

            if (selectedIds.Any())
            {
                var selectedUsers = await _userManager.Users
                    .Where(u => selectedIds.Contains(u.Id))
                    .ToListAsync();

                foreach (var user in selectedUsers)
                {
                    project.AssignedMembers.Add(user);
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = model.ProjectId });
        }
    }
}

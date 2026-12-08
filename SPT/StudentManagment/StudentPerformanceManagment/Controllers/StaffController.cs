using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using StudentPerformanceManagement.Models;
using StudentPerformanceManagment.Models;
using StudentPerformanceManagment.Models.ViewModel;
using System.Security.Claims;

namespace StudentPerformanceManagment.Controllers
{
    [Authorize(Roles = "Staff")]
    public class StaffController : Controller
    {

        private readonly ApplicationDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public StaffController(UserManager<AppUser> userManager,
        ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }
        public async Task<IActionResult> Dashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            var today = DateTime.Now;

     
            var myTasks = await _context.Tasks
                .Include(t => t.Course)
                .Include(t => t.Subject)
                .Include(t => t.CourseGroup)
                .Where(t => t.Staff.AppUserId == userId)
                .ToListAsync();

       
            var overdueTasks = myTasks.Where(t => t.Status != Status.Completed && t.ValidTo < today).ToList();

            if (overdueTasks.Any())
            {
                foreach (var task in overdueTasks)
                {
                    task.Status = Status.Overdue; 
                }

                await _context.SaveChangesAsync();
            }

       
            var vm = new StaffDashViewModel
            {
                AppUserId = userId!,
                StaffName = user?.UserName ?? "",
                TotalTasks = myTasks.Count,
                PendingTasks = myTasks.Count(t => t.Status == Status.Pending),
                CompletedTasks = myTasks.Count(t => t.Status == Status.Completed),

                Tasks = myTasks.Select(t => new TasksViewModel
                {
                    TasksId = t.TasksId,
                    TasksTitle = t.TasksTitle,
                    TasksDescription = t.TasksDescription,
                    CourseName = t.Course?.CourseName,
                    SubjectName = t.Subject?.SubjectName,
                    GroupName = t.CourseGroup?.GroupName,
                    ValidFrom = t.ValidFrom,
                    ValidTo = t.ValidTo,
                    Status = t.Status
                }).ToList()
            };

            return View(vm);
        }





        public IActionResult AddMark(int id)
        {
            var task = _context.Tasks.Include(c => c.Course)
                .Include(cg => cg.CourseGroup)
                .Include(s => s.Subject)
                .FirstOrDefault(t => t.TasksId == id);

            if (task == null)
            {
                TempData["Error"] = "Task not found.";
                return RedirectToAction("MyTasks");
            }

            bool isExpired = task.Status == Status.Overdue || task.ValidTo < DateTime.Now || task.Status == Status.Completed;
            ViewBag.IsExpired = isExpired;
            ViewBag.Task = task;

            var students = _context.Students.Where(s => s.CourseGroupId == task.CourseGroupId)
                .Select(s => new MarkViewModel
                {
                    StudentId = s.StudentId,
                    SubjectId = task.SubjectId,
                    CourseGroupId = task.CourseGroupId,
                    PRN = s.PRN,
                    Name = s.Name,
                    TaskId = task.TasksId,
                    TheoryMarks = _context.Marks.Where(m => m.TasksId == task.TasksId && m.StudentId == s.StudentId)
                                    .Select(m => m.TheoryMarks).FirstOrDefault(),
                    LabMarks = _context.Marks.Where(m => m.TasksId == task.TasksId && m.StudentId == s.StudentId)
                                    .Select(m => m.LabMarks).FirstOrDefault(),
                    InternalMarks = _context.Marks.Where(m => m.TasksId == task.TasksId && m.StudentId == s.StudentId)
                                    .Select(m => m.InternalMarks).FirstOrDefault(),
                }).ToList();

            int markCount = _context.Marks.Count(m => m.TasksId == task.TasksId);
            ViewBag.MarkCount = markCount;
            ViewBag.StudentCount = students.Count;
            ViewBag.AllMarksEntered = students.Count > 0 && markCount >= students.Count;

            return View(students);
        }

        [HttpPost]
        public IActionResult SaveMark(UpdateStudentViewModel markviewmodel)
        {
            var task = _context.Tasks.Find(markviewmodel.TaskId);
            if (task == null)
            {
                TempData["Error"] = "Task not found.";
                return RedirectToAction("MyTasks");
            }

            // Strictly enforce deadline and task status
            if (task.Status == Status.Overdue || task.ValidTo < DateTime.Now)
            {
                TempData["Error"] = "Cannot save marks: The submission deadline has passed for this task.";
                return RedirectToAction("AddMark", new { id = markviewmodel.TaskId });
            }

            if (task.Status == Status.Completed)
            {
                TempData["Error"] = "Cannot save marks: This task has already been finalized and completed.";
                return RedirectToAction("AddMark", new { id = markviewmodel.TaskId });
            }

            var subject = _context.Subjects.Find(markviewmodel.SubjectId);
            if (subject == null)
            {
                TempData["Error"] = "Subject not found.";
                return RedirectToAction("AddMark", new { id = markviewmodel.TaskId });
            }

            if (markviewmodel.TheoryMarks < 0 || markviewmodel.TheoryMarks > subject.MaxTheoryMarks ||
                markviewmodel.LabMarks < 0 || markviewmodel.LabMarks > subject.MaxLabMarks ||
                markviewmodel.InternalMarks < 0 || markviewmodel.InternalMarks > subject.MaxInternalMarks)
            {
                TempData["Error"] = $"Invalid Marks! Marks cannot exceed Theory({subject.MaxTheoryMarks}), Lab({subject.MaxLabMarks}), Internal({subject.MaxInternalMarks}).";
                return RedirectToAction("AddMark", new { id = markviewmodel.TaskId });
            }

            var existingMark = _context.Marks
                .FirstOrDefault(m => m.StudentId == markviewmodel.StudentId && m.TasksId == markviewmodel.TaskId);

            if (existingMark != null)
            {
                existingMark.TheoryMarks = markviewmodel.TheoryMarks;
                existingMark.LabMarks = markviewmodel.LabMarks;
                existingMark.InternalMarks = markviewmodel.InternalMarks;
            }
            else
            {
                var newMark = new Mark
                {
                    TasksId = markviewmodel.TaskId,
                    StudentId = markviewmodel.StudentId,
                    SubjectId = markviewmodel.SubjectId,
                    TheoryMarks = markviewmodel.TheoryMarks,
                    LabMarks = markviewmodel.LabMarks,
                    InternalMarks = markviewmodel.InternalMarks
                };
                _context.Marks.Add(newMark);
            }

            _context.SaveChanges();
            TempData["Success"] = "Marks saved successfully!";
            return RedirectToAction("AddMark", new { id = markviewmodel.TaskId });
        }

        [HttpPost]
        public IActionResult CompleteTask(int taskId)
        {
            var task = _context.Tasks.Find(taskId);
            if (task != null)
            {
                task.Status = Status.Completed;
                _context.SaveChanges();
                TempData["Success"] = "Task finalized and marked as completed!";
                return RedirectToAction("Dashboard");
            }
            return RedirectToAction("MyTasks");
        }
        public async Task<IActionResult> MyTasks()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);

            var myTasks = await _context.Tasks
                .Include(t => t.Course)
                .Include(t => t.Subject)
                .Include(t => t.CourseGroup)
                .Where(t => t.Staff.AppUserId == userId)
                .ToListAsync();

            var vm = new StaffDashViewModel
            {
                // ✅ Identity user id goes here
                AppUserId = userId!,

                StaffName = user?.UserName ?? "",

                TotalTasks = myTasks.Count,
                PendingTasks = myTasks.Count(t => t.Status == Status.Pending),
                CompletedTasks = myTasks.Count(t => t.Status == Status.Completed),

                Tasks = myTasks.Select(t => new TasksViewModel
                {
                    TasksId = t.TasksId,
                    TasksTitle = t.TasksTitle,
                    TasksDescription = t.TasksDescription,

                    CourseName = t.Course.CourseName,
                    SubjectName = t.Subject.SubjectName,
                    GroupName = t.CourseGroup.GroupName,

                    ValidFrom = t.ValidFrom,
                    ValidTo = t.ValidTo,

                    Status = t.Status
                }).ToList()
            };


            return View(vm); // MyTasks.cshtml
        }

        public IActionResult LateRequests()
        {
            return View();
        }

    }
}

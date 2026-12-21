using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc;
using TOEIC.Controllers;
using TOEIC.Exams;
using TOEIC.Sessions;
using TOEIC.Web.Models.Student;

namespace TOEIC.Web.Controllers;

/// <summary>Giao diện sinh viên (app.txt): danh sách đề → làm bài → kết quả.</summary>
[AbpMvcAuthorize]
public class StudentController : TOEICControllerBase
{
    private readonly IStudentExamAppService _studentExamAppService;
    private readonly ISessionAppService _sessionAppService;

    public StudentController(IStudentExamAppService studentExamAppService, ISessionAppService sessionAppService)
    {
        _studentExamAppService = studentExamAppService;
        _sessionAppService = sessionAppService;
    }

    public async Task<ActionResult> Index()
    {
        var login = await _sessionAppService.GetCurrentLoginInformations();
        return View(new StudentExamListViewModel
        {
            DisplayName = login.User?.Name,
            Exams = await _studentExamAppService.GetExamsAsync()
        });
    }

    public async Task<ActionResult> Take(int id)
    {
        var attempt = await _studentExamAppService.GetAttemptAsync(id);
        if (attempt.IsSubmitted)
        {
            return RedirectToAction(nameof(Result), new { id });
        }
        return View(attempt);
    }

    public async Task<ActionResult> Result(int id)
    {
        return View(await _studentExamAppService.GetResultAsync(id));
    }
}

using System.IO;
using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using Abp.UI;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TOEIC.Authorization;
using TOEIC.Controllers;
using TOEIC.Exams;
using TOEIC.Exams.Import;

namespace TOEIC.Web.Controllers;

/// <summary>Giao diện giảng viên (web.txt): danh sách đề, import, xem trước / sửa câu, thống kê.</summary>
[AbpMvcAuthorize(PermissionNames.Pages_Exams)]
public class ExamsController : TOEICControllerBase
{
    private const long MaxImportBytes = 10 * 1024 * 1024;

    private readonly IExamAppService _examAppService;
    private readonly IExamImportService _examImportService;

    public ExamsController(IExamAppService examAppService, IExamImportService examImportService)
    {
        _examAppService = examAppService;
        _examImportService = examImportService;
    }

    public async Task<ActionResult> Index()
    {
        return View(await _examAppService.GetAllAsync());
    }

    public async Task<ActionResult> Preview(int id)
    {
        return View(await _examAppService.GetDetailAsync(id));
    }

    public async Task<ActionResult> Statistics()
    {
        return View(await _examAppService.GetStatisticsAsync());
    }

    [HttpGet]
    public ActionResult Import()
    {
        return View();
    }

    /// <summary>save = false: chỉ kiểm tra; save = true: kiểm tra rồi lưu thành đề nháp.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxImportBytes)]
    public async Task<JsonResult> Import(IFormFile file, bool save = false)
    {
        if (file == null || file.Length == 0)
        {
            throw new UserFriendlyException("Vui lòng chọn file .docx.");
        }
        if (!Path.GetExtension(file.FileName).Equals(".docx", System.StringComparison.OrdinalIgnoreCase))
        {
            throw new UserFriendlyException("Chỉ nhận file Word định dạng .docx.");
        }
        if (file.Length > MaxImportBytes)
        {
            throw new UserFriendlyException("File quá lớn (tối đa 10 MB).");
        }

        await using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        stream.Position = 0;

        return Json(await _examImportService.ImportAsync(stream, file.FileName, save));
    }
}

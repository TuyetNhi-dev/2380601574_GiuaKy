using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using TOEIC.Authorization;
using TOEIC.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace TOEIC.Web.Controllers;

[AbpMvcAuthorize]
public class HomeController : TOEICControllerBase
{
    /// <summary>Giảng viên (có quyền Pages.Exams) vào trang quản lý đề, sinh viên vào danh sách đề thi.</summary>
    public async Task<ActionResult> Index()
    {
        if (await PermissionChecker.IsGrantedAsync(PermissionNames.Pages_Exams))
        {
            return RedirectToAction("Index", "Exams");
        }
        return RedirectToAction("Index", "Student");
    }
}

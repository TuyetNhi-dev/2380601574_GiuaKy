using System.Linq;
using Abp.Authorization;
using Abp.Authorization.Roles;
using Abp.Authorization.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TOEIC.Authorization;
using TOEIC.Authorization.Roles;
using TOEIC.Authorization.Users;

namespace TOEIC.EntityFrameworkCore.Seed.Host;

/// <summary>
/// Seed vai trò Giảng viên + tài khoản mẫu (host). Mật khẩu mặc định: toeic123
/// </summary>
public class DefaultLmsUserCreator
{
    public const string LecturerRoleName = "Lecturer";
    public const string DefaultPassword = "toeic123";

    public static readonly (string UserName, string Email, string Surname, string Name)[] Students =
    {
        ("nhi.nguyen", "nhi.nguyen@student.edu.vn", "Nguyễn", "Nhi"),
        ("an.tran", "an.tran@student.edu.vn", "Trần", "An"),
        ("binh.le", "binh.le@student.edu.vn", "Lê", "Bình"),
        ("chi.pham", "chi.pham@student.edu.vn", "Phạm", "Chi"),
        ("dung.vo", "dung.vo@student.edu.vn", "Võ", "Dũng"),
    };

    private readonly TOEICDbContext _context;

    public DefaultLmsUserCreator(TOEICDbContext context)
    {
        _context = context;
    }

    public void Create()
    {
        // Vai trò Giảng viên có quyền quản lý đề thi
        var role = _context.Roles.IgnoreQueryFilters()
            .FirstOrDefault(r => r.TenantId == null && r.Name == LecturerRoleName);
        if (role == null)
        {
            role = _context.Roles.Add(new Role(null, LecturerRoleName, "Giảng viên") { IsStatic = true }).Entity;
            _context.SaveChanges();
        }

        var granted = _context.Permissions.IgnoreQueryFilters()
            .OfType<RolePermissionSetting>()
            .Any(p => p.TenantId == null && p.RoleId == role.Id && p.Name == PermissionNames.Pages_Exams);
        if (!granted)
        {
            _context.Permissions.Add(new RolePermissionSetting
            {
                TenantId = null,
                Name = PermissionNames.Pages_Exams,
                IsGranted = true,
                RoleId = role.Id
            });
            _context.SaveChanges();
        }

        var lecturer = EnsureUser("hoang.nguyen", "hoang.nguyen@university.edu.vn", "ThS. Nguyễn", "Minh Hoàng");
        if (!_context.UserRoles.IgnoreQueryFilters().Any(ur => ur.UserId == lecturer.Id && ur.RoleId == role.Id))
        {
            _context.UserRoles.Add(new UserRole(null, lecturer.Id, role.Id));
            _context.SaveChanges();
        }

        foreach (var s in Students)
        {
            EnsureUser(s.UserName, s.Email, s.Surname, s.Name);
        }
    }

    private User EnsureUser(string userName, string email, string surname, string name)
    {
        var normalized = userName.ToUpperInvariant();
        var user = _context.Users.IgnoreQueryFilters()
            .FirstOrDefault(u => u.TenantId == null && u.NormalizedUserName == normalized);
        if (user != null) return user;

        user = new User
        {
            TenantId = null,
            UserName = userName,
            Name = name,
            Surname = surname,
            EmailAddress = email,
            IsEmailConfirmed = true,
            IsActive = true
        };
        user.Password = new PasswordHasher<User>(new OptionsWrapper<PasswordHasherOptions>(new PasswordHasherOptions()))
            .HashPassword(user, DefaultPassword);
        user.SetNormalizedNames();

        user = _context.Users.Add(user).Entity;
        _context.SaveChanges();
        return user;
    }
}

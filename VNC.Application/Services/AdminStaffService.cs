using Microsoft.EntityFrameworkCore;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Staffs;
using VNC.Domain.Entities;

namespace VNC.Application.Services
{
    public class AdminStaffService : IAdminStaffService
    {
        private readonly IAppDbContext _context;
        private readonly IUserContextService _userContextService;

        public AdminStaffService(IAppDbContext context, IUserContextService userContextService)
        {
            _context = context;
            _userContextService = userContextService;
        }

        public async Task<PagedResult<AdminStaffDto>> GetStaffsAsync(GetAdminStaffsRequest request)
        {
            request.PageNumber = Math.Max(1, request.PageNumber);
            request.PageSize = Math.Clamp(request.PageSize, 1, 100);

            var query = _context.Staffs
                .Include(s => s.Role)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLower();
                query = query.Where(s =>
                    s.FullName.ToLower().Contains(term)
                    || s.Email.ToLower().Contains(term));
            }

            if (request.IsActive.HasValue)
            {
                query = query.Where(s => s.IsActive == request.IsActive.Value);
            }

            if (request.RoleId.HasValue)
            {
                query = query.Where(s => s.RoleId == request.RoleId.Value);
            }

            var items = query
                .OrderByDescending(s => s.CreatedAt)
                .Select(s => new AdminStaffDto
                {
                    StaffId = s.StaffId,
                    FullName = s.FullName,
                    Email = s.Email,
                    AvatarUrl = s.AvatarUrl,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt,
                    RoleId = s.RoleId,
                    RoleName = s.Role.RoleName
                });

            return await PagedResult<AdminStaffDto>.CreateAsync(items, request.PageNumber, request.PageSize);
        }

        public async Task<AdminStaffDto?> GetStaffByIdAsync(int id)
        {
            return await _context.Staffs
                .Include(s => s.Role)
                .Where(s => s.StaffId == id)
                .Select(s => new AdminStaffDto
                {
                    StaffId = s.StaffId,
                    FullName = s.FullName,
                    Email = s.Email,
                    AvatarUrl = s.AvatarUrl,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt,
                    RoleId = s.RoleId,
                    RoleName = s.Role.RoleName
                })
                .FirstOrDefaultAsync();
        }

        public async Task<AdminStaffDto> CreateStaffAsync(CreateStaffRequest request)
        {
            var normalizedEmail = request.Email.Trim().ToLower();
            var emailExists = await _context.Staffs.AnyAsync(s => s.Email.ToLower() == normalizedEmail);
            if (emailExists)
            {
                throw new ArgumentException("Email nhân viên đã tồn tại trên hệ thống.");
            }

            var roleExists = await _context.Roles.AnyAsync(r => r.RoleId == request.RoleId);
            if (!roleExists)
            {
                throw new ArgumentException("Vai trò không tồn tại.");
            }

            var staff = new Staff
            {
                FullName = request.FullName.Trim(),
                Email = request.Email.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                RoleId = request.RoleId,
                AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim(),
                IsActive = request.IsActive,
                CreatedAt = DateTime.Now
            };

            _context.Staffs.Add(staff);
            await _context.SaveChangesAsync();

            return (await GetStaffByIdAsync(staff.StaffId))!;
        }

        public async Task<bool> UpdateStaffAsync(int id, UpdateStaffRequest request)
        {
            var staff = await _context.Staffs.FirstOrDefaultAsync(s => s.StaffId == id);
            if (staff == null)
            {
                return false;
            }

            var normalizedEmail = request.Email.Trim().ToLower();
            var emailExists = await _context.Staffs
                .AnyAsync(s => s.StaffId != id && s.Email.ToLower() == normalizedEmail);
            if (emailExists)
            {
                throw new ArgumentException("Email nhân viên đã tồn tại trên hệ thống.");
            }

            var roleExists = await _context.Roles.AnyAsync(r => r.RoleId == request.RoleId);
            if (!roleExists)
            {
                throw new ArgumentException("Vai trò không tồn tại.");
            }

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                if (request.Password.Trim().Length < 6)
                {
                    throw new ArgumentException("Mật khẩu phải có ít nhất 6 ký tự.");
                }

                staff.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            }

            staff.FullName = request.FullName.Trim();
            staff.Email = request.Email.Trim();
            staff.RoleId = request.RoleId;
            staff.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();
            staff.IsActive = request.IsActive;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> LockStaffAsync(int id)
        {
            var staff = await _context.Staffs.FirstOrDefaultAsync(s => s.StaffId == id);
            if (staff == null)
            {
                return false;
            }

            var currentUserId = _userContextService.GetUserId();
            if (currentUserId.HasValue && currentUserId.Value == id)
            {
                throw new InvalidOperationException("Không thể tự khóa tài khoản đang đăng nhập.");
            }

            staff.IsActive = false;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UnlockStaffAsync(int id)
        {
            var staff = await _context.Staffs.FirstOrDefaultAsync(s => s.StaffId == id);
            if (staff == null)
            {
                return false;
            }

            staff.IsActive = true;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<AdminRoleDto>> GetRolesAsync()
        {
            return await _context.Roles
                .AsNoTracking()
                .OrderBy(r => r.RoleId)
                .Select(r => new AdminRoleDto
                {
                    RoleId = r.RoleId,
                    RoleName = r.RoleName,
                    Description = r.Description
                })
                .ToListAsync();
        }
    }
}

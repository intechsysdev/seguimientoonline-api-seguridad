using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Seguridad.Models.Dto;
using Seguridad.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Database
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(
                DbContextOptions<ApplicationDbContext> options
            )
                : base(options)
        {

        }

        public ApplicationDbContext()
        {

        }

        public DbSet<ApplicationConfigE> ApplicationsConfig { get; set; }
        public DbSet<ApplicationE> Applications { get; set; }
        public DbSet<TenantE> Tenants { get; set; }
        public DbSet<TenantProfileE> TenantsProfiles { get; set; }
        public DbSet<UserTenantE> UsersTenants { get; set; }
        public DbSet<UserTenantDto> UserTenantDtos { get; set; }
        public DbSet<AspNetUserE> AspNetUserDtos { get; set; }
        public DbSet<UserPhotoDto> AspNetUserPhotosDtos { get; set; }
        public DbSet<ProfileE> Profiles { get; set; }
        public DbSet<TenantDto> TenantDtos { get; set; }
        public DbSet<ApplicationConfigDto> ApplicationConfigDtos { get; set; }
        public DbSet<UserAssignmentE> UsersAssignments { get; set; }
        public DbSet<UserAssigmentDto> UserAssigmentDtos { get; set; }
        public DbSet<UserProfileE> UsersProfiles { get; set; }
        public DbSet<ParamE> Params { get; set; }
        public DbSet<PermissionDto> PermissionDtos { get; set; }
        public DbSet<PermissionE> AspNetPermissions { get; set; }
        public DbSet<ModuleE> AspNetModules { get; set; }
        public DbSet<PermissionModuleE> AspNetPermissionsModules { get; set; }
        public DbSet<PermissionRoleE> AspNetPermissionsRoles { get; set; }
        public DbSet<PermissionRoleAssigmentE> PermissionRoleAssigmentEs { get; set; }
        public DbSet<AspNetWithOutRolE> AspNetWithOutRolEs { get; set; }
        public DbSet<AudithE> Audiths { get; set; }
        public DbSet<ModuleRoleDto> ModuleRoleDtos { get; set; }
        public DbSet<ModuleRoleE> AspNetModulesRoles { get; set; }
        public DbSet<SettingsCompanyE> SettingsCompanies { get; set; }
        

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SettingsCompanyE>().HasNoKey();
            modelBuilder.Entity<ModuleRoleDto>().HasNoKey();
            modelBuilder.Entity<PermissionDto>().HasNoKey();
            modelBuilder.Entity<TenantProfileE>().
                 HasKey(c => new { c.IDProfile, c.IDTenant });
            modelBuilder.Entity<UserTenantE>().
               HasKey(c => new { c.UserId, c.IDTenant });
            modelBuilder.Entity<ModuleRoleE>().
               HasKey(c => new { c.ModuleId, c.RoleId });
            base.OnModelCreating(modelBuilder);
        }
    }
}

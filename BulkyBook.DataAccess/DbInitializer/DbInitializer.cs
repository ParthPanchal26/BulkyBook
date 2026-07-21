using BulkyBook.DataAccess.Data;
using BulkyBook.Models;
using BulkyBook.Utility;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace BulkyBook.DataAccess.DbInitializer
{
    public class DbInitializer : IDbInitializer
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public DbInitializer(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager
        )
        {
            _db = db;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task InitializeAsync()
        {
            try
            {
                if((await _db.Database.GetPendingMigrationsAsync()).Any())
                {
                    await _db.Database.MigrateAsync();
                }
            }
            catch(Exception ex)
            {
                throw new Exception(ex.Message);
            }

            if (!await _roleManager.RoleExistsAsync(SD.RoleCustomer))
                await _roleManager.CreateAsync(new IdentityRole(SD.RoleCustomer));

            if (!await _roleManager.RoleExistsAsync(SD.RoleAdmin))
                await _roleManager.CreateAsync(new IdentityRole(SD.RoleAdmin));

            if (!await _roleManager.RoleExistsAsync(SD.RoleEmployee))
                await _roleManager.CreateAsync(new IdentityRole(SD.RoleEmployee));

            ApplicationUser user = await _userManager.FindByEmailAsync("admin@bulkybook.com");
            if(user == null)
            {
                var newUser = new ApplicationUser
                {
                    UserName = "admin@bulkybook.com",
                    Email = "admin@bulkybook.com",
                    EmailConfirmed = true,
                    Name = "Parth Panchal",
                    PhoneNumber = "012 3456 789",
                    StreetAddress = "First road, left side",
                    State = "Some where in india",
                    PostalCode = "132546",
                    City = "somewhre in state"
                };

                var res = await _userManager.CreateAsync(newUser, "Admin@1234");

                if(res.Succeeded)
                {
                    var admin = await _userManager.FindByEmailAsync("admin@bulkybook.com");
                    await _userManager.AddToRoleAsync(admin, SD.RoleAdmin);
                }
            }

        }

    }
}

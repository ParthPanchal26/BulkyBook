using System;
using System.Collections.Generic;
using System.Text;

namespace BulkyBook.Models.ViewModels
{
    public class UserRoleList
    {
        public ApplicationUser ApplicationUser { get; set; }
        public IEnumerable<string>? RolesList { get; set; }
        public string? Role { get; set; }
    }
}

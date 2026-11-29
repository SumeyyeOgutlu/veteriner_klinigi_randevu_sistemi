using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Models;
namespace Veteriner_Klinik.Data
{
    public class AppDbContext: IdentityDbContext<ApplicationUser>
    {

    }
}

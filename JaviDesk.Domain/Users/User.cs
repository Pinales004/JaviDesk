using JaviDesk.Domain.Base;
using JaviDesk.Domain.Devices;

namespace JaviDesk.Domain.Users
{
    public class User : AuditableEntity
    {
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public ICollection<Device> Devices { get; set; } = new List<Device>();
    }
}

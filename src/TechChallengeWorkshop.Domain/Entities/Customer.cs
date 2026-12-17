using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities
{
    // Customer entity
    public partial class Customer : Entity
    {
        public string Name { get; private set; } = null!;
        public Document Document { get; private set; } = null!;
        public string Phone { get; private set; } = null!;
        public string Email { get; private set; } = null!;
        public DateTime RegistrationDate { get; private set; }

        private Customer()
        {
        }

        public Customer(string name, Document document, string phone, string email)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new EmptyCustomerNameException();
            if (document == null) throw new NullCustomerDocumentException();
            if (String.IsNullOrWhiteSpace(phone)) throw new EmptyCustomerPhoneException();
            if (!IsValidPhone(phone)) throw new InvalidCustomerPhoneException();
            if (String.IsNullOrWhiteSpace(email)) throw new EmptyCustomerEmailException();
            if (!IsValidEmail(email)) throw new InvalidCustomerEmailException();

            Name = name;
            Document = document;
            Phone = phone;
            Email = email;
            RegistrationDate = DateTime.UtcNow;
        }

        private static bool IsValidEmail(string email)
        {
            if (!EmailFormatRegex().IsMatch(email)) return false;
            else return true;
        }

        private static bool IsValidPhone(string phone)
        {
            var digitsOnly = NonDigitsRegex().Replace(phone, string.Empty);

            if (!PhoneFormatRegex().IsMatch(digitsOnly)) return false;
            else return true;
            
        }

        [GeneratedRegex(@"\D")]
        private static partial Regex NonDigitsRegex();

        [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
        private static partial Regex EmailFormatRegex();

        [GeneratedRegex(@"^[1-9]\d{6,14}$")]
        private static partial Regex PhoneFormatRegex();
    }
}

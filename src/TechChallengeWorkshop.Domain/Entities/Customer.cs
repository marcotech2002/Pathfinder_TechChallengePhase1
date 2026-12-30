using System.Text.RegularExpressions;
using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities
{
    public partial class Customer : Entity
    {
        private readonly List<Vehicle> _vehicles = [];
        private readonly IReadOnlyCollection<Vehicle> _vehiclesView;

        public string Name { get; private set; } = null!;
        public Document Document { get; private set; } = null!;
        public string Phone { get; private set; } = null!;
        public string Email { get; private set; } = null!;
        public DateTime RegistrationDate { get; private set; }
        public IReadOnlyCollection<Vehicle> Vehicles => _vehiclesView;

        private Customer()
        {
            _vehiclesView = _vehicles.AsReadOnly();
        }

        public Customer(string name, Document document, string phone, string email)
        {
            _vehiclesView = _vehicles.AsReadOnly();
            UpdateDetails(name, document, phone, email);
            RegistrationDate = DateTime.UtcNow;
        }

        public void UpdateDetails(string name, Document document, string phone, string email)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new EmptyCustomerNameException();
            if (document == null) throw new NullCustomerDocumentException();
            if (string.IsNullOrWhiteSpace(phone)) throw new EmptyCustomerPhoneException();
            if (!IsValidPhone(phone)) throw new InvalidCustomerPhoneException();
            if (string.IsNullOrWhiteSpace(email)) throw new EmptyCustomerEmailException();
            if (!IsValidEmail(email)) throw new InvalidCustomerEmailException();

            Name = name;
            Document = document;
            Phone = "+" + NonDigitsRegex().Replace(phone, string.Empty);
            Email = email;
        }

        private static bool IsValidEmail(string email) => EmailFormatRegex().IsMatch(email);

        private static bool IsValidPhone(string phone)
        {
            if (!PhoneInputFormatRegex().IsMatch(phone)) return false;

            var digitsOnly = NonDigitsRegex().Replace(phone, string.Empty);
            return Regex.IsMatch(digitsOnly, @"^[1-9]\d{7,14}$");
        }

        [GeneratedRegex(@"\D")]
        private static partial Regex NonDigitsRegex();

        [GeneratedRegex(@"^\+[0-9().\s-]+$")]
        private static partial Regex PhoneInputFormatRegex();

        [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
        private static partial Regex EmailFormatRegex();

    }
}

using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Domain.Tests.Validation
{
    [TestFixture]
    public class ContactValidatorTests
    {
        [Test]
        public void Validate_ValidNameAndEmail_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
                ContactValidator.Validate(name: "John Doe", email: "john.doe@example.com")
            );
        }

        [Test]
        public void Validate_EmptyName_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                ContactValidator.Validate(name: string.Empty, email: "john.doe@example.com")
            );

            Assert.That(ex!.Message, Does.Contain("name"));
        }

        [Test]
        public void Validate_InvalidEmail_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                ContactValidator.Validate(name: "John Doe", email: "not-an-email")
            );

            Assert.That(ex!.Message, Does.Contain("email"));
        }

        [TestCase("+44 20 7946 0958", "+442079460958")]
        [TestCase("+1 555 123 4567", "+15551234567")]
        public void Validate_ValidInternationalPhone_ReturnsNormalizedPhone(
            string phone,
            string expected
        )
        {
            var result = ContactValidator.Validate(
                name: "John Doe",
                email: "john.doe@example.com",
                phone: phone
            );

            Assert.That(result, Is.EqualTo(expected));
        }

        [Test]
        public void Validate_NationalPhoneWithDefaultRegion_ReturnsNormalizedPhone()
        {
            var result = ContactValidator.Validate(
                name: "John Doe",
                email: "john.doe@example.com",
                phone: "(555) 123-4567",
                defaultPhoneRegion: "US"
            );

            Assert.That(result, Is.EqualTo("+15551234567"));
        }

        [TestCase("555-123-4567 x123")]
        [TestCase("555-123-4567 ext 123")]
        [TestCase("555-123-4567 ex 123")]
        public void Validate_PhoneWithExtension_ReturnsNormalizedPhone(string phone)
        {
            var result = ContactValidator.Validate(
                name: "John Doe",
                email: "john.doe@example.com",
                phone: phone
            );

            Assert.That(result, Is.EqualTo("+15551234567 ext 123"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void Validate_BlankPhone_ReturnsNull(string? phone)
        {
            var result = ContactValidator.Validate(
                name: "John Doe",
                email: "john.doe@example.com",
                phone: phone
            );

            Assert.That(result, Is.Null);
        }

        [Test]
        public void Validate_InvalidPhone_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                ContactValidator.Validate(
                    name: "John Doe",
                    email: "john.doe@example.com",
                    phone: "mint"
                )
            );

            Assert.That(ex!.Message, Does.Contain("phone"));
        }
    }
}

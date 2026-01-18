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
                ContactValidator.Validate(
                    name: "John Doe",
                    email: "john.doe@example.com"
                )
            );
        }

        [Test]
        public void Validate_EmptyName_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                ContactValidator.Validate(
                    name: string.Empty,
                    email: "john.doe@example.com"
                )
            );

            Assert.That(ex!.Message, Does.Contain("name"));
        }

        [Test]
        public void Validate_InvalidEmail_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                ContactValidator.Validate(
                    name: "John Doe",
                    email: "not-an-email"
                )
            );

            Assert.That(ex!.Message, Does.Contain("email"));
        }
    }
}
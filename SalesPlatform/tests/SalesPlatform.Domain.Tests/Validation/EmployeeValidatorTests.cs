using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Domain.Tests.Validation
{
    [TestFixture]
    public class EmployeeValidatorTests
    {
        [Test]
        public void Validate_ValidNameAndEmail_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
                EmployeeValidator.Validate(
                    name: "Jane Smith",
                    email: "jane.smith@example.com"
                )
            );
        }

        [Test]
        public void Validate_EmptyName_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                EmployeeValidator.Validate(
                    name: string.Empty,
                    email: "jane.smith@example.com"
                )
            );

            Assert.That(ex!.Message, Does.Contain("name"));
        }

        [Test]
        public void Validate_InvalidEmail_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                EmployeeValidator.Validate(
                    name: "Jane Smith",
                    email: "invalid-email"
                )
            );

            Assert.That(ex!.Message, Does.Contain("email"));
        }
    }
}
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Domain.Tests.Validation
{
    [TestFixture]
    public class CompanyValidatorTests
    {
        [Test]
        public void Validate_ValidName_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
                CompanyValidator.Validate(
                    name: "Contoso"
                )
            );
        }

        [Test]
        public void Validate_EmptyStringName_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                CompanyValidator.Validate(
                    name: string.Empty
                )
            );

            Assert.That(ex!.Message, Does.Contain("name"));
        }
    }
}
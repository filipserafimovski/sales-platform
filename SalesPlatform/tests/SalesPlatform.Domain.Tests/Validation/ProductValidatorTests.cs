using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Domain.Tests.Validation
{
    [TestFixture]
    public class ProductValidatorTests
    {
        [Test]
        public void Validate_AllValuesValid_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
                ProductValidator.Validate(
                    name: "Asus Laptop",
                    price: 50m
                )
            );
        }

        [Test]
        public void Validate_EmptyStringName_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                ProductValidator.Validate(
                    name: string.Empty,
                    price: 10m
                )
            );

            Assert.That(ex!.Message, Does.Contain("name"));
        }

        [Test]
        public void Validate_PriceNegative_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                ProductValidator.Validate(
                    name: "Blowdryer",
                    price: -10m
                )
            );
        }
    }
}
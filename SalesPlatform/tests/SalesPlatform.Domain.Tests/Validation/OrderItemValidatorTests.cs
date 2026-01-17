using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Domain.Tests.Validation
{
    [TestFixture]
    public class OrderItemValidatorTests
    {
        [Test]
        public void Validate_AllValuesValid_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
                OrderItemValidator.Validate(
                    quantity: 2,
                    unitPrice: 50m,
                    discountPercent: 10
                )
            );
        }

        [Test]
        public void Validate_QuantityZero_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                OrderItemValidator.Validate(
                    quantity: 0,
                    unitPrice: 10m,
                    discountPercent: 0
                )
            );

            Assert.That(ex!.Message, Does.Contain("Quantity"));
        }

        [Test]
        public void Validate_QuantityNegative_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                OrderItemValidator.Validate(
                    quantity: -1,
                    unitPrice: 10m,
                    discountPercent: 0
                )
            );
        }

        [Test]
        public void Validate_UnitPriceNegative_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                OrderItemValidator.Validate(
                    quantity: 1,
                    unitPrice: -0.01m,
                    discountPercent: 0
                )
            );
        }

        [Test]
        public void Validate_DiscountBelowZero_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                OrderItemValidator.Validate(
                    quantity: 1,
                    unitPrice: 10m,
                    discountPercent: -1
                )
            );
        }

        [Test]
        public void Validate_DiscountAboveHundred_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                OrderItemValidator.Validate(
                    quantity: 1,
                    unitPrice: 10m,
                    discountPercent: 101
                )
            );
        }
    }
}

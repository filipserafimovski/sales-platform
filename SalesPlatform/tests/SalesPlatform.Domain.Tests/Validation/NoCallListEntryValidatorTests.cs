using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Domain.Tests.Validation
{
    [TestFixture]
    public class NoCallListEntryValidatorTests
    {
        [Test]
        public void Validate_ValidContactEntry_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
                NoCallListEntryValidator.Validate(
                    contactId: 5,
                    companyId: null,
                    reason: "Requested to never be contacted again"
                )
            );
        }

        [Test]
        public void Validate_ValidCompanyEntry_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
                NoCallListEntryValidator.Validate(
                    contactId: 5,
                    companyId: null,
                    reason: "Threatened with legal action"
                )
            );
        }

        [Test]
        public void Validate_NoReasonProvided_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                NoCallListEntryValidator.Validate(
                    contactId: 5,
                    companyId: null,
                    reason: string.Empty
                )
            );
        }

        [Test]
        public void Validate_NoContactOrCompanySpecified_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                NoCallListEntryValidator.Validate(
                    contactId: null,
                    companyId: null,
                    reason: "Became hostile towards sales rep"
                )
            );
        }

        [Test]
        public void Validate_BothContactAndCompanySpecified_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                NoCallListEntryValidator.Validate(
                    contactId: 5,
                    companyId: 10,
                    reason: "Became hostile towards sales rep"
                )
            );
        }
    }
}

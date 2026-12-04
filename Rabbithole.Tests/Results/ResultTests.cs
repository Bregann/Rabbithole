using Rabbithole.Domain.Results;

namespace Rabbithole.Tests.Results
{
    [TestFixture]
    public class ResultTests
    {
        [Test]
        public void Ok_WithValue_ShouldSucceedWithValueAndNoError()
        {
            // Act
            var result = Result.Ok(42);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value, Is.EqualTo(42));
            Assert.That(result.Error, Is.Empty);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.None));
        }

        [Test]
        public void Fail_ShouldBeBadRequestWithError()
        {
            // Act
            var result = Result.Fail("Name is required");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Name is required"));
        }

        [TestCase(ResultErrorType.NotFound)]
        [TestCase(ResultErrorType.Conflict)]
        [TestCase(ResultErrorType.Unauthorized)]
        public void TypedFail_ShouldCarryTheMatchingErrorType(ResultErrorType errorType)
        {
            // Act
            var result = errorType switch
            {
                ResultErrorType.NotFound => Result.NotFoundFail<int>("error"),
                ResultErrorType.Conflict => Result.ConflictFail<int>("error"),
                _ => Result.UnauthorizedFail<int>("error")
            };

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(errorType));
        }

        [Test]
        public void Value_OnFailedResult_ShouldThrow()
        {
            // Arrange
            var result = Result.NotFoundFail<int>("Playlist not found");

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => _ = result.Value);
        }
    }
}

using Rabbithole.Domain.Helpers.Http;

namespace Rabbithole.Tests.Helpers.Http
{
    [TestFixture]
    public class BoundedStreamTests
    {
        [Test]
        public async Task Read_ShouldStopAtTheBound()
        {
            // Arrange
            await using var stream = new BoundedStream(new MemoryStream(Enumerable.Range(0, 50).Select(x => (byte)x).ToArray()), 10);
            using var copy = new MemoryStream();

            // Act
            await stream.CopyToAsync(copy);

            // Assert
            Assert.That(copy.ToArray(), Is.EqualTo(Enumerable.Range(0, 10).Select(x => (byte)x).ToArray()));
            Assert.That(stream.Length, Is.EqualTo(10));
            Assert.That(stream.Position, Is.EqualTo(10));
        }

        [Test]
        public void Read_WhenTheInnerStreamIsShorter_ShouldEndWithIt()
        {
            // Arrange
            using var stream = new BoundedStream(new MemoryStream([1, 2, 3]), 10);
            var buffer = new byte[10];

            // Act
            var first = stream.Read(buffer, 0, 10);
            var second = stream.Read(buffer, 0, 10);

            // Assert
            Assert.That(first, Is.EqualTo(3));
            Assert.That(second, Is.EqualTo(0));
        }

        [Test]
        public void Dispose_ShouldDisposeTheInnerStream()
        {
            // Arrange
            var inner = new MemoryStream([1, 2, 3]);
            var stream = new BoundedStream(inner, 2);

            // Act
            stream.Dispose();

            // Assert
            Assert.That(inner.CanRead, Is.False);
        }
    }
}

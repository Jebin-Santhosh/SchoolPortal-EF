using Moq;
using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Repositories;
using SchoolPortal.Api.Services;

namespace SchoolPortal.Tests;

public class MarkServiceTests
{
    private static MarkRequest Valid() => new() { StudentId = 2, SubjectId = 1, Score = 85, EnteredBy = 1 };

    [Fact]
    public void GetAll_ReturnsEveryMarkFromRepository()
    {
        var repo = new Mock<IMarkRepository>();
        repo.Setup(x => x.GetAll()).Returns(new List<MarkDto> { new() { MarkId = 1 }, new() { MarkId = 2 } });
        var s = new MarkService(repo.Object);

        var res = s.GetAll();

        Assert.Equal(2, res.Count);
    }

    [Fact]
    public void Add_ValidRequest_ReturnsNewId_AndCallsRepositoryOnce()
    {
        var repo = new Mock<IMarkRepository>();
        repo.Setup(x => x.Add(It.IsAny<MarkRequest>())).Returns(10);
        var s = new MarkService(repo.Object);

        var id = s.Add(Valid());

        Assert.Equal(10, id);
        repo.Verify(x => x.Add(It.IsAny<MarkRequest>()), Times.Once);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Add_ScoreOutOfRange_Throws_AndNeverHitsDatabase(int score)
    {
        var repo = new Mock<IMarkRepository>();
        var s = new MarkService(repo.Object);
        var req = Valid();
        req.Score = score;

        Assert.Throws<ArgumentException>(() => s.Add(req));
        repo.Verify(x => x.Add(It.IsAny<MarkRequest>()), Times.Never);
    }

    [Fact]
    public void Add_NullRequest_ThrowsArgumentException()
    {
        var s = new MarkService(new Mock<IMarkRepository>().Object);

        Assert.Throws<ArgumentException>(() => s.Add(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void GetById_InvalidId_ReturnsNull_WithoutQueryingDatabase(int id)
    {
        var repo = new Mock<IMarkRepository>();
        var s = new MarkService(repo.Object);

        var res = s.GetById(id);

        Assert.Null(res);
        repo.Verify(x => x.GetById(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public void Delete_IdNotInDatabase_ReturnsFalse()
    {
        var repo = new Mock<IMarkRepository>();
        repo.Setup(x => x.Delete(99)).Returns(false);
        var s = new MarkService(repo.Object);

        Assert.False(s.Delete(99));
    }

    [Fact]
    public void Add_WhenDatabaseFails_ExceptionIsNotSwallowed()
    {
        var repo = new Mock<IMarkRepository>();
        repo.Setup(x => x.Add(It.IsAny<MarkRequest>())).Throws(new TimeoutException("Database unavailable"));
        var s = new MarkService(repo.Object);

        var ex = Assert.Throws<TimeoutException>(() => s.Add(Valid()));
        Assert.Equal("Database unavailable", ex.Message);
    }
}
using Microsoft.AspNetCore.Identity;
using MockQueryable;
using Moq;
using PromotionsCRM.Data.Repository.Contracts;
using PromotionsCRM.Services.DTOs.UserManagement.Request;
using PromotionsCRM.Services.Implementations;

namespace PromotionsCRM.Services.Tests
{
    [TestFixture]
    public class UserManagementServiceTests
    {
        private Mock<UserManager<IdentityUser>> _userManagerMock = null!;
        private Mock<RoleManager<IdentityRole>> _roleManagerMock = null!;
        private Mock<ISubmissionRepository> _submissionRepositoryMock = null!;

        [SetUp]
        public void Setup()
        {
            var userStoreMock = new Mock<IUserStore<IdentityUser>>();
            _userManagerMock = new Mock<UserManager<IdentityUser>>(
                userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

            var roleStoreMock = new Mock<IRoleStore<IdentityRole>>();
            _roleManagerMock = new Mock<RoleManager<IdentityRole>>(
                roleStoreMock.Object, null!, null!, null!, null!);

            _submissionRepositoryMock = new Mock<ISubmissionRepository>();
        }

        [Test]
        public async Task AssignRoleAsync_TargetingSelf_ReturnsFalse()
        {
            var service = CreateService();

            var request = new UserRoleRequestDto { UserId = "user-1", RoleName = "Administrator" };

            bool result = await service.AssignRoleAsync(request, currentUserId: "user-1");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task AssignRoleAsync_UserNotFound_ReturnsFalse()
        {
            _userManagerMock
                .Setup(m => m.FindByIdAsync("user-2"))
                .ReturnsAsync((IdentityUser?)null);

            var service = CreateService();

            var request = new UserRoleRequestDto { UserId = "user-2", RoleName = "Administrator" };

            bool result = await service.AssignRoleAsync(request, currentUserId: "admin-1");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task AssignRoleAsync_RoleDoesNotExist_ReturnsFalse()
        {
            var targetUser = new IdentityUser { Id = "user-2", Email = "user@test.com" };

            _userManagerMock
                .Setup(m => m.FindByIdAsync("user-2"))
                .ReturnsAsync(targetUser);

            _roleManagerMock
                .Setup(m => m.RoleExistsAsync("Manager"))
                .ReturnsAsync(false);

            var service = CreateService();

            var request = new UserRoleRequestDto { UserId = "user-2", RoleName = "Manager" };

            bool result = await service.AssignRoleAsync(request, currentUserId: "admin-1");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task AssignRoleAsync_UserAlreadyInRole_ReturnsFalse()
        {
            var targetUser = new IdentityUser { Id = "user-2", Email = "user@test.com" };

            _userManagerMock
                .Setup(m => m.FindByIdAsync("user-2"))
                .ReturnsAsync(targetUser);

            _roleManagerMock
                .Setup(m => m.RoleExistsAsync("User"))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(m => m.IsInRoleAsync(targetUser, "User"))
                .ReturnsAsync(true);

            var service = CreateService();

            var request = new UserRoleRequestDto { UserId = "user-2", RoleName = "User" };

            bool result = await service.AssignRoleAsync(request, currentUserId: "admin-1");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task AssignRoleAsync_ValidRequest_AssignsRoleAndReturnsTrue()
        {
            var targetUser = new IdentityUser { Id = "user-2", Email = "user@test.com" };

            _userManagerMock
                .Setup(m => m.FindByIdAsync("user-2"))
                .ReturnsAsync(targetUser);

            _roleManagerMock
                .Setup(m => m.RoleExistsAsync("Administrator"))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(m => m.IsInRoleAsync(targetUser, "Administrator"))
                .ReturnsAsync(false);

            _userManagerMock
                .Setup(m => m.AddToRoleAsync(targetUser, "Administrator"))
                .ReturnsAsync(IdentityResult.Success);

            var service = CreateService();

            var request = new UserRoleRequestDto { UserId = "user-2", RoleName = "Administrator" };

            bool result = await service.AssignRoleAsync(request, currentUserId: "admin-1");

            Assert.That(result, Is.True);
            _userManagerMock.Verify(m => m.AddToRoleAsync(targetUser, "Administrator"), Times.Once);
        }

        [Test]
        public async Task RemoveRoleAsync_UserNotInRole_ReturnsFalse()
        {
            var targetUser = new IdentityUser { Id = "user-2", Email = "user@test.com" };

            _userManagerMock
                .Setup(m => m.FindByIdAsync("user-2"))
                .ReturnsAsync(targetUser);

            _roleManagerMock
                .Setup(m => m.RoleExistsAsync("Administrator"))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(m => m.IsInRoleAsync(targetUser, "Administrator"))
                .ReturnsAsync(false);

            var service = CreateService();

            var request = new UserRoleRequestDto { UserId = "user-2", RoleName = "Administrator" };

            bool result = await service.RemoveRoleAsync(request, currentUserId: "admin-1");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task RemoveRoleAsync_ValidRequest_RemovesRoleAndReturnsTrue()
        {
            var targetUser = new IdentityUser { Id = "user-2", Email = "user@test.com" };

            _userManagerMock
                .Setup(m => m.FindByIdAsync("user-2"))
                .ReturnsAsync(targetUser);

            _roleManagerMock
                .Setup(m => m.RoleExistsAsync("User"))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(m => m.IsInRoleAsync(targetUser, "User"))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(m => m.RemoveFromRoleAsync(targetUser, "User"))
                .ReturnsAsync(IdentityResult.Success);

            var service = CreateService();

            var request = new UserRoleRequestDto { UserId = "user-2", RoleName = "User" };

            bool result = await service.RemoveRoleAsync(request, currentUserId: "admin-1");

            Assert.That(result, Is.True);
        }


        [Test]
        public async Task DeleteUserAsync_TargetingSelf_ReturnsFalse()
        {
            var service = CreateService();

            bool result = await service.DeleteUserAsync("user-1", currentUserId: "user-1");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task DeleteUserAsync_UserHasProcessedSubmissions_ReturnsFalse()
        {
            var targetUser = new IdentityUser { Id = "user-2", Email = "staff@test.com" };

            _userManagerMock
                .Setup(m => m.FindByIdAsync("user-2"))
                .ReturnsAsync(targetUser);

            var processedSubmission = new PromotionsCRM.Data.Models.Submission
            {
                Id = 1,
                PromotionId = 1,
                ProcessedById = "user-2",
                Status = PromotionsCRM.Common.Enums.StatusName.Valid,
                PurchaseDate = DateTime.Today,
                SubmittedOn = DateTime.Today
            };

            _submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<PromotionsCRM.Data.Models.Submission> { processedSubmission }.BuildMock());

            var service = CreateService();

            bool result = await service.DeleteUserAsync("user-2", currentUserId: "admin-1");

            Assert.That(result, Is.False);
            _userManagerMock.Verify(m => m.DeleteAsync(It.IsAny<IdentityUser>()), Times.Never);
        }

        [Test]
        public async Task DeleteUserAsync_ValidRequest_DeletesUserAndReturnsTrue()
        {
            var targetUser = new IdentityUser { Id = "user-2", Email = "user@test.com" };

            _userManagerMock
                .Setup(m => m.FindByIdAsync("user-2"))
                .ReturnsAsync(targetUser);

            _submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<PromotionsCRM.Data.Models.Submission>().BuildMock());

            _userManagerMock
                .Setup(m => m.DeleteAsync(targetUser))
                .ReturnsAsync(IdentityResult.Success);

            var service = CreateService();

            bool result = await service.DeleteUserAsync("user-2", currentUserId: "admin-1");

            Assert.That(result, Is.True);
        }
        private UserManagementService CreateService()
        {
            return new UserManagementService(
                _userManagerMock.Object,
                _roleManagerMock.Object,
                _submissionRepositoryMock.Object);
        }
    }
}
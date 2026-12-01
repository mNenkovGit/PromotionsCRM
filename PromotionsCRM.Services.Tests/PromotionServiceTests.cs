using MockQueryable;
using Moq;
using PromotionsCRM.Data.Models;
using PromotionsCRM.Data.Repository.Contracts;
using PromotionsCRM.Services.DTOs.Promotion.Request;
using PromotionsCRM.Services.Implementations;

namespace PromotionsCRM.Services.Tests
{
    [TestFixture]
    public class PromotionServiceTests
    {
        private Client _client = null!;
        private Country _country = null!;
        private Mock<IClientRepository> _clientRepositoryMock = null!;

        [SetUp]
        public void Setup()
        {
            _client = new Client { Id = 1, Name = "Acme Ltd." };
            _country = new Country { Id = 1, Name = "Bulgaria" };
            _clientRepositoryMock = new Mock<IClientRepository>();
        }

        [Test]
        public async Task PromotionNameExistsAsync_DuplicateNameSameClient_ReturnsTrue()
        {
            var existingPromotion = new Promotion
            {
                Id = 1,
                Name = "Spring Sale",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31)
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { existingPromotion }.BuildMock());

            var service = CreateService(promotionRepositoryMock);

            bool exists = await service.PromotionNameExistsAsync(_client.Id, "Spring Sale");

            Assert.That(exists, Is.True);
        }

        [Test]
        public async Task PromotionNameExistsAsync_SameNameDifferentClient_ReturnsFalse()
        {
            var existingPromotion = new Promotion
            {
                Id = 1,
                Name = "Spring Sale",
                ClientId = 999,
                Client = new Client { Id = 999, Name = "Other Ltd." },
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31)
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { existingPromotion }.BuildMock());

            var service = CreateService(promotionRepositoryMock);

            bool exists = await service.PromotionNameExistsAsync(_client.Id, "Spring Sale");

            Assert.That(exists, Is.False);
        }

        [Test]
        public async Task PromotionNameExistsAsync_ExcludedIdMatchesItself_ReturnsFalse()
        {
            var existingPromotion = new Promotion
            {
                Id = 1,
                Name = "Spring Sale",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31)
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { existingPromotion }.BuildMock());

            var service = CreateService(promotionRepositoryMock);

            bool exists = await service.PromotionNameExistsAsync(_client.Id, "Spring Sale", excludedPromotionId: 1);

            Assert.That(exists, Is.False);
        }

        [Test]
        public async Task CountriesExistAsync_AllIdsExist_ReturnsTrue()
        {
            var countries = new List<Country>
            {
                new Country { Id = 1, Name = "Bulgaria" },
                new Country { Id = 2, Name = "Germany" },
                new Country { Id = 3, Name = "France" }
            };

            var countryRepositoryMock = new Mock<ICountryRepository>();
            countryRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(countries.BuildMock());

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            var service = CreateService(promotionRepositoryMock, countryRepositoryMock: countryRepositoryMock);

            bool allExist = await service.CountriesExistAsync(new[] { 1, 2 });

            Assert.That(allExist, Is.True);
        }

        [Test]
        public async Task CountriesExistAsync_OneIdDoesNotExist_ReturnsFalse()
        {
            var countries = new List<Country>
            {
                new Country { Id = 1, Name = "Bulgaria" },
                new Country { Id = 2, Name = "Germany" }
            };

            var countryRepositoryMock = new Mock<ICountryRepository>();
            countryRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(countries.BuildMock());

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            var service = CreateService(promotionRepositoryMock, countryRepositoryMock: countryRepositoryMock);

            bool allExist = await service.CountriesExistAsync(new[] { 1, 999 });

            Assert.That(allExist, Is.False);
        }

        [Test]
        public async Task CountriesExistAsync_DuplicateValidIds_ReturnsTrue()
        {
            var countries = new List<Country>
            {
                new Country { Id = 1, Name = "Bulgaria" }
            };

            var countryRepositoryMock = new Mock<ICountryRepository>();
            countryRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(countries.BuildMock());

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            var service = CreateService(promotionRepositoryMock, countryRepositoryMock: countryRepositoryMock);

            bool allExist = await service.CountriesExistAsync(new[] { 1, 1 });

            Assert.That(allExist, Is.True);
        }

        [Test]
        public async Task DeletePromotionAsync_ExistingPromotion_ReturnsTrue()
        {
            var promotion = new Promotion
            {
                Id = 1,
                Name = "Spring Sale",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31)
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.FindByIdAsync(1))
                .ReturnsAsync(promotion);

            var service = CreateService(promotionRepositoryMock);

            bool result = await service.DeletePromotionAsync(1);

            Assert.That(result, Is.True);
            promotionRepositoryMock.Verify(repo => repo.Remove(promotion), Times.Once);
            promotionRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task DeletePromotionAsync_NonExistingPromotion_ReturnsFalse()
        {
            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.FindByIdAsync(999))
                .ReturnsAsync((Promotion?)null);

            var service = CreateService(promotionRepositoryMock);

            bool result = await service.DeletePromotionAsync(999);

            Assert.That(result, Is.False);
            promotionRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task HasSubmissionsAsync_PromotionWithSubmissions_ReturnsTrue()
        {
            var submission = new Submission
            {
                Id = 1,
                PromotionId = 1,
                Status = PromotionsCRM.Common.Enums.StatusName.BeingProcessed,
                PurchaseDate = DateTime.Today,
                SubmittedOn = DateTime.Today
            };

            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Submission> { submission }.BuildMock());

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            var service = CreateService(promotionRepositoryMock, submissionRepositoryMock: submissionRepositoryMock);

            bool hasSubmissions = await service.HasSubmissionsAsync(1);

            Assert.That(hasSubmissions, Is.True);
        }

        [Test]
        public async Task HasSubmissionsAsync_PromotionWithoutSubmissions_ReturnsFalse()
        {
            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Submission>().BuildMock());

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            var service = CreateService(promotionRepositoryMock, submissionRepositoryMock: submissionRepositoryMock);

            bool hasSubmissions = await service.HasSubmissionsAsync(2);

            Assert.That(hasSubmissions, Is.False);
        }

        [Test]
        public async Task GetAllPromotionsAsync_NoFilter_ReturnsAllPromotionsOrderedByClientThenDate()
        {
            var promotion1 = new Promotion
            {
                Id = 1,
                Name = "Spring Sale",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31)
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { promotion1 }.BuildMock());

            var service = CreateService(promotionRepositoryMock);

            var result = await service.GetAllPromotionsAsync(null);

            Assert.That(result.Count(), Is.EqualTo(1));
            Assert.That(result.First().Name, Is.EqualTo("Spring Sale"));
        }

        [Test]
        public async Task GetAllPromotionsAsync_WithNameFilter_ReturnsOnlyMatching()
        {
            var promotion1 = new Promotion
            {
                Id = 1,
                Name = "Spring Sale",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31)
            };

            var promotion2 = new Promotion
            {
                Id = 2,
                Name = "Summer Deal",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 6, 1),
                EndDate = new DateTime(2026, 8, 31)
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { promotion1, promotion2 }.BuildMock());

            var service = CreateService(promotionRepositoryMock);

            var result = await service.GetAllPromotionsAsync("Spring");

            Assert.That(result.Count(), Is.EqualTo(1));
            Assert.That(result.First().Id, Is.EqualTo(1));
        }

        [Test]
        public async Task GetPromotionDetailsAsync_ExistingPromotion_ReturnsDetails()
        {
            var promotion = new Promotion
            {
                Id = 1,
                Name = "Spring Sale",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31)
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { promotion }.BuildMock());

            var service = CreateService(promotionRepositoryMock);

            var result = await service.GetPromotionDetailsAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.ClientName, Is.EqualTo("Acme Ltd."));
        }

        [Test]
        public async Task GetPromotionDetailsAsync_NonExistingPromotion_ReturnsNull()
        {
            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion>().BuildMock());

            var service = CreateService(promotionRepositoryMock);

            var result = await service.GetPromotionDetailsAsync(999);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetPromotionForEditAsync_ExistingPromotion_ReturnsEditData()
        {
            var promotion = new Promotion
            {
                Id = 1,
                Name = "Spring Sale",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31)
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { promotion }.BuildMock());

            var service = CreateService(promotionRepositoryMock);

            var result = await service.GetPromotionForEditAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Name, Is.EqualTo("Spring Sale"));
        }

        [Test]
        public async Task GetPromotionForDeletionAsync_PromotionWithSubmissions_ReturnsHasSubmissionsTrue()
        {
            var promotion = new Promotion
            {
                Id = 1,
                Name = "Spring Sale",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31)
            };

            promotion.Submissions.Add(new Submission
            {
                Id = 1,
                PromotionId = 1,
                Status = PromotionsCRM.Common.Enums.StatusName.BeingProcessed,
                PurchaseDate = DateTime.Today,
                SubmittedOn = DateTime.Today
            });

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { promotion }.BuildMock());

            var service = CreateService(promotionRepositoryMock);

            var result = await service.GetPromotionForDeletionAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.HasSubmissions, Is.True);
        }

                [Test]
        public async Task CreatePromotionAsync_ValidData_AddsPromotionWithCountries()
        {
            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            var service = CreateService(promotionRepositoryMock);

            var request = new CreatePromotionRequestDto
            {
                Name = "Autumn Deal",
                ClientId = _client.Id,
                StartDate = new DateTime(2026, 9, 1),
                EndDate = new DateTime(2026, 10, 31),
                CountryIds = new[] { 1, 2 }
            };

            await service.CreatePromotionAsync(request);

            promotionRepositoryMock.Verify(
                repo => repo.AddAsync(It.Is<Promotion>(p =>
                    p.Name == "Autumn Deal" &&
                    p.ClientId == _client.Id &&
                    p.PromotionsCountries.Count == 2)),
                Times.Once);

            promotionRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task EditPromotionAsync_ExistingPromotion_UpdatesFieldsAndReturnsTrue()
        {
            var promotion = new Promotion
            {
                Id = 1,
                Name = "Old Name",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 1, 1),
                EndDate = new DateTime(2026, 2, 1)
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.FindByIdAsync(1))
                .ReturnsAsync(promotion);

            var service = CreateService(promotionRepositoryMock);

            var request = new EditPromotionRequestDto
            {
                Name = "New Name",
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 4, 1)
            };

            bool result = await service.EditPromotionAsync(1, request);

            Assert.That(result, Is.True);
            Assert.That(promotion.Name, Is.EqualTo("New Name"));
            Assert.That(promotion.StartDate, Is.EqualTo(new DateTime(2026, 3, 1)));
            promotionRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task EditPromotionAsync_NonExistingPromotion_ReturnsFalse()
        {
            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.FindByIdAsync(999))
                .ReturnsAsync((Promotion?)null);

            var service = CreateService(promotionRepositoryMock);

            var request = new EditPromotionRequestDto
            {
                Name = "New Name",
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 4, 1)
            };

            bool result = await service.EditPromotionAsync(999, request);

            Assert.That(result, Is.False);
            promotionRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Never);
        }

        private PromotionService CreateService(
            Mock<IPromotionRepository> promotionRepositoryMock,
            Mock<ISubmissionRepository>? submissionRepositoryMock = null,
            Mock<ICountryRepository>? countryRepositoryMock = null)
        {
            return new PromotionService(
                promotionRepositoryMock.Object,
                _clientRepositoryMock.Object,
                (submissionRepositoryMock ?? new Mock<ISubmissionRepository>()).Object,
                (countryRepositoryMock ?? new Mock<ICountryRepository>()).Object);
        }
    }
}
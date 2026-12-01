using MockQueryable;
using Moq;
using PromotionsCRM.Common.Enums;
using PromotionsCRM.Data.Models;
using PromotionsCRM.Data.Repository.Contracts;
using PromotionsCRM.Services.DTOs.Campaign.Request;
using PromotionsCRM.Services.Implementations;

namespace PromotionsCRM.Services.Tests
{
    [TestFixture]
    public class CampaignServiceTests
    {
        [Test]
        public async Task RegisterAsync_ExistingCustomer_CreatesNewSubmissionWithoutDuplicatingCustomer()
        {
            var existingCustomer = new Customer
            {
                Id = 1,
                FirstName = "Ivan",
                LastName = "Petrov",
                Email = "ivan.petrov@example.com",
                PhoneNumber = "359888123456",
                CountryId = 1,
                RegisteredOn = new DateTime(2026, 1, 1)
            };

            var customerRepositoryMock = new Mock<ICustomerRepository>();
            customerRepositoryMock
                .Setup(repo => repo.All())
                .Returns(new List<Customer> { existingCustomer }.BuildMock());

            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            var promotionRepositoryMock = new Mock<IPromotionRepository>();

            var service = new CampaignService(
                promotionRepositoryMock.Object,
                submissionRepositoryMock.Object,
                customerRepositoryMock.Object);

            var request = new CampaignRegistrationRequestDto
            {
                PromotionId = 1,
                ProductId = 1,
                CountryId = 1,
                FirstName = "Ivan",
                LastName = "Petrov",
                Email = "ivan.petrov@example.com",
                PhoneNumber = "359888123456",
                PurchaseDate = new DateTime(2026, 3, 10)
            };

            await service.RegisterAsync(request);

            customerRepositoryMock.Verify(
                repo => repo.AddAsync(It.IsAny<Customer>()),
                Times.Never);

            submissionRepositoryMock.Verify(
                repo => repo.AddAsync(It.Is<Submission>(s =>
                    s.Customer !=null &&
                    s.Customer.Id == existingCustomer.Id &&
                    s.PromotionId == request.PromotionId &&
                    s.ProductId == request.ProductId)),
                Times.Once);

            submissionRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task RegisterAsync_NewCustomer_CreatesCustomerAndSubmission()
        {
            var customerRepositoryMock = new Mock<ICustomerRepository>();
            customerRepositoryMock
                .Setup(repo => repo.All())
                .Returns(new List<Customer>().BuildMock()); 

            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            var promotionRepositoryMock = new Mock<IPromotionRepository>();

            var service = new CampaignService(
                promotionRepositoryMock.Object,
                submissionRepositoryMock.Object,
                customerRepositoryMock.Object);

            var request = new CampaignRegistrationRequestDto
            {
                PromotionId = 1,
                ProductId = 1,
                CountryId = 1,
                FirstName = "Maria",
                LastName = "Georgieva",
                Email = "maria.g@example.com",
                PhoneNumber = "359888999888",
                PurchaseDate = new DateTime(2026, 3, 10)
            };

            await service.RegisterAsync(request);

            customerRepositoryMock.Verify(repo => repo.AddAsync(It.IsAny<Customer>()), Times.Once);
            submissionRepositoryMock.Verify(repo => repo.AddAsync(It.IsAny<Submission>()), Times.Once);
            submissionRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Once);
        }

          [Test]
        public async Task SubmissionExistsAsync_MatchingSubmission_ReturnsTrue()
        {
            var customer = new Customer
            {
                Id = 1,
                FirstName = "Ivan",
                LastName = "Petrov",
                Email = "ivan.petrov@example.com",
                PhoneNumber = "359888123456",
                CountryId = 1,
                RegisteredOn = new DateTime(2026, 1, 1)
            };

            var existingSubmission = new Submission
            {
                Id = 1,
                Customer = customer,
                CustomerId = customer.Id,
                PromotionId = 5,
                ProductId = 10,
                Status = StatusName.BeingProcessed,
                PurchaseDate = new DateTime(2026, 3, 1),
                SubmittedOn = new DateTime(2026, 3, 1)
            };

            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Submission> { existingSubmission }.BuildMock());

            var service = new CampaignService(
                new Mock<IPromotionRepository>().Object,
                submissionRepositoryMock.Object,
                new Mock<ICustomerRepository>().Object);

            bool exists = await service.SubmissionExistsAsync("ivan.petrov@example.com", 5, 10);

            Assert.That(exists, Is.True);
        }

        [Test]
        public async Task SubmissionExistsAsync_NoMatchingSubmission_ReturnsFalse()
        {
            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Submission>().BuildMock());

            var service = new CampaignService(
                new Mock<IPromotionRepository>().Object,
                submissionRepositoryMock.Object,
                new Mock<ICustomerRepository>().Object);

            bool exists = await service.SubmissionExistsAsync("ivan.petrov@example.com", 5, 10);

            Assert.That(exists, Is.False);
        }
        [Test]
        public async Task SubmissionExistsAsync_SameEmailAndProductDifferentPromotion_ReturnsFalse()
        {
            var customer = new Customer
            {
                Id = 1,
                FirstName = "Ivan",
                LastName = "Petrov",
                Email = "ivan.petrov@example.com",
                PhoneNumber = "359888123456",
                CountryId = 1,
                RegisteredOn = new DateTime(2026, 1, 1)
            };

            var existingSubmission = new Submission
            {
                Id = 1,
                Customer = customer,
                CustomerId = customer.Id,
                PromotionId = 999,
                ProductId = 10,
                Status = StatusName.BeingProcessed,
                PurchaseDate = new DateTime(2026, 3, 1),
                SubmittedOn = new DateTime(2026, 3, 1)
            };

            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Submission> { existingSubmission }.BuildMock());

            var service = new CampaignService(
                new Mock<IPromotionRepository>().Object,
                submissionRepositoryMock.Object,
                new Mock<ICustomerRepository>().Object);

            bool exists = await service.SubmissionExistsAsync("ivan.petrov@example.com", 5, 10);

            Assert.That(exists, Is.False);
        }

        [Test]
        public async Task GetActiveCampaignsAsync_ReturnsOnlyPromotionsWithinDateRange()
        {
            var client = new Client { Id = 1, Name = "Acme Ltd." };
            var today = DateTime.Today;

            var activePromotion = new Promotion
            {
                Id = 1,
                Name = "Active Promo",
                StartDate = today.AddDays(-5),
                EndDate = today.AddDays(5),
                ClientId = client.Id,
                Client = client
            };

            var pastPromotion = new Promotion
            {
                Id = 2,
                Name = "Past Promo",
                StartDate = today.AddDays(-30),
                EndDate = today.AddDays(-10),
                ClientId = client.Id,
                Client = client
            };

            var futurePromotion = new Promotion
            {
                Id = 3,
                Name = "Future Promo",
                StartDate = today.AddDays(10),
                EndDate = today.AddDays(20),
                ClientId = client.Id,
                Client = client
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { activePromotion, pastPromotion, futurePromotion }.BuildMock());

            var service = new CampaignService(
                promotionRepositoryMock.Object,
                new Mock<ISubmissionRepository>().Object,
                new Mock<ICustomerRepository>().Object);

            var result = await service.GetActiveCampaignsAsync(null);

            Assert.That(result.Count(), Is.EqualTo(1));
            Assert.That(result.First().Id, Is.EqualTo(1));
        }

        [Test]
        public async Task GetActiveCampaignDetailsAsync_ActivePromotion_ReturnsDetails()
        {
            var client = new Client { Id = 1, Name = "Acme Ltd." };
            var today = DateTime.Today;

            var activePromotion = new Promotion
            {
                Id = 1,
                Name = "Active Promo",
                StartDate = today.AddDays(-5),
                EndDate = today.AddDays(5),
                ClientId = client.Id,
                Client = client
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { activePromotion }.BuildMock());

            var service = new CampaignService(
                promotionRepositoryMock.Object,
                new Mock<ISubmissionRepository>().Object,
                new Mock<ICustomerRepository>().Object);

            var result = await service.GetActiveCampaignDetailsAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Name, Is.EqualTo("Active Promo"));
            Assert.That(result.ClientName, Is.EqualTo("Acme Ltd."));
        }

        [Test]
        public async Task GetActiveCampaignDetailsAsync_NonExistingPromotion_ReturnsNull()
        {
            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion>().BuildMock());

            var service = new CampaignService(
                promotionRepositoryMock.Object,
                new Mock<ISubmissionRepository>().Object,
                new Mock<ICustomerRepository>().Object);

            var result = await service.GetActiveCampaignDetailsAsync(999);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetActiveCampaignDetailsAsync_PastPromotion_ReturnsNull()
        {
            var client = new Client { Id = 1, Name = "Acme Ltd." };
            var today = DateTime.Today;

            var pastPromotion = new Promotion
            {
                Id = 2,
                Name = "Past Promo",
                StartDate = today.AddDays(-30),
                EndDate = today.AddDays(-10),
                ClientId = client.Id,
                Client = client
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { pastPromotion }.BuildMock());

            var service = new CampaignService(
                promotionRepositoryMock.Object,
                new Mock<ISubmissionRepository>().Object,
                new Mock<ICustomerRepository>().Object);

            var result = await service.GetActiveCampaignDetailsAsync(2);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetRegistrationFormDataAsync_ActivePromotion_ReturnsFormData()
        {
            var client = new Client { Id = 1, Name = "Acme Ltd." };
            var country = new Country { Id = 1, Name = "Bulgaria" };
            var today = DateTime.Today;

            var activePromotion = new Promotion
            {
                Id = 1,
                Name = "Active Promo",
                StartDate = today.AddDays(-5),
                EndDate = today.AddDays(5),
                ClientId = client.Id,
                Client = client
            };

            var product = new Product { Id = 1, Name = "Smartphone X", PromotionId = activePromotion.Id, Promotion = activePromotion };
            var promotionCountry = new PromotionCountry { PromotionId = activePromotion.Id, CountryId = country.Id, Country = country, Promotion = activePromotion };

            activePromotion.Products.Add(product);
            activePromotion.PromotionsCountries.Add(promotionCountry);

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { activePromotion }.BuildMock());

            var service = new CampaignService(
                promotionRepositoryMock.Object,
                new Mock<ISubmissionRepository>().Object,
                new Mock<ICustomerRepository>().Object);

            var result = await service.GetRegistrationFormDataAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.PromotionName, Is.EqualTo("Active Promo"));
            Assert.That(result.Products.Count(), Is.EqualTo(1));
            Assert.That(result.Countries.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task GetRegistrationFormDataAsync_PastPromotion_ReturnsNull()
        {
            var client = new Client { Id = 1, Name = "Acme Ltd." };
            var today = DateTime.Today;

            var pastPromotion = new Promotion
            {
                Id = 2,
                Name = "Past Promo",
                StartDate = today.AddDays(-30),
                EndDate = today.AddDays(-10),
                ClientId = client.Id,
                Client = client
            };

            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { pastPromotion }.BuildMock());

            var service = new CampaignService(
                promotionRepositoryMock.Object,
                new Mock<ISubmissionRepository>().Object,
                new Mock<ICustomerRepository>().Object);

            var result = await service.GetRegistrationFormDataAsync(2);

            Assert.That(result, Is.Null);
        }
    }
}

using Microsoft.AspNetCore.Identity;
using MockQueryable;
using Moq;
using PromotionsCRM.Common.Enums;
using PromotionsCRM.Data.Models;
using PromotionsCRM.Data.Repository.Contracts;
using PromotionsCRM.Services.DTOs.Submission.Request;
using PromotionsCRM.Services.Implementations;

namespace PromotionsCRM.Services.Tests
{
    [TestFixture]
    public class SubmissionServiceTests
    {
        private Country _country = null!;
        private Client _client = null!;
        private Customer _customer = null!;
        private Customer _customer2 = null!;
        private Promotion _promotion = null!;
        private Promotion _secondPromotion = null!;
        private Product _product = null!;
        private Product _secondProduct = null!;
        private Mock<IPromotionRepository> _promotionRepositoryMock = null!;

        [SetUp]
        public void Setup()
        {
            _country = new Country { Id = 1, Name = "Bulgaria" };
            _client = new Client { Id = 1, Name = "Acme Ltd." };

            _customer = new Customer
            {
                Id = 1,
                FirstName = "Ivan",
                LastName = "Petrov",
                Email = "ivan.petrov@example.com",
                PhoneNumber = "359888123456",
                CountryId = _country.Id,
                Country = _country,
                RegisteredOn = new DateTime(2026, 2, 10)
            };
            _customer2 = new Customer
        {
            Id = 2,
            FirstName = "Maria",
            LastName = "Georgieva",
            Email = "maria.g@example.com",
            PhoneNumber = "359888999888",
            CountryId = _country.Id,
            Country = _country,
            RegisteredOn = new DateTime(2026, 2, 1)
        };

            _promotion = new Promotion
            {
                Id = 1,
                Name = "Spring Cashback 2026",
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31),
                ClientId = _client.Id,
                Client = _client
            };

            _secondPromotion = new Promotion
            {
                Id = 2,
                Name = "Summer Bonus 2026",
                StartDate = new DateTime(2026, 6, 1),
                EndDate = new DateTime(2026, 8, 31),
                ClientId = _client.Id,
                Client = _client
            };

            _product = new Product
            {
                Id = 1,
                Name = "Smartphone X",
                PromotionId = _promotion.Id,
                Promotion = _promotion
            };

            _secondProduct = new Product
            {
                Id = 2,
                Name = "Smartwatch Y",
                PromotionId = _secondPromotion.Id,
                Promotion = _secondPromotion
            };

            _promotionRepositoryMock = new Mock<IPromotionRepository>();
        }

        private Submission CreateSubmission(
            int id,
            StatusName status = StatusName.BeingProcessed,
            Promotion? promotion = null,
            Product? product = null,
            Customer? customer = null,
            DateTime? submittedOn = null,
            DateTime? processedOn = null)
        {
            promotion ??= _promotion;
            product ??= _product;
            customer ??= _customer;

            return new Submission
            {
                Id = id,
                CustomerId = customer.Id,
                Customer = customer,
                PromotionId = promotion.Id,
                Promotion = promotion,
                ProductId = product.Id,
                Product = product,
                Status = status,
                PurchaseDate = new DateTime(2026, 2, 9),
                SubmittedOn = submittedOn ?? new DateTime(2026, 2, 10),
                ProcessedOn = processedOn
            };
        }

        private SubmissionService CreateService(params Submission[] submissions)
        {
            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(submissions.ToList().BuildMock());

            return new SubmissionService(submissionRepositoryMock.Object, _promotionRepositoryMock.Object);
        }

        [Test]
        public async Task GetAllSubmissionsAsync_WithoutFilters_ReturnsAllSubmissionsOrderedByStatus()
        {
            var beingProcessed = CreateSubmission(1, StatusName.BeingProcessed);
            var valid = CreateSubmission(2, StatusName.Valid, processedOn: new DateTime(2026, 2, 14));

            var service = CreateService(beingProcessed, valid);

            var filter = new SubmissionFilterRequestDto { PageNumber = 1 };

            var result = await service.GetAllSubmissionsAsync(filter);

            var firstItem = result.Items.First();

            Assert.That(result.TotalCount, Is.EqualTo(2));
            Assert.That(result.Items.Count(), Is.EqualTo(2));
            Assert.That(firstItem.Id, Is.EqualTo(1));
            Assert.That(firstItem.Status, Is.EqualTo(StatusName.BeingProcessed));
        }

        [Test]
        public async Task GetAllSubmissionsAsync_FilterByStatus_ReturnsOnlyMatchingSubmission()
        {
            var beingProcessed = CreateSubmission(1, StatusName.BeingProcessed);
            var valid = CreateSubmission(2, StatusName.Valid, processedOn: new DateTime(2026, 2, 14));

            var service = CreateService(beingProcessed, valid);

            var filter = new SubmissionFilterRequestDto { PageNumber = 1, Status = StatusName.Valid };

            var result = await service.GetAllSubmissionsAsync(filter);

            Assert.That(result.TotalCount, Is.EqualTo(1));
            Assert.That(result.Items.First().Id, Is.EqualTo(2));
        }

        [Test]
        public async Task GetAllSubmissionsAsync_FilterByPromotionId_ReturnsOnlyMatchingSubmissions()
        {
            var first = CreateSubmission(1, promotion: _promotion, product: _product);
            var second = CreateSubmission(2, promotion: _promotion, product: _product);
            var third = CreateSubmission(3, promotion: _secondPromotion, product: _secondProduct);

            var service = CreateService(first, second, third);

            var filter = new SubmissionFilterRequestDto { PageNumber = 1, PromotionId = _promotion.Id };

            var result = await service.GetAllSubmissionsAsync(filter);

            Assert.That(result.TotalCount, Is.EqualTo(2));
            Assert.That(result.Items.Select(i => i.Id), Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public async Task GetAllSubmissionsAsync_SecondPage_ReturnsRemainingSubmissions()
        {
            var submissions = Enumerable.Range(1, 15)
                .Select(id => CreateSubmission(id, submittedOn: new DateTime(2026, 2, 1).AddDays(id)))
                .ToArray();

            var service = CreateService(submissions);

            var filter = new SubmissionFilterRequestDto { PageNumber = 2 };

            var result = await service.GetAllSubmissionsAsync(filter);

            Assert.That(result.TotalCount, Is.EqualTo(15));
            Assert.That(result.Items.Count(), Is.EqualTo(5)); 
            Assert.That(result.Items.Select(i => i.Id), Is.EquivalentTo(Enumerable.Range(11, 5)));
        }

        [Test]
        public async Task GetAllSubmissionsAsync_PageBeyondLastPage_ReturnsEmptyResult()
        {
            var submissions = Enumerable.Range(1, 3)
                .Select(id => CreateSubmission(id))
                .ToArray();

            var service = CreateService(submissions);

            var filter = new SubmissionFilterRequestDto { PageNumber = 99 };

            var result = await service.GetAllSubmissionsAsync(filter);

            Assert.That(result.TotalCount, Is.EqualTo(3));
            Assert.That(result.Items, Is.Empty);
        }

        [Test]
        public async Task GetAllSubmissionsAsync_SearchByEmail_ReturnsMatchingSubmission()
        {
            var otherCustomer = new Customer
            {
                Id = 2,
                FirstName = "Maria",
                LastName = "Georgieva",
                Email = "maria.g@example.com",
                PhoneNumber = "359888999888",
                CountryId = _country.Id,
                Country = _country,
                RegisteredOn = new DateTime(2026, 2, 1)
            };

            var first = CreateSubmission(1, customer: _customer);
            var second = CreateSubmission(2, customer: otherCustomer);

            var service = CreateService(first, second);

            var filter = new SubmissionFilterRequestDto { PageNumber = 1, Search = "maria.g" };

            var result = await service.GetAllSubmissionsAsync(filter);

            Assert.That(result.TotalCount, Is.EqualTo(1));
            Assert.That(result.Items.First().Id, Is.EqualTo(2));
        }

        [Test]
        public async Task GetAllSubmissionsAsync_SearchByCustomerName_ReturnsMatchingSubmission()
        {
        

            var first = CreateSubmission(1, customer: _customer);
            var second = CreateSubmission(2, customer: _customer2);

            var service = CreateService(first, second);

            var filter = new SubmissionFilterRequestDto { PageNumber = 1, Search = "Georgieva" };

            var result = await service.GetAllSubmissionsAsync(filter);

            Assert.That(result.TotalCount, Is.EqualTo(1));
            Assert.That(result.Items.First().Id, Is.EqualTo(2));
        }

        [Test]
        public async Task ChangeStatusAsync_AllowedTransition_UpdatesStatusAndProcessingInfo()
        {
            var submission = CreateSubmission(1, StatusName.BeingProcessed);

            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.FindByIdAsync(1))
                .ReturnsAsync(submission);

            var service = new SubmissionService(submissionRepositoryMock.Object, _promotionRepositoryMock.Object);

            bool result = await service.ChangeStatusAsync(1, StatusName.Valid, "staff-user-id");

            Assert.That(result, Is.True);
            Assert.That(submission.Status, Is.EqualTo(StatusName.Valid));
            Assert.That(submission.ProcessedById, Is.EqualTo("staff-user-id"));
            Assert.That(submission.ProcessedOn, Is.EqualTo(DateTime.Today));

            submissionRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task ChangeStatusAsync_DisallowedTransition_ReturnsFalseAndDoesNotChangeAnything()
        {
            var submission = CreateSubmission(1, StatusName.Valid, processedOn: new DateTime(2026, 2, 14));

            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.FindByIdAsync(1))
                .ReturnsAsync(submission);

            var service = new SubmissionService(submissionRepositoryMock.Object, _promotionRepositoryMock.Object);

            bool result = await service.ChangeStatusAsync(1, StatusName.BeingProcessed, "staff-user-id");

            Assert.That(result, Is.False);
            Assert.That(submission.Status, Is.EqualTo(StatusName.Valid));       
            Assert.That(submission.ProcessedById, Is.Null);                      

            submissionRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task ChangeStatusAsync_SubmissionNotFound_ReturnsFalse()
        {
            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.FindByIdAsync(999))
                .ReturnsAsync((Submission?)null);

            var service = new SubmissionService(submissionRepositoryMock.Object, _promotionRepositoryMock.Object);

            bool result = await service.ChangeStatusAsync(999, StatusName.Valid, "staff-user-id");

            Assert.That(result, Is.False);
            submissionRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task GetSubmissionDetailsAsync_ExistingSubmission_ReturnsDetailsWithAllowedStatuses()
        {
            var submission = CreateSubmission(1, StatusName.BeingProcessed);

            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Submission> { submission }.BuildMock());

            var service = new SubmissionService(submissionRepositoryMock.Object, _promotionRepositoryMock.Object);

            var result = await service.GetSubmissionDetailsAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.CustomerName, Is.EqualTo("Ivan Petrov"));
            Assert.That(result.PromotionName, Is.EqualTo(_promotion.Name));
            Assert.That(result.ProcessedByEmail, Is.Null);
            Assert.That(result.AllowedNextStatuses, Is.EquivalentTo(new[]
            {
                StatusName.MissingInfo,
                StatusName.Valid,
                StatusName.Invalid,
                StatusName.Cancelled
            }));
        }

        [Test]
        public async Task GetSubmissionDetailsAsync_SubmissionNotFound_ReturnsNull()
        {
            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Submission>().BuildMock());

            var service = new SubmissionService(submissionRepositoryMock.Object, _promotionRepositoryMock.Object);

            var result = await service.GetSubmissionDetailsAsync(999);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetSubmissionDetailsAsync_ProcessedSubmission_ReturnsProcessedByEmail()
        {
            var staffUser = new IdentityUser { Id = "staff-1", Email = "staff@promotionscrm.com" };

            var submission = CreateSubmission(1, StatusName.Valid, processedOn: new DateTime(2026, 2, 14));
            submission.ProcessedById = staffUser.Id;
            submission.ProcessedBy = staffUser;

            var submissionRepositoryMock = new Mock<ISubmissionRepository>();
            submissionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Submission> { submission }.BuildMock());

            var service = new SubmissionService(submissionRepositoryMock.Object, _promotionRepositoryMock.Object);

            var result = await service.GetSubmissionDetailsAsync(1);

            Assert.That(result!.ProcessedByEmail, Is.EqualTo("staff@promotionscrm.com"));
            Assert.That(result.AllowedNextStatuses, Is.Empty);   // Valid е краен статус
}
    }
}
using MockQueryable;
using Moq;
using PromotionsCRM.Data.Models;
using PromotionsCRM.Data.Repository.Contracts;
using PromotionsCRM.Services.DTOs.Product.Request;
using PromotionsCRM.Services.Implementations;

namespace PromotionsCRM.Services.Tests
{
    [TestFixture]
    public class ProductServiceTests
    {
        private Client _client = null!;
        private Promotion _promotion = null!;

        [SetUp]
        public void Setup()
        {
            _client = new Client { Id = 1, Name = "Acme Ltd." };

            _promotion = new Promotion
            {
                Id = 1,
                Name = "Spring Sale",
                ClientId = _client.Id,
                Client = _client,
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 5, 31)
            };
        }

        private ProductService CreateService(
            Mock<IProductRepository> productRepositoryMock,
            Mock<IPromotionRepository>? promotionRepositoryMock = null)
        {
            return new ProductService(
                productRepositoryMock.Object,
                (promotionRepositoryMock ?? new Mock<IPromotionRepository>()).Object);
        }

        [Test]
        public async Task GetPromotionNameAsync_ExistingPromotion_ReturnsName()
        {
            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion> { _promotion }.BuildMock());

            var productRepositoryMock = new Mock<IProductRepository>();
            var service = CreateService(productRepositoryMock, promotionRepositoryMock);

            string? name = await service.GetPromotionNameAsync(_promotion.Id);

            Assert.That(name, Is.EqualTo("Spring Sale"));
        }

        [Test]
        public async Task GetPromotionNameAsync_NonExistingPromotion_ReturnsNull()
        {
            var promotionRepositoryMock = new Mock<IPromotionRepository>();
            promotionRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Promotion>().BuildMock());

            var productRepositoryMock = new Mock<IProductRepository>();
            var service = CreateService(productRepositoryMock, promotionRepositoryMock);

            string? name = await service.GetPromotionNameAsync(999);

            Assert.That(name, Is.Null);
        }

        [Test]
        public async Task ProductNameExistsAsync_DuplicateNameSamePromotion_ReturnsTrue()
        {
            var existingProduct = new Product
            {
                Id = 1,
                Name = "Smartphone X",
                PromotionId = _promotion.Id,
                Promotion = _promotion
            };

            var productRepositoryMock = new Mock<IProductRepository>();
            productRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Product> { existingProduct }.BuildMock());

            var service = CreateService(productRepositoryMock);

            bool exists = await service.ProductNameExistsAsync(_promotion.Id, "Smartphone X");

            Assert.That(exists, Is.True);
        }

        [Test]
        public async Task ProductNameExistsAsync_SameNameDifferentPromotion_ReturnsFalse()
        {
            var existingProduct = new Product
            {
                Id = 1,
                Name = "Smartphone X",
                PromotionId = 999,
                Promotion = new Promotion
                {
                    Id = 999,
                    Name = "Other Promo",
                    ClientId = _client.Id,
                    Client = _client,
                    StartDate = new DateTime(2026, 1, 1),
                    EndDate = new DateTime(2026, 2, 1)
                }
            };

            var productRepositoryMock = new Mock<IProductRepository>();
            productRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Product> { existingProduct }.BuildMock());

            var service = CreateService(productRepositoryMock);

            bool exists = await service.ProductNameExistsAsync(_promotion.Id, "Smartphone X");

            Assert.That(exists, Is.False);
        }

        [Test]
        public async Task ProductNameExistsAsync_NoMatchingName_ReturnsFalse()
        {
            var existingProduct = new Product
            {
                Id = 1,
                Name = "Smartphone X",
                PromotionId = _promotion.Id,
                Promotion = _promotion
            };

            var productRepositoryMock = new Mock<IProductRepository>();
            productRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Product> { existingProduct }.BuildMock());

            var service = CreateService(productRepositoryMock);

            bool exists = await service.ProductNameExistsAsync(_promotion.Id, "Laptop Y");

            Assert.That(exists, Is.False);
        }

        [Test]
        public async Task CreateProductAsync_ValidData_AddsProduct()
        {
            var productRepositoryMock = new Mock<IProductRepository>();
            var service = CreateService(productRepositoryMock);

            var request = new CreateProductRequestDto
            {
                Name = "Smartwatch Z",
                PromotionId = _promotion.Id
            };

            await service.CreateProductAsync(request);

            productRepositoryMock.Verify(
                repo => repo.AddAsync(It.Is<Product>(p =>
                    p.Name == "Smartwatch Z" &&
                    p.PromotionId == _promotion.Id)),
                Times.Once);

            productRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Once);
        }
    }
}
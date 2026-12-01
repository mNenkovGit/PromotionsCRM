using MockQueryable;
using Moq;
using PromotionsCRM.Data.Models;
using PromotionsCRM.Data.Repository.Contracts;
using PromotionsCRM.Services.DTOs.Client.Request;
using PromotionsCRM.Services.Implementations;

namespace PromotionsCRM.Services.Tests
{
    [TestFixture]
    public class ClientServiceTests
    {
        private Country _country = null!;

        [SetUp]
        public void Setup()
        {
            _country = new Country { Id = 1, Name = "Bulgaria" };
        }

        [Test]
        public async Task ClientNameExistsAsync_DuplicateName_ReturnsTrue()
        {
            var existingClient = new Client { Id = 1, Name = "Acme Ltd.", CountryId = _country.Id, Country = _country };

            var clientRepositoryMock = new Mock<IClientRepository>();
            clientRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Client> { existingClient }.BuildMock());

            var service = CreateService(clientRepositoryMock);

            bool exists = await service.ClientNameExistsAsync("Acme Ltd.", excludedClientId: 0);

            Assert.That(exists, Is.True);
        }

        [Test]
        public async Task ClientNameExistsAsync_NoMatch_ReturnsFalse()
        {
            var existingClient = new Client { Id = 1, Name = "Acme Ltd.", CountryId = _country.Id, Country = _country };

            var clientRepositoryMock = new Mock<IClientRepository>();
            clientRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Client> { existingClient }.BuildMock());

            var service = CreateService(clientRepositoryMock);

            bool exists = await service.ClientNameExistsAsync("Other Ltd.", excludedClientId: 0);

            Assert.That(exists, Is.False);
        }

        [Test]
        public async Task ClientNameExistsAsync_ExcludedIdMatchesItself_ReturnsFalse()
        {
            var existingClient = new Client { Id = 1, Name = "Acme Ltd.", CountryId = _country.Id, Country = _country };

            var clientRepositoryMock = new Mock<IClientRepository>();
            clientRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Client> { existingClient }.BuildMock());

            var service = CreateService(clientRepositoryMock);

            bool exists = await service.ClientNameExistsAsync("Acme Ltd.", excludedClientId: 1);

            Assert.That(exists, Is.False);
        }

        [Test]
        public async Task CountryExistsAsync_ExistingCountry_ReturnsTrue()
        {
            var countryRepositoryMock = new Mock<ICountryRepository>();
            countryRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Country> { _country }.BuildMock());

            var clientRepositoryMock = new Mock<IClientRepository>();
            var service = CreateService(clientRepositoryMock, countryRepositoryMock);

            bool exists = await service.CountryExistsAsync(_country.Id);

            Assert.That(exists, Is.True);
        }

        [Test]
        public async Task CountryExistsAsync_NonExistingCountry_ReturnsFalse()
        {
            var countryRepositoryMock = new Mock<ICountryRepository>();
            countryRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Country> { _country }.BuildMock());

            var clientRepositoryMock = new Mock<IClientRepository>();
            var service = CreateService(clientRepositoryMock, countryRepositoryMock);

            bool exists = await service.CountryExistsAsync(999);

            Assert.That(exists, Is.False);
        }

        [Test]
        public async Task GetAllClientsAsync_NoFilter_ReturnsAllClients()
        {
            var client = new Client { Id = 1, Name = "Acme Ltd.", CountryId = _country.Id, Country = _country };

            var clientRepositoryMock = new Mock<IClientRepository>();
            clientRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Client> { client }.BuildMock());

            var service = CreateService(clientRepositoryMock);

            var result = await service.GetAllClientsAsync(null);

            Assert.That(result.Count(), Is.EqualTo(1));
            Assert.That(result.First().Name, Is.EqualTo("Acme Ltd."));
        }

        [Test]
        public async Task GetClientDetailsAsync_ExistingClient_ReturnsDetails()
        {
            var client = new Client { Id = 1, Name = "Acme Ltd.", CountryId = _country.Id, Country = _country };

            var clientRepositoryMock = new Mock<IClientRepository>();
            clientRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Client> { client }.BuildMock());

            var service = CreateService(clientRepositoryMock);

            var result = await service.GetClientDetailsAsync(1, null);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Name, Is.EqualTo("Acme Ltd."));
        }

        [Test]
        public async Task GetClientDetailsAsync_NonExistingClient_ReturnsNull()
        {
            var clientRepositoryMock = new Mock<IClientRepository>();
            clientRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Client>().BuildMock());

            var service = CreateService(clientRepositoryMock);

            var result = await service.GetClientDetailsAsync(999, null);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetClientForEditAsync_ExistingClient_ReturnsEditData()
        {
            var client = new Client { Id = 1, Name = "Acme Ltd.", CountryId = _country.Id, Country = _country };

            var clientRepositoryMock = new Mock<IClientRepository>();
            clientRepositoryMock
                .Setup(repo => repo.AllAsNoTracking())
                .Returns(new List<Client> { client }.BuildMock());

            var service = CreateService(clientRepositoryMock);

            var result = await service.GetClientForEditAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Name, Is.EqualTo("Acme Ltd."));
        }

        [Test]
        public async Task EditClientAsync_ExistingClient_UpdatesFieldsAndReturnsTrue()
        {
            var client = new Client { Id = 1, Name = "Old Name", CountryId = _country.Id, Country = _country };

            var clientRepositoryMock = new Mock<IClientRepository>();
            clientRepositoryMock
                .Setup(repo => repo.FindByIdAsync(1))
                .ReturnsAsync(client);

            var service = CreateService(clientRepositoryMock);

            var request = new EditClientRequestData
            {
                Name = "New Name",
                CountryId = _country.Id
            };

            bool result = await service.EditClientAsync(1, request);

            Assert.That(result, Is.True);
            Assert.That(client.Name, Is.EqualTo("New Name"));
            clientRepositoryMock.Verify(repo => repo.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task EditClientAsync_NonExistingClient_ReturnsFalse()
        {
            var clientRepositoryMock = new Mock<IClientRepository>();
            clientRepositoryMock
                .Setup(repo => repo.FindByIdAsync(999))
                .ReturnsAsync((Client?)null);

            var service = CreateService(clientRepositoryMock);

            var request = new EditClientRequestData
            {
                Name = "New Name",
                CountryId = _country.Id
            };

            bool result = await service.EditClientAsync(999, request);

            Assert.That(result, Is.False);
        }

        private ClientService CreateService(
            Mock<IClientRepository> clientRepositoryMock,
            Mock<ICountryRepository>? countryRepositoryMock = null)
        {
            return new ClientService(
                clientRepositoryMock.Object,
                (countryRepositoryMock ?? new Mock<ICountryRepository>()).Object);
        }
    }
}
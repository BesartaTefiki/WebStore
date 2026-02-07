using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using Xunit;
using WebStore.DTOs;
using WebStore.Models;
using WebStore.Repositories.Interfaces;
using WebStore.Services;
using WebStore.Search.Services;
using WebStore.Search.Models;

namespace WebStore.Tests.Services
{
    public class ProductServiceTests
    {
        private readonly Mock<IProductRepository> _productRepoMock;
        private readonly Mock<IOrderRepository> _orderRepoMock;
        private readonly Mock<IProductSearchService> _searchServiceMock;
        private readonly ProductService _service;

        public ProductServiceTests()
        {
            _productRepoMock = new Mock<IProductRepository>();
            _orderRepoMock = new Mock<IOrderRepository>();
            _searchServiceMock = new Mock<IProductSearchService>();

           
            _searchServiceMock
                .Setup(s => s.IndexAsync(It.IsAny<ProductSolrDocument>()))
                .Returns(Task.CompletedTask);

            _searchServiceMock
                .Setup(s => s.DeleteAsync(It.IsAny<int>()))
                .Returns(Task.CompletedTask);

            _service = new ProductService(
                _productRepoMock.Object,
                _orderRepoMock.Object,
                _searchServiceMock.Object
            );
        }

        [Fact]
        public async Task GetAllAsync_ReturnsAllProducts()
        {
            var products = new List<Product>
            {
                new Product { Id = 1, Name = "P1" },
                new Product { Id = 2, Name = "P2" }
            };

            _productRepoMock
                .Setup(r => r.GetAllProducts())
                .ReturnsAsync(products);

            var result = await _service.GetAllAsync();

            Assert.Equal(2, result.Count());
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsProduct_WhenExists()
        {
            var product = new Product { Id = 1, Name = "Test" };

            _productRepoMock
                .Setup(r => r.GetProductById(1))
                .ReturnsAsync(product);

            var result = await _service.GetByIdAsync(1);

            Assert.NotNull(result);
            Assert.Equal(1, result!.Id);
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
        {
            _productRepoMock
                .Setup(r => r.GetProductById(99))
                .ReturnsAsync((Product?)null);

            var result = await _service.GetByIdAsync(99);

            Assert.Null(result);
        }

        [Fact]
        public async Task CreateAsync_AddsProduct_AndIndexesInSolr()
        {
            var product = new Product { Id = 1, Name = "New" };

            var result = await _service.CreateAsync(product);

            _productRepoMock.Verify(r => r.AddProduct(product), Times.Once);
            _searchServiceMock.Verify(
                s => s.IndexAsync(It.IsAny<ProductSolrDocument>()),
                Times.Once
            );

            Assert.Same(product, result);
        }

        [Fact]
        public async Task UpdateAsync_UpdatesProduct_AndReindexes()
        {
            var product = new Product { Id = 1, Name = "Updated" };

            await _service.UpdateAsync(product);

            _productRepoMock.Verify(r => r.UpdateProduct(product), Times.Once);
            _searchServiceMock.Verify(
                s => s.IndexAsync(It.IsAny<ProductSolrDocument>()),
                Times.Once
            );
        }

        [Fact]
        public async Task DeleteAsync_DeletesProduct_AndRemovesFromSolr()
        {
            await _service.DeleteAsync(5);

            _productRepoMock.Verify(r => r.DeleteProduct(5), Times.Once);
            _searchServiceMock.Verify(s => s.DeleteAsync(5), Times.Once);
        }

        [Fact]
        public async Task SearchAsync_ForwardsParametersToRepository()
        {
            var expected = new List<Product>
            {
                new Product { Id = 10, Name = "Found" }
            };

            _productRepoMock
                .Setup(r => r.SearchAsync(
                    1, 2, 3,
                    10m, 50m,
                    4, 5,
                    true))
                .ReturnsAsync(expected);

            var result = await _service.SearchAsync(
                1, 2, 3,
                10m, 50m,
                4, 5,
                true
            );

            Assert.Single(result);
            Assert.Equal(10, result.First().Id);
        }

        [Fact]
        public async Task GetQuantityAsync_ReturnsNull_WhenProductNotFound()
        {
            _productRepoMock
                .Setup(r => r.GetProductById(1))
                .ReturnsAsync((Product?)null);

            var result = await _service.GetQuantityAsync(1);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetQuantityAsync_ComputesQuantitiesCorrectly()
        {
            var product = new Product { Id = 1, Name = "Shirt", Quantity = 100 };

            _productRepoMock
                .Setup(r => r.GetProductById(1))
                .ReturnsAsync(product);

            var orders = new List<Order>
            {
                new Order
                {
                    Status = "Confirmed",
                    Items = new List<OrderItem>
                    {
                        new OrderItem { ProductId = 1, Quantity = 10 }
                    }
                },
                new Order
                {
                    Status = "Confirmed",
                    Items = new List<OrderItem>
                    {
                        new OrderItem { ProductId = 1, Quantity = 15 }
                    }
                }
            };

            _orderRepoMock
                .Setup(r => r.GetAllWithDetailsAsync())
                .ReturnsAsync(orders);

            var dto = await _service.GetQuantityAsync(1);

            Assert.NotNull(dto);
            Assert.Equal(25, dto!.SoldQuantity);
            Assert.Equal(75, dto.CurrentQuantity);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(101)]
        public async Task ApplyDiscountAsync_Throws_WhenDiscountOutOfRange(decimal discount)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.ApplyDiscountAsync(1, discount)
            );
        }

        [Fact]
        public async Task ApplyDiscountAsync_SetsDiscount_AndReindexes()
        {
            var product = new Product { Id = 1, DiscountPercent = 0 };

            _productRepoMock
                .Setup(r => r.GetProductById(1))
                .ReturnsAsync(product);

            await _service.ApplyDiscountAsync(1, 15m);

            Assert.Equal(15m, product.DiscountPercent);
            _productRepoMock.Verify(r => r.UpdateProduct(product), Times.Once);
            _searchServiceMock.Verify(
                s => s.IndexAsync(It.IsAny<ProductSolrDocument>()),
                Times.Once
            );
        }

        [Fact]
        public async Task RemoveDiscountAsync_SetsDiscountToZero_AndReindexes()
        {
            var product = new Product { Id = 1, DiscountPercent = 30 };

            _productRepoMock
                .Setup(r => r.GetProductById(1))
                .ReturnsAsync(product);

            await _service.RemoveDiscountAsync(1);

            Assert.Equal(0, product.DiscountPercent);
            _productRepoMock.Verify(r => r.UpdateProduct(product), Times.Once);
            _searchServiceMock.Verify(
                s => s.IndexAsync(It.IsAny<ProductSolrDocument>()),
                Times.Once
            );
        }
    }
}

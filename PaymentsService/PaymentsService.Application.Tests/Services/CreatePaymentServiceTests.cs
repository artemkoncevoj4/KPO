using NSubstitute;
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Application.Services;
using PaymentsService.Domain.Entities;
using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Application.Tests.Services;

public class CreatePaymentServiceTests
{
    private readonly IPaymentRepository _repo = Substitute.For<IPaymentRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IMessageBus _bus = Substitute.For<IMessageBus>();
    private readonly CreatePaymentService _sut;

    public CreatePaymentServiceTests()
    {
        _sut = new CreatePaymentService(_repo, _uow, _bus);
    }

    private static CreatePaymentRequest ValidRequest() => new(
        Guid.NewGuid(), Guid.NewGuid(), 100m, "USD", PaymentMethod.Card);

    [Fact]
    public async Task HandleAsync_WithValidRequest_ReturnsDtoWithPendingStatus()
    {
        var request = ValidRequest();

        var dto = await _sut.HandleAsync(request, default);

        Assert.NotEqual(Guid.Empty, dto.Id);
        Assert.Equal(request.CustomerId, dto.CustomerId);
        Assert.Equal(request.OrderId, dto.OrderId);
        Assert.Equal(100m, dto.Amount);
        Assert.Equal("USD", dto.Currency);
        Assert.Equal("Pending", dto.Status);
    }

    [Fact]
    public async Task HandleAsync_WithValidRequest_SavesPaymentAndCommitsOnce()
    {
        var request = ValidRequest();

        await _sut.HandleAsync(request, default);

        await _repo.Received(1).AddAsync(
            Arg.Is<Payment>(p =>
                p.CustomerId == request.CustomerId &&
                p.OrderId == request.OrderId &&
                p.Amount == 100m),
            Arg.Any<CancellationToken>());

        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_WithValidRequest_PublishesEvent()
    {
        var request = ValidRequest();

        await _sut.HandleAsync(request, default);

        await _bus.Received(1).PublishAsync(
            Arg.Any<object>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_WithInvalidAmount_ThrowsDomainException_AndDoesNotSave()
    {
        var request = ValidRequest() with { Amount = -10m };

        await Assert.ThrowsAsync<DomainException>(() => _sut.HandleAsync(request, default));

        await _repo.DidNotReceive().AddAsync(Arg.Any<Payment>(), Arg.Any<CancellationToken>());
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await _bus.DidNotReceive().PublishAsync(Arg.Any<object>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_WithEmptyCustomerId_ThrowsDomainException()
    {
        var request = ValidRequest() with { CustomerId = Guid.Empty };

        await Assert.ThrowsAsync<DomainException>(() => _sut.HandleAsync(request, default));
    }
}
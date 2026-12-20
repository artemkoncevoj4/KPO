namespace PaymentsService.Application.DTOs;

/// <summary>Запрос на создание счёта. <c>UserId</c> приходит из заголовка <c>X-User-Id</c>.</summary>
public record CreateAccountRequest;
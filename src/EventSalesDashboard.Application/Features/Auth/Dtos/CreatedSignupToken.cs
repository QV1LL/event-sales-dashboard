using EventSalesDashboard.Infrastructure.Persistence.Entities;

namespace EventSalesDashboard.Application.Features.Auth.Dtos;

public record CreatedSignupToken(
    SignupToken Token,
    string RawToken);

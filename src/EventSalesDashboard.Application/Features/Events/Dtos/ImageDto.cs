namespace EventSalesDashboard.Application.Features.Events.Dtos;

public sealed record ImageDto(
    string Thumb,
    string Md,
    string Lg,
    int Width,
    int Height);

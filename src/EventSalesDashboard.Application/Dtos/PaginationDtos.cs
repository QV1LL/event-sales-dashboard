
using EventSalesDashboard.Application.Helpers;
using Microsoft.AspNetCore.Http;

namespace EventSalesDashboard.Application.Dtos;

public sealed record PaginationRequest(int Page = 1, int PageSize = 20)
{
  public IResult? Validate()
  {
    if (Page < 1)
    {
      return ProblemExtension.ValidationProblem(
          "Invalid pagination parameters",
          ["Page must be greater than or equal to 1."]);
    }

    if (PageSize is < 1 or > 100)
    {
      return ProblemExtension.ValidationProblem(
          "Invalid pagination parameters",
          ["PageSize must be between 1 and 100."]);
    }

    return null;
  }
}

public sealed record PagedResponse<T>(
    List<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

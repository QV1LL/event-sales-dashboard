using System.Security.Claims;
using Amazon.S3;
using EventSalesDashboard.Application.Features.Events.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Core.Enums;
using EventSalesDashboard.Infrastructure.Options;
using EventSalesDashboard.Infrastructure.Persistence;
using EventSalesDashboard.Infrastructure.Services.Image;
using EventSalesDashboard.Infrastructure.Services.Storage;
using FluentResults;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EventSalesDashboard.Application.Features.Events;

public static class UploadEventImageEndpoint
{
  private const long MaxBytes = 5_000_000;
  private const string CacheControl = "public, max-age=31536000, immutable";

  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid eventId,
      [FromForm] IFormFile file,
      IOptions<S3Options> options,
      IAmazonS3 s3,
      ClaimsPrincipal principal,
      EventSalesDashboardContext dbContext,
      IImageProcessor processor,
      IBlobStorage storage,
      CancellationToken cancellationToken)
  {
    var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(rawUserId, out var userId))
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var eventEntity = await dbContext.Events
      .Include(e => e.Owner)
      .Include(e => e.Image)
      .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);

    if (eventEntity is null)
      return ProblemExtension.NotFound(
          "Event not found",
          $"Event with id {eventId} not found");

    if (eventEntity.OwnerId != userId)
      return ProblemExtension.Forbidden(
          "Cannot modify not owned event",
          $"User is not owner of {eventId} event.");

    if (file.Length is 0 or > MaxBytes)
      return ProblemExtension.ValidationProblem(
          "Invalid image",
          Result.Fail($"File size must be between 1 byte and {MaxBytes / 1_000_000} MB").Errors);

    await using var stream = file.OpenReadStream();
    var processed = await processor.ProcessAsync(stream, cancellationToken);

    if (processed.IsFailed)
      return ProblemExtension.ValidationProblem("Invalid image", processed.Errors);

    var storageId = Guid.NewGuid().ToString("N");
    var imageResult = Image.Create(
        storageId,
        processed.Value.Width,
        processed.Value.Height,
        eventEntity.Owner);

    if (imageResult.IsFailed)
      return ProblemExtension.ValidationProblem("Invalid image", imageResult.Errors);

    var oldImage = eventEntity.Image;

    try
    {
      await Task.WhenAll(processed.Value.Variants.Select(v =>
          storage.UploadAsync(
              Image.KeyFor(storageId, v.Key),
              v.Value,
              Image.ContentType,
              CacheControl,
              cancellationToken)));

      eventEntity.SetImage(imageResult.Value);

      if (oldImage is not null) dbContext.Remove(oldImage);

      await dbContext.SaveChangesAsync(cancellationToken);
    }
    catch
    {
      await DeleteBlobsAsync(storage, storageId);
      throw;
    }

    if (oldImage is not null)
    {
      try { await DeleteBlobsAsync(storage, oldImage.StorageId); }
      catch { }
    }

    return Results.Ok(eventEntity.ToResponseDto(new ImageUrlService(s3, options)));
  }

  private static Task DeleteBlobsAsync(IBlobStorage storage, string storageId) =>
      storage.DeleteAsync(
          Enum.GetValues<ImageVariant>().Select(v => Image.KeyFor(storageId, v)),
          CancellationToken.None);
}

namespace CleanArch.Application.Features.Admin.Dtos;

public sealed record AdminStatsDto(int UserCount, int ListCount, int ItemCount, int CompletedItemCount);

namespace Milestone1.Models;

/// <summary>Result of a service action. Expected failures use this, not exceptions.</summary>
public record OperationResult(bool Succeeded, string Message)
{
    public static OperationResult Success(string message = "Saved.") => new(true, message);

    public static OperationResult Failure(string message) => new(false, message);
}

/// <summary>One page of items and the total number of matching items.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

/// <summary>A profile picture that waits to be saved.</summary>
public record PhotoUpload(byte[] Content, string Extension);
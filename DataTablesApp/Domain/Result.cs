using System;

namespace DataTablesApp.Domain;

/// <summary>
/// Represents a void/unit type for operations that don't return a value.
/// </summary>
public readonly record struct Unit;

/// <summary>
/// Represents the result of an operation that can succeed or fail.
/// Uses discriminated union pattern to avoid exceptions in hot paths.
/// </summary>
public readonly record struct Result<T>
{
    public T? Value { get; init; }
    public string? Error { get; init; }
    
    public bool IsSuccess => Error == null;
    public bool IsFailure => Error != null;
    
    /// <summary>
    /// Creates a successful result with the given value.
    /// </summary>
    public static Result<T> Success(T value) => new() { Value = value };
    
    /// <summary>
    /// Creates a failed result with the given error message.
    /// </summary>
    public static Result<T> Failure(string error) => new() { Error = error };
}

using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Abstractions.Messaging;

/// <summary>Marker for anything that can be sent through <see cref="ISender"/>.</summary>
public interface IRequest<TResponse> { }

/// <summary>Command (changes state) without a return value.</summary>
public interface ICommand : IRequest<Result> { }

/// <summary>Command (changes state) that returns a value.</summary>
public interface ICommand<TResponse> : IRequest<Result<TResponse>> { }

/// <summary>Query (reads state, never changes it).</summary>
public interface IQuery<TResponse> : IRequest<Result<TResponse>> { }

using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common.Dtos;

namespace E_Commerce.Application.Features.Auth.Queries.CheckEmail;

/// <summary>Used by the register form (debounced) to show "email already taken".</summary>
public sealed record CheckEmailQuery([property: Required, EmailAddress] string Email) : IQuery<bool>;

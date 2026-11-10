using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common.Dtos;

namespace E_Commerce.Application.Features.Auth.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery : IQuery<CurrentUserDto>;

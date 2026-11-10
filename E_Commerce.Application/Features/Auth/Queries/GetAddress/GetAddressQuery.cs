using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common.Dtos;

namespace E_Commerce.Application.Features.Auth.Queries.GetAddress;

public sealed record GetAddressQuery : IQuery<AddressDto>;

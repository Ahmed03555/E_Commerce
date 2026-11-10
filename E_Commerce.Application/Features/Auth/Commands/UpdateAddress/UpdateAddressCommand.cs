using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common.Dtos;

namespace E_Commerce.Application.Features.Auth.Commands.UpdateAddress;

public sealed record UpdateAddressCommand([property: Required] AddressDto Address) : ICommand<AddressDto>;

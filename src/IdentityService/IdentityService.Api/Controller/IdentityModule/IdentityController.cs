using MediatR;
using Microsoft.AspNetCore.Mvc;
using IdentityService.IdentityService.Application.IdentityModule.Dto;
using Shared.Common.Domain.Model;

namespace IdentityService.IdentityService.Api.Controller.IdentityModule;

[ApiController]
[Route("identity/v1/auth")]
public class IdentityController : ControllerBase
{
    private readonly IMediator _mediator;

    public IdentityController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> Login(
        [FromBody] LoginCredentialDto loginCredential,
        CancellationToken cancellationToken
    )
    {
        return Ok();
    }

}

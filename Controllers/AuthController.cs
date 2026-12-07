using System.Security.Claims;
using LibraryApp.Feature.Auth.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace LibraryApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IMediator mediator;
        public AuthController(IMediator mediator)
        {
            this.mediator = mediator;
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> UserRegister([FromBody]UserRegisterCommand command)
        {
            if (command == null)
                return BadRequest("Invalid request");

            var result = await mediator.Send(command);

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("Login")]
        public async Task<IActionResult> UserLogin([FromBody]UserLoginReq user)
        {
            var result = await mediator.Send(user);
            return Ok(result);
        }

        private Guid? GetCurrentUserId()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value
                       ?? User.FindFirst("id")?.Value;
            return Guid.TryParse(idClaim, out var userId) ? userId : null;
        }

        [Authorize]
        [HttpPost("FCMToken")]
        public async Task<IActionResult> FcmSave([FromBody] TokenRequest token)
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
                return Unauthorized(new { message = "User identifier claim is missing or invalid." });

            if (token == null || string.IsNullOrWhiteSpace(token.fcmToken))
                return BadRequest(new { message = "FCM token is required." });

            token.userId = currentUserId.Value;
            var result = await mediator.Send(token);
            return Ok(result);
        }

        [Authorize]
        [HttpPost("RemoveFCMToken")]
        public async Task<IActionResult> RemoveFcmToken([FromBody] RemoveTokenRequest token)
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
                return Unauthorized(new { message = "User identifier claim is missing or invalid." });

            token ??= new RemoveTokenRequest();
            token.UserId = currentUserId.Value;
            var result = await mediator.Send(token);
            return Ok(result);
        }

        [Authorize]
        [HttpGet("Notification")]
        public async Task<IActionResult> NotificationAsync()
        {
            var result = await mediator.Send(new NotficationReq());
            return Ok(result);
        }
    }
}

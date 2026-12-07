using LibraryApp.Data;
using LibraryApp.Feature.Auth.Handler;
using LibraryApp.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LibraryApp.Feature.Auth.Commands
{
    public class TokenRequest:IRequest<TokenResponse>
    {
        public Guid userId { get; set; }
        public string fcmToken { get; set; } = string.Empty;
    }
    public class TokenResponse
    {
        public int successCode { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class FCMTokenHandler : IRequestHandler<TokenRequest, TokenResponse>
    {
        private readonly AppDBContext context;
        private readonly INotificationService _notificationService;
        private readonly ILogger<FCMTokenHandler> _logger;

        public FCMTokenHandler(
            AppDBContext context,
            INotificationService notificationService,
            ILogger<FCMTokenHandler> logger)
        {
            this.context = context;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<TokenResponse> Handle(TokenRequest request, CancellationToken cancellationToken)
        {
            try
            {
                bool hadTokensForUser = await context.UserFcmTokens
                    .AnyAsync(t => t.UserId == request.userId && !string.IsNullOrEmpty(t.FcmToken), cancellationToken);

                var existingToken = await context.UserFcmTokens
                    .FirstOrDefaultAsync(s => s.FcmToken == request.fcmToken, cancellationToken);

                if (existingToken != null)
                {
                    existingToken.UpdatedAt = DateTime.UtcNow;
                    existingToken.UserId = request.userId;
                }
                else
                {
                    var newToken = new UserFcmToken
                    {
                        UserId = request.userId,
                        FcmToken = request.fcmToken,
                        UpdatedAt = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow,
                    };
                    await context.AddAsync(newToken, cancellationToken);
                }

                await context.SaveChangesAsync(cancellationToken);

                // If the user just logged in for the first time and registered their first FCM token right after login,
                // deliver the pending welcome push notification now that the token is stored.
                if (!hadTokensForUser)
                {
                    try
                    {
                        var recentCutoff = DateTime.UtcNow.AddMinutes(-5);
                        var welcomeNotification = await context.Notifications
                            .Where(n => n.UserId == request.userId
                                        && n.Title == UserLoginHandler.FirstLoginWelcomeTitle
                                        && !n.IsRead
                                        && n.CreatedAt >= recentCutoff)
                            .OrderByDescending(n => n.CreatedAt)
                            .FirstOrDefaultAsync(cancellationToken);

                        if (welcomeNotification != null)
                        {
                            await _notificationService.NotifyUserAsync(
                                request.userId,
                                welcomeNotification.Title,
                                welcomeNotification.Message);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to send deferred first-login welcome FCM notification to user {UserId}", request.userId);
                    }
                }

                return new TokenResponse
                {
                    successCode = 200,
                    Message = "FCM Token Saved Successfully!."
                };
            }
            catch (Exception ex)
            {
                return new TokenResponse
                {
                    successCode = 500,
                    Message = ex.Message,
                };
            }
        }
    }

    public class RemoveTokenRequest : IRequest<TokenResponse>
    {
        public Guid UserId { get; set; }
        public string? FcmToken { get; set; }
    }

    public class RemoveTokenHandler : IRequestHandler<RemoveTokenRequest, TokenResponse>
    {
        private readonly AppDBContext _context;
        public RemoveTokenHandler(AppDBContext context)
        {
            _context = context;
        }

        public async Task<TokenResponse> Handle(RemoveTokenRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var query = _context.UserFcmTokens.Where(t => t.UserId == request.UserId);
                if (!string.IsNullOrWhiteSpace(request.FcmToken))
                {
                    query = query.Where(t => t.FcmToken == request.FcmToken);
                }

                var tokensToRemove = await query.ToListAsync(cancellationToken);
                if (tokensToRemove.Count > 0)
                {
                    _context.UserFcmTokens.RemoveRange(tokensToRemove);
                    await _context.SaveChangesAsync(cancellationToken);
                }

                return new TokenResponse
                {
                    successCode = 200,
                    Message = "FCM Token(s) removed successfully."
                };
            }
            catch (Exception ex)
            {
                return new TokenResponse
                {
                    successCode = 500,
                    Message = ex.Message
                };
            }
        }
    }
}

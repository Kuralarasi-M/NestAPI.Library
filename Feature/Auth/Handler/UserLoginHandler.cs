using LibraryApp.Data;
using LibraryApp.Feature.Auth.Commands;
using LibraryApp.Feature.Auth.Services;
using LibraryApp.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LibraryApp.Feature.Auth.Handler
{
    public class UserLoginHandler : IRequestHandler<UserLoginReq, UserLoginResponse>
    {
        public const string FirstLoginWelcomeTitle = "🎉 Welcome to NestLearning!";
        public const string FirstLoginWelcomeBody = "Your brain just got a new playground. Warning: You might become smarter than your friends! 🤓🚀";

        private readonly AppDBContext _dbContext;
        private readonly IJwtTokenGenerator _jwtTokenGenerator;
        private readonly INotificationService _notificationService;
        private readonly ILogger<UserLoginHandler> _logger;

        public UserLoginHandler(
            AppDBContext dbContext,
            IJwtTokenGenerator jwtTokenGenerator,
            INotificationService notificationService,
            ILogger<UserLoginHandler> logger)
        {
            _dbContext = dbContext;
            _jwtTokenGenerator = jwtTokenGenerator;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<UserLoginResponse> Handle(UserLoginReq request, CancellationToken cancellationToken)
        {
            UserLoginResponse res = new UserLoginResponse();

            if (string.IsNullOrWhiteSpace(request?.Email) || string.IsNullOrWhiteSpace(request?.Password))
            {
                res.Message = "Email and password are required.";
                res.IsSucess = false;
                res.Token = "";
                return res;
            }

            var normalizedEmail = request.Email.Trim().ToLower();
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

            if (user == null)
            {
                res.Message = "User Not Exist!. Please register First";
                res.IsSucess = false;
                res.Token = "";
                return res;
            }

            if (user.PasswordHash != request.Password)
            {
                res.Message = "User Email or Password is Wrong!.";
                res.IsSucess = false;
                res.Token = "";
                return res;
            }

            bool isFirstLogin = !user.LastActiveDate.HasValue;
            user.LastActiveDate = DateTime.UtcNow;

            if (isFirstLogin)
            {
                await _dbContext.Notifications.AddAsync(new Notification
                {
                    UserId = user.Id,
                    Title = FirstLoginWelcomeTitle,
                    Message = FirstLoginWelcomeBody,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                }, cancellationToken);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            if (isFirstLogin)
            {
                try
                {
                    bool hasExistingFcmToken = await _dbContext.UserFcmTokens
                        .AnyAsync(t => t.UserId == user.Id && !string.IsNullOrEmpty(t.FcmToken), cancellationToken);

                    if (hasExistingFcmToken)
                    {
                        await _notificationService.NotifyUserAsync(user.Id, FirstLoginWelcomeTitle, FirstLoginWelcomeBody);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send first-login welcome FCM notification to user {UserId}", user.Id);
                }
            }

            var token = _jwtTokenGenerator.GenerateToken(user);

            res.Message = "User Log-in Successfully!.";
            res.IsSucess = true;
            res.Token = token;
            res.Role = user.Role;
            res.userId = user.Id;

            return res;
        }
    }
}


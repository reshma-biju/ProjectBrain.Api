using Microsoft.AspNetCore.Identity;
using ProjectBrain.Api.DTOs.Auth;
using ProjectBrain.Api.Entities;
using ProjectBrain.Api.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace ProjectBrain.Api.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ITokenService _tokenService;
    private const string DummyPassword = "DummyPassword123!";

    private readonly string _dummyPasswordHash;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher<User> passwordHasher,
        ITokenService tokenService)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _dummyPasswordHash = _passwordHasher.HashPassword(
    new User(),
    DummyPassword);
    }

    public async Task<UserResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        // Check whether the email is already registered.
        var existingUser = await _userRepository.GetByEmailAsync(
            request.Email,
            cancellationToken);

        if (existingUser != null)
        {
            throw new ConflictException(
    "An account with this email already exists.");
        }

        // Create the new User entity.
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Email = request.Email,
            CreatedAt = DateTime.UtcNow
        };

        // Hash the password before storing it.
        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password);

        // Add the user to EF Core's Change Tracker.
        _userRepository.Add(user);


        try
        {
            // Persist the new user in the database.
            await _userRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.GetBaseException() is SqlException sqlException &&
                  (sqlException.Number == 2601 || sqlException.Number == 2627))
        {
            throw new ConflictException(
                "An account with this email already exists.");
        }

        // Return safe user information.
        return MapToUserResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        // Find the user using their email.
        var user = await _userRepository.GetByEmailAsync(
            request.Email,
            cancellationToken);

        if (user == null)
        {
            _passwordHasher.VerifyHashedPassword(
        new User(),
        _dummyPasswordHash,
        request.Password);

            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        // Verify the entered password against the stored hash.
        var verificationResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }
        if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password);

            await _userRepository.SaveChangesAsync(cancellationToken);
        }

        // Generate a JWT after successful authentication.
        var (token, expiresAt) = _tokenService.GenerateToken(user);

        // Return the token and user information.
        return new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = MapToUserResponse(user)
        };
    }

    public async Task<UserResponse?> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(
            userId,
            cancellationToken);

        if (user == null)
            return null;

        return MapToUserResponse(user);
    }

    public async Task<UserResponse?> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(
            userId,
            cancellationToken);

        if (user == null)
            return null;

        //If you don't change anything, EF Core has nothing to update

        if (user.Name == request.Name)
            return MapToUserResponse(user);

        user.Name = request.Name.Trim();

        await _userRepository.SaveChangesAsync(cancellationToken);

        return MapToUserResponse(user);
    }

    private static UserResponse MapToUserResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email
        };
    }
}
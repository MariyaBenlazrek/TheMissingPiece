using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

// Test configuration
const string Issuer = "https://test-issuer.example";
const string Audience = "investigation-api";
const string SigningKey = "test-signing-key-that-is-at-least-32-characters";

// Create a valid Guid as the user ID
var userId = "550e8400-e29b-41d4-a716-446655440000"; // Valid Guid format

var tokenHandler = new JwtSecurityTokenHandler();
var tokenDescriptor = new SecurityTokenDescriptor
{
    Subject = new ClaimsIdentity(new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, userId),
        new Claim("scope", "investigations.read")
    }),
    Issuer = Issuer,
    Audience = Audience,
    Expires = DateTime.UtcNow.AddDays(365),
    SigningCredentials = new SigningCredentials(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
        SecurityAlgorithms.HmacSha256Signature)
};

var token = tokenHandler.CreateToken(tokenDescriptor);
string jwt = tokenHandler.WriteToken(token);

Console.WriteLine($"User ID: {userId}");
Console.WriteLine($"Expires: {tokenDescriptor.Expires}");
Console.WriteLine($"\nJWT Token:\n{jwt}");

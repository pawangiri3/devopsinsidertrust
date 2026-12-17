param(
    [string]$Root = "."
)

$ErrorActionPreference = "Stop"
Set-Location $Root

function Ensure-Dir([string]$Path) {
    if (-not (Test-Path $Path)) { New-Item -ItemType Directory -Force -Path $Path | Out-Null }
}

Write-Host "== DevOpsInsiderTrust Sprint 1 bootstrap ==" -ForegroundColor Cyan

$dirs = @(
    "docs/HLD", "docs/API", "docs/database", "docs/security",
    "services", "api-gateway", "tests", "deployment/docker", "deployment/kubernetes", "deployment/helm",
    "infrastructure/terraform/modules", "infrastructure/terraform/environments/dev",
    "infrastructure/terraform/environments/staging", "infrastructure/terraform/environments/prod",
    ".github/workflows"
)
$dirs | ForEach-Object { Ensure-Dir $_ }

if (-not (Test-Path "DevOpsInsiderTrust.sln")) {
    dotnet new sln -n DevOpsInsiderTrust
}

if (-not (Test-Path "services/user-service/UserService.csproj")) {
    dotnet new webapi -n UserService -o services/user-service --framework net8.0
    dotnet sln add services/user-service/UserService.csproj
}

if (-not (Test-Path "api-gateway/ApiGateway.csproj")) {
    dotnet new web -n ApiGateway -o api-gateway --framework net8.0
    dotnet sln add api-gateway/ApiGateway.csproj
}

if (-not (Test-Path "tests/UserService.Tests/UserService.Tests.csproj")) {
    dotnet new xunit -n UserService.Tests -o tests/UserService.Tests --framework net8.0
    dotnet add tests/UserService.Tests/UserService.Tests.csproj reference services/user-service/UserService.csproj
    dotnet sln add tests/UserService.Tests/UserService.Tests.csproj
}

# Frontend
if (-not (Test-Path "frontend/package.json")) {
  npm create vite@latest frontend -- --template react-ts --no-interactive
}

Write-Host "Installing backend packages..." -ForegroundColor Yellow
dotnet add services/user-service package Pomelo.EntityFrameworkCore.MySql --version 8.0.2
dotnet add services/user-service package Microsoft.AspNetCore.Authentication.JwtBearer --version 8.0.8
dotnet add services/user-service package Microsoft.EntityFrameworkCore.Design --version 8.0.8
dotnet add services/user-service package Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore --version 8.0.8
dotnet add api-gateway package Yarp.ReverseProxy --version 2.1.0

Write-Host "Installing frontend packages..." -ForegroundColor Yellow
Set-Location frontend
npm install
Set-Location ..

# Clean the generated template files we replace.
Remove-Item -Force -ErrorAction SilentlyContinue services/user-service/WeatherForecast.cs
Remove-Item -Force -ErrorAction SilentlyContinue services/user-service/Controllers/WeatherForecastController.cs

Ensure-Dir "services/user-service/Data"
Ensure-Dir "services/user-service/Models"
Ensure-Dir "services/user-service/Dtos"
Ensure-Dir "services/user-service/Controllers"
Ensure-Dir "services/user-service/Security"

@'
using Microsoft.AspNetCore.Identity;

namespace UserService.Models;

public class ApplicationUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public string? BloodGroup { get; set; }
    public string? Address { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "MEMBER";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
'@ | Set-Content services/user-service/Models/ApplicationUser.cs

@'
using Microsoft.EntityFrameworkCore;
using UserService.Models;

namespace UserService.Data;

public class UserDbContext(DbContextOptions<UserDbContext> options) : DbContext(options)
{
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Group).HasMaxLength(80).IsRequired();
            entity.Property(x => x.BloodGroup).HasMaxLength(10);
            entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(30).IsRequired();
            entity.HasIndex(x => x.Email).IsUnique();
            entity.HasIndex(x => x.Phone).IsUnique();
        });
    }
}
'@ | Set-Content services/user-service/Data/UserDbContext.cs

@'
using System.ComponentModel.DataAnnotations;

namespace UserService.Dtos;

public record RegisterRequest(
    [Required, StringLength(150)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, Phone] string Phone,
    [Required, MinLength(8)] string Password,
    [Required, StringLength(80)] string Group,
    string? BloodGroup,
    string? Address
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record UserResponse(
    Guid Id,
    string FullName,
    string Email,
    string Phone,
    string Group,
    string? BloodGroup,
    string? Address,
    string Role,
    DateTime CreatedAtUtc
);

public record LoginResponse(string AccessToken, UserResponse User);
'@ | Set-Content services/user-service/Dtos/AuthDtos.cs

@'
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using UserService.Models;

namespace UserService.Security;

public interface IJwtTokenService
{
    string CreateToken(ApplicationUser user);
}

public class JwtTokenService(IConfiguration configuration) : IJwtTokenService
{
    public string CreateToken(ApplicationUser user)
    {
        var key = configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT key is not configured.");
        if (key.Length < 32) throw new InvalidOperationException("JWT key must be at least 32 characters.");

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
'@ | Set-Content services/user-service/Security/JwtTokenService.cs

@'
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserService.Data;
using UserService.Dtos;
using UserService.Models;
using UserService.Security;

namespace UserService.Controllers;

[ApiController]
[Route("api/v1/users")]
public class UsersController(
    UserDbContext db,
    IPasswordHasher<ApplicationUser> passwordHasher,
    IJwtTokenService tokenService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var phone = request.Phone.Trim();

        if (await db.Users.AnyAsync(x => x.Email == email, ct))
            return Conflict(new { message = "Email is already registered." });

        if (await db.Users.AnyAsync(x => x.Phone == phone, ct))
            return Conflict(new { message = "Phone number is already registered." });

        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = phone,
            Group = request.Group.Trim(),
            BloodGroup = string.IsNullOrWhiteSpace(request.BloodGroup) ? null : request.BloodGroup.Trim(),
            Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim()
        };

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetMe), ResponseFor(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email, ct);

        if (user is null)
            return Unauthorized(new { message = "Invalid email or password." });

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Invalid email or password." });

        return Ok(new LoginResponse(tokenService.CreateToken(user), ResponseFor(user)));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> GetMe(CancellationToken ct)
    {
        var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idText, out var userId)) return Unauthorized();

        var user = await db.Users.FindAsync([userId], ct);
        return user is null ? NotFound() : Ok(ResponseFor(user));
    }

    [Authorize]
    [HttpGet("health-auth")]
    public IActionResult AuthenticatedHealth() => Ok(new { status = "Healthy", user = User.Identity?.Name });

    private static UserResponse ResponseFor(ApplicationUser u) =>
        new(u.Id, u.FullName, u.Email, u.Phone, u.Group, u.BloodGroup, u.Address, u.Role, u.CreatedAtUtc);
}
'@ | Set-Content services/user-service/Controllers/UsersController.cs

# Add missing using for claims explicitly.
(Get-Content services/user-service/Controllers/UsersController.cs -Raw).Replace('using System.ComponentModel.DataAnnotations;', 'using System.ComponentModel.DataAnnotations;') | Set-Content services/user-service/Controllers/UsersController.cs

@'
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using UserService.Data;
using UserService.Models;
using UserService.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection is missing.");

builder.Services.AddDbContext<UserDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddScoped<IPasswordHasher<ApplicationUser>, PasswordHasher<ApplicationUser>>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is missing.");
if (jwtKey.Length < 32) throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddHealthChecks().AddDbContextCheck<UserDbContext>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
'@ | Set-Content services/user-service/Program.cs

@'
{
  "ConnectionStrings": {
    "DefaultConnection": "server=localhost;port=3306;database=devopsinsidertrust;user=devopsuser;password=devopspass"
  },
  "Jwt": {
    "Key": "DEV_ONLY_CHANGE_THIS_TO_A_LONG_RANDOM_SECRET_1234567890",
    "Issuer": "DevOpsInsiderTrust.Identity",
    "Audience": "DevOpsInsiderTrust.Client"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
'@ | Set-Content services/user-service/appsettings.Development.json

@'
using System.Net;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        context.Response.ContentType = "application/json";
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        await context.Response.WriteAsJsonAsync(new { message = "An unexpected error occurred." });
    });
});

app.MapHealthChecks("/health");
app.MapReverseProxy();
app.Run();
'@ | Set-Content api-gateway/Program.cs

@'
{
  "ReverseProxy": {
    "Routes": {
      "user-service-route": {
        "ClusterId": "user-service-cluster",
        "Match": {
          "Path": "/api/v1/users/{**catch-all}"
        }
      }
    },
    "Clusters": {
      "user-service-cluster": {
        "Destinations": {
          "destination1": {
            "Address": "http://localhost:5001/"
          }
        }
      }
    }
  }
}
'@ | Set-Content api-gateway/appsettings.json

@'
services:
  mysql:
    image: mysql:8.0
    container_name: dit-mysql
    restart: unless-stopped
    environment:
      MYSQL_DATABASE: devopsinsidertrust
      MYSQL_USER: devopsuser
      MYSQL_PASSWORD: devopspass
      MYSQL_ROOT_PASSWORD: devopsrootpass
    ports:
      - "3306:3306"
    volumes:
      - mysql-data:/var/lib/mysql
    healthcheck:
      test: ["CMD", "mysqladmin", "ping", "-h", "localhost", "-pdevopsrootpass"]
      interval: 10s
      timeout: 5s
      retries: 10

  redis:
    image: redis:7-alpine
    container_name: dit-redis
    restart: unless-stopped
    ports:
      - "6379:6379"
    volumes:
      - redis-data:/data

volumes:
  mysql-data:
  redis-data:
'@ | Set-Content deployment/docker/docker-compose.yml

@'
# DevOpsInsiderTrust – Sprint 1

## Local run

1. Start infrastructure:

```powershell
cd deployment/docker
docker compose up -d
cd ../..
```

2. Start User Service:

```powershell
dotnet run --project services/user-service --urls http://localhost:5001
```

3. Start API Gateway in another terminal:

```powershell
dotnet run --project api-gateway --urls http://localhost:5000
```

4. Start Frontend:

```powershell
cd frontend
npm run dev
```

## Initial endpoints

- Gateway health: `http://localhost:5000/health`
- User service health: `http://localhost:5001/health`
- Swagger: `http://localhost:5001/swagger`
- Register: `POST http://localhost:5000/api/v1/users/register`
- Login: `POST http://localhost:5000/api/v1/users/login`
- Profile: `GET http://localhost:5000/api/v1/users/me`

## Important

The JWT key and database credentials in local development files are placeholders only. For any shared/staging/production environment, move secrets to environment variables / Azure Key Vault and never commit real secrets.
'@ | Set-Content README.md

# Frontend starter
@'
import { useState } from 'react'
import './App.css'

type User = {
  id: string
  fullName: string
  email: string
  phone: string
  group: string
  bloodGroup?: string
  address?: string
  role: string
}

const API = 'http://localhost:5000'

export default function App() {
  const [mode, setMode] = useState<'register' | 'login'>('register')
  const [message, setMessage] = useState('')
  const [token, setToken] = useState(localStorage.getItem('dit_token') || '')
  const [user, setUser] = useState<User | null>(null)
  const [form, setForm] = useState({
    fullName: '', email: '', phone: '', password: '', group: 'DevOps', bloodGroup: '', address: ''
  })

  const update = (key: string, value: string) => setForm(prev => ({ ...prev, [key]: value }))

  async function submit(e: React.FormEvent) {
    e.preventDefault()
    setMessage('')
    const path = mode === 'register' ? '/api/v1/users/register' : '/api/v1/users/login'
    const body = mode === 'register'
      ? form
      : { email: form.email, password: form.password }

    const res = await fetch(`${API}${path}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    })
    const data = await res.json()

    if (!res.ok) {
      setMessage(data.message || 'Request failed')
      return
    }

    if (mode === 'login') {
      localStorage.setItem('dit_token', data.accessToken)
      setToken(data.accessToken)
      setUser(data.user)
      setMessage('Login successful.')
    } else {
      setMessage('Registration successful. Now switch to Login.')
      setMode('login')
    }
  }

  async function loadProfile() {
    const res = await fetch(`${API}/api/v1/users/me`, {
      headers: { Authorization: `Bearer ${token}` }
    })
    const data = await res.json()
    if (!res.ok) { setMessage(data.message || 'Unable to load profile'); return }
    setUser(data)
  }

  function logout() {
    localStorage.removeItem('dit_token')
    setToken('')
    setUser(null)
  }

  return (
    <main className="page">
      <section className="hero">
        <div>
          <span className="eyebrow">DEVOPSINSIDER TRUST</span>
          <h1>Together We Help.<br />Together We Decide.</h1>
          <p>Community fundraising, transparent fund usage and blood donation — built as a secure microservice platform.</p>
        </div>
      </section>

      <section className="card">
        {!token ? (
          <>
            <div className="tabs">
              <button className={mode === 'register' ? 'active' : ''} onClick={() => setMode('register')}>Register</button>
              <button className={mode === 'login' ? 'active' : ''} onClick={() => setMode('login')}>Login</button>
            </div>
            <form onSubmit={submit}>
              {mode === 'register' && <input placeholder="Full name" value={form.fullName} onChange={e => update('fullName', e.target.value)} required />}
              <input type="email" placeholder="Email" value={form.email} onChange={e => update('email', e.target.value)} required />
              {mode === 'register' && <input placeholder="Phone" value={form.phone} onChange={e => update('phone', e.target.value)} required />}
              <input type="password" placeholder="Password (min 8 chars)" value={form.password} onChange={e => update('password', e.target.value)} required />
              {mode === 'register' && <input placeholder="Professional group" value={form.group} onChange={e => update('group', e.target.value)} required />}
              {mode === 'register' && <input placeholder="Blood group (optional)" value={form.bloodGroup} onChange={e => update('bloodGroup', e.target.value)} />}
              {mode === 'register' && <textarea placeholder="Address (optional)" value={form.address} onChange={e => update('address', e.target.value)} />}
              <button className="primary" type="submit">{mode === 'register' ? 'Create account' : 'Login'}</button>
            </form>
            {message && <div className="message">{message}</div>}
          </>
        ) : (
          <div>
            <h2>Welcome back</h2>
            <button className="primary" onClick={loadProfile}>Load my profile</button>
            <button className="secondary" onClick={logout}>Logout</button>
            {user && <pre className="profile">{JSON.stringify(user, null, 2)}</pre>}
            {message && <div className="message">{message}</div>}
          </div>
        )}
      </section>
    </main>
  )
}
'@ | Set-Content frontend/src/App.tsx

@'
:root { font-family: Inter, system-ui, sans-serif; color: #152033; background: #f5f7fb; }
* { box-sizing: border-box; }
body { margin: 0; }
.page { min-height: 100vh; padding: 40px 20px; }
.hero { max-width: 1000px; margin: 0 auto 24px; padding: 48px; border-radius: 24px; background: linear-gradient(135deg, #0f172a, #334155); color: white; }
.eyebrow { font-size: 12px; font-weight: 800; letter-spacing: .16em; }
h1 { font-size: clamp(36px, 6vw, 64px); line-height: 1.02; margin: 16px 0; }
.hero p { max-width: 680px; color: #dbe4f0; font-size: 18px; line-height: 1.6; }
.card { max-width: 560px; margin: 0 auto; background: white; padding: 28px; border-radius: 20px; box-shadow: 0 12px 40px rgba(15,23,42,.08); }
.tabs { display: flex; gap: 8px; margin-bottom: 20px; }
.tabs button, .secondary { border: 0; padding: 10px 14px; border-radius: 10px; background: #eef2f7; cursor: pointer; }
.tabs .active { background: #0f172a; color: white; }
form { display: grid; gap: 12px; }
input, textarea { width: 100%; padding: 12px 14px; border: 1px solid #d7dee8; border-radius: 10px; font: inherit; }
textarea { min-height: 90px; resize: vertical; }
.primary { width: 100%; border: 0; border-radius: 10px; padding: 13px 16px; background: #0f172a; color: white; cursor: pointer; font-weight: 700; }
.secondary { width: 100%; margin-top: 10px; }
.message { margin-top: 14px; padding: 12px; border-radius: 10px; background: #f1f5f9; }
.profile { overflow: auto; background: #0b1220; color: #d7f9e8; padding: 16px; border-radius: 12px; margin-top: 18px; }
'@ | Set-Content frontend/src/App.css

# Basic CI
@'
name: build

on:
  push:
    branches: [ main, develop ]
  pull_request:
    branches: [ main, develop ]

jobs:
  backend:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'
      - run: dotnet restore DevOpsInsiderTrust.sln
      - run: dotnet build DevOpsInsiderTrust.sln --no-restore
      - run: dotnet test DevOpsInsiderTrust.sln --no-build --verbosity normal

  frontend:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-node@v4
        with:
          node-version: '20'
          cache: npm
          cache-dependency-path: frontend/package-lock.json
      - run: npm ci
        working-directory: frontend
      - run: npm run build
        working-directory: frontend
'@ | Set-Content .github/workflows/ci.yml

# Test placeholder
@'
namespace UserService.Tests;

public class SmokeTests
{
    [Fact]
    public void Project_bootstrap_is_alive()
    {
        Assert.True(true);
    }
}
'@ | Set-Content tests/UserService.Tests/UnitTest1.cs

Write-Host "Restoring solution..." -ForegroundColor Yellow
dotnet restore DevOpsInsiderTrust.sln

Write-Host "Bootstrap complete." -ForegroundColor Green
Write-Host "Next: start MySQL/Redis, then run UserService on 5001 and Gateway on 5000." -ForegroundColor Green

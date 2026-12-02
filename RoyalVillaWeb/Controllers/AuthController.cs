using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using RoyalVIlla.DTO;
using RoyalVillaWeb.Services.IServices;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using RoyalVillaWeb;


namespace RoyalVillaWeb.Controllers
{
    public class AuthController : Controller
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        public async Task<IActionResult> Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginRequestDTO loginRequestDTO)
        {
            if (ModelState.IsValid)
            {
                var response = await _authService.LoginAsync(loginRequestDTO);

                if (response != null && response.Success && response.Data != null)
                {
                    LoginResponseDTO loginResponse = response.Data;

                    var handler = new JwtSecurityTokenHandler();
                    var jwt = handler.ReadJwtToken(loginResponse.Token);

                    var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
                    identity.AddClaim(new Claim(ClaimTypes.Name, jwt.Claims.FirstOrDefault(c => c.Type == "email").Value));
                    identity.AddClaim(new Claim(ClaimTypes.Role, jwt.Claims.FirstOrDefault(c => c.Type == "role").Value));

                    var principal = new ClaimsPrincipal(identity);

                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                    HttpContext.Session.SetString(SD.SessionToken, loginResponse.Token);


                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    var message = response?.StatusCode is StatusCodes.Status400BadRequest or StatusCodes.Status401Unauthorized
                        ? "Invalid email or password."
                        : "Sign-in is unavailable. Please try again later.";
                    ModelState.AddModelError(string.Empty, message);
                }
            }
            return View(loginRequestDTO);
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegistrationRequestDTO registerRequestDTO)
        {
            if (ModelState.IsValid)
            {
                var response = await _authService.RegisterAsync(registerRequestDTO);

                if (response is { Success: true, Data: not null })
                {
                    TempData["success"] = "Registration successful!";
                    return RedirectToAction("Login");
                }
                else
                {
                    var message = response?.StatusCode switch
                    {
                        StatusCodes.Status409Conflict => "An account with this email address already exists.",
                        StatusCodes.Status400BadRequest => "Check your registration details and try again.",
                        _ => "Registration is unavailable. Please try again later."
                    };
                    ModelState.AddModelError(string.Empty, message);
                }
            }
            return View(registerRequestDTO);
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
    }
}

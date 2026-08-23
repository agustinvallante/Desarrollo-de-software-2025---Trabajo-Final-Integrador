using Dsw2025Tpi.Application.Dtos;
using Dsw2025Tpi.Application.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsw2025Tpi.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthenticateController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly JwtTokenService _jwtTokenService;
    private readonly RoleManager<IdentityRole> _roleManager; // agrego para manejar roles

    public AuthenticateController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager,
        JwtTokenService jwtTokenService, RoleManager<IdentityRole> roleManager)
    {   
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtTokenService = jwtTokenService;
        _roleManager = roleManager;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginModel request)
    {
        var user = await _userManager.FindByNameAsync(request.Username);

        if (user == null) return Unauthorized("Usuario incorrecto");

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);

        if (!result.Succeeded) return Unauthorized("Contraseña incorrecta");

        // 1. Buscamos qué roles tiene este usuario en la BD
        var roles = await _userManager.GetRolesAsync(user);

        // 2. Generamos el token pasándole los roles para que los "imprima" en el ticket
        var token = _jwtTokenService.GenerateToken(request.Username, roles);

        return Ok(new { token, username = user.UserName, userId = user.Id });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterModel model)
    {
        // 1. Creación automática de roles si no existen (solo pasa la primera vez)
        if (!await _roleManager.RoleExistsAsync("Admin"))
            await _roleManager.CreateAsync(new IdentityRole("Admin"));

        if (!await _roleManager.RoleExistsAsync("User"))
            await _roleManager.CreateAsync(new IdentityRole("User"));

        // 2. ¿Es el primer usuario de toda la base de datos?
        bool isFirstUser = !await _userManager.Users.AnyAsync();

        var user = new IdentityUser { UserName = model.Username, Email = model.Email };
        var result = await _userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded) return BadRequest(result.Errors);

        // 3. Asignación de Rol
        if (isFirstUser)
        {
            await _userManager.AddToRoleAsync(user, "Admin"); // El primero es el admin
        }
        else
        {
            await _userManager.AddToRoleAsync(user, "User"); // Los demás son usuarios normales
        }

        return Ok(isFirstUser ? "Usuario ADMIN registrado" : "Usuario registrado correctamente");
    }

}

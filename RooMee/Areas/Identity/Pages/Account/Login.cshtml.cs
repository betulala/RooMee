// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using RooMee.Data;
using RooMee.Models;

namespace RooMee.Areas.Identity.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<LoginModel> _logger;
    private readonly RooMee.Services.GuvenlikKaydedici _guvenlik;

    public LoginModel(SignInManager<ApplicationUser> signInManager, ILogger<LoginModel> logger, RooMee.Services.GuvenlikKaydedici guvenlik)
    {
        _signInManager = signInManager;
        _logger = logger;
        _guvenlik = guvenlik;
    }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    [BindProperty]
    public InputModel Input { get; set; } = default!;

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public IList<AuthenticationScheme>? ExternalLogins { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public string? ReturnUrl { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    [TempData]
    public string? ErrorMessage { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public class InputModel
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi gir.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; }

        [Display(Name = "Beni hatırla")]
        public bool RememberMe { get; set; }
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        if (!string.IsNullOrEmpty(ErrorMessage))
        {
            ModelState.AddModelError(string.Empty, ErrorMessage);
        }

        returnUrl ??= Url.Content("~/");

        // Clear the existing external cookie to ensure a clean login process
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");

        ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

        if (ModelState.IsValid)
        {
            // This doesn't count login failures towards account lockout
            // To enable password failures to trigger account lockout, set lockoutOnFailure: true
            var result = await _signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
            var hesap = await _signInManager.UserManager.FindByEmailAsync(Input.Email);
            if (result.Succeeded)
            {
                _logger.LogInformation("User logged in.");
                await _guvenlik.KaydetAsync(GuvenlikOlaylari.GirisBasarili, hesap, Input.Email);
                // "IlkYonetici" ayarındaki e-postayla giren kişi ilk girişinde yönetici yapılır
                if (await RooMee.Data.Yoneticiler.IlkYoneticiyiKontrolEtAsync(HttpContext.RequestServices, Input.Email))
                {
                    var k = await _signInManager.UserManager.FindByEmailAsync(Input.Email);
                    if (k != null) await _signInManager.RefreshSignInAsync(k);
                    await _guvenlik.KaydetAsync(GuvenlikOlaylari.YoneticiYapildi, k, Input.Email, "Sunucu ayarındaki ilk yönetici e-postası.");
                }
                return LocalRedirect(returnUrl);
            }
            if (result.IsNotAllowed)
            {
                if (hesap?.AskiyaAlindi == true)
                    await _guvenlik.KaydetAsync(GuvenlikOlaylari.AskidakiHesapGirisi, hesap, Input.Email);
                ModelState.AddModelError(string.Empty, hesap?.AskiyaAlindi == true
                    ? "Hesabın askıya alındı. Bir yanlışlık olduğunu düşünüyorsan bizimle iletişime geç."
                    : "Giriş yapmadan önce e-posta adresini onaylamalısın.");
                return Page();
            }
            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account locked out.");
                await _guvenlik.KaydetAsync(GuvenlikOlaylari.HesapKilitlendi, hesap, Input.Email,
                    "Çok sayıda hatalı şifre denemesi; hesap geçici olarak kilitlendi.");
                return RedirectToPage("./Lockout");
            }
            else
            {
                await _guvenlik.KaydetAsync(GuvenlikOlaylari.GirisBasarisiz, hesap, Input.Email,
                    hesap == null ? "Bu e-postayla kayıtlı hesap yok." : "Şifre hatalı.");
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
                return Page();
            }
        }

        // If we got this far, something failed, redisplay form
        return Page();
    }
}

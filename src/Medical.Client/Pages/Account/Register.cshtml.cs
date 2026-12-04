using System.ComponentModel.DataAnnotations;
using Grpc.Core;
using Medical.Client.Authentication;
using Medical.Client.Errors;
using Medical.Client.Formatting;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.Account;

public sealed class RegisterModel(AuthService.AuthServiceClient auth) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var response = await auth.RegisterPatientAsync(new RegisterPatientRequest
            {
                Email = Input.Email,
                Password = Input.Password,
                FullName = Input.FullName,
                DateOfBirth = Input.DateOfBirth!.Value.ToProto(),
                Gender = Input.Gender!.Value,
                Phone = Input.Phone,
                Address = Input.Address,
                EmergencyContact = Input.EmergencyContact ?? string.Empty
            });

            await HttpContext.SignInAsync(response.AccessToken, Input.Email, persistent: false);
            TempData["StatusMessage"] = "Welcome! Your account is ready. Find a doctor to book your first appointment.";
            return RedirectToPage("/Doctors/Index");
        }
        catch (RpcException exception) when (exception.IsUserCorrectable())
        {
            ModelState.AddRpcErrors(exception);
            return Page();
        }
    }

    public sealed class InputModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(128, MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Date of birth")]
        public DateOnly? DateOfBirth { get; set; }

        [Required]
        public Gender? Gender { get; set; }

        [Required]
        [Phone]
        [StringLength(30)]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [StringLength(1000)]
        [Display(Name = "Emergency contact")]
        public string? EmergencyContact { get; set; }
    }
}

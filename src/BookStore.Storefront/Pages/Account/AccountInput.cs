using System.ComponentModel.DataAnnotations;

namespace BookStore.Storefront.Pages.Account;

/// <summary>An email, with the messages of the forms that ask for one.</summary>
public class EmailInput
{
  [Display(Name = "Email"), Required(ErrorMessage = "Validation_Required")]
  [EmailAddress(ErrorMessage = "Validation_Email"), StringLength(254, ErrorMessage = "Validation_TooLong")]
  public string Email { get; set; } = "";
}

/// <summary>A password that the customer chooses. The API has the same minimum.</summary>
public sealed class NewPasswordAttribute : StringLengthAttribute
{
  public const int Minimum = 8;

  public NewPasswordAttribute() : base(128)
  {
    MinimumLength = Minimum;
    ErrorMessage = "Validation_Password";
  }
}

using System.ComponentModel.DataAnnotations;

namespace Travel.Presentation.ViewModels
{
    /// <summary>One of a booking's extra email boxes.</summary>
    public class EmailInput
    {
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(150)]
        [Display(Name = "Email")]
        public string? Address { get; set; }
    }
}

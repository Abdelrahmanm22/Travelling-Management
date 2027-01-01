using System.ComponentModel.DataAnnotations;

namespace Travel.Presentation.ViewModels
{
    /// <summary>One of a booking's extra phone boxes.</summary>
    public class PhoneInput
    {
        [StringLength(30)]
        [Display(Name = "Phone")]
        public string? Number { get; set; }
    }
}

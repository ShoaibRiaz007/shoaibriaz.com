using System.ComponentModel.DataAnnotations;
using Portfolio.Domain.Entities;

namespace Portfolio.Models;

/// <summary>What a visitor types on /contact. It is emailed to the owner and not stored.</summary>
public class ContactForm
{
    [Required(ErrorMessage = "Tell me your name."), StringLength(100, ErrorMessage = "Keep the name under 100 characters.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "I need an address to reply to."), StringLength(254, ErrorMessage = "That address is too long.")]
    [RegularExpression(@"^[^\s@<>,;""]+@[^\s@<>,;""]+\.[^\s@<>,;""]+$", ErrorMessage = "That doesn't look like an email address.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Write a message."), StringLength(5000, ErrorMessage = "Keep the message under 5,000 characters.")]
    public string Message { get; set; } = "";

    /// <summary>A field people can't see. Only form-filling bots complete it.</summary>
    public string Website { get; set; } = "";
}

public class ContactViewModel : IPublicPage
{
    public required Bio Bio { get; init; }
    public required PageMeta Meta { get; init; }
    public required ContactForm Form { get; init; }
    public bool Sent { get; init; }
    public bool Failed { get; init; }
}

using System.ComponentModel.DataAnnotations;
using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.DTOs.Trainers
{
    // Тренер валідується атрибутами DataAnnotations
    public class CreateTrainerDto
    {
        [Required(ErrorMessage = "ПІБ тренера є обов'язковим")]
        [StringLength(100, MinimumLength = 5, ErrorMessage = "ПІБ має містити від 5 до 100 символів")]
        [RegularExpression(@"^[А-ЯІЇЄҐA-Z][а-яіїєґa-z'’\-]+( [А-ЯІЇЄҐA-Z][а-яіїєґa-z'’\-]+){1,2}$",
            ErrorMessage = "ПІБ: 2–3 слова з великої літери, лише літери")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Телефон є обов'язковим")]
        [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон у форматі +380XXXXXXXXX")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Email є обов'язковим")]
        [StringLength(100, ErrorMessage = "Email не довший за 100 символів")]
        [RegularExpression(@"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}$", ErrorMessage = "Email у форматі name@domain.com")]
        public string Email { get; set; }

        [EnumDataType(typeof(TrainerSpecialization), ErrorMessage = "Невідома спеціалізація")]
        public TrainerSpecialization Specialization { get; set; }

        [Range(typeof(decimal), "200", "5000", ErrorMessage = "Погодинна ставка має бути від 200 до 5000 грн")]
        public decimal HourlyRate { get; set; }
    }
}

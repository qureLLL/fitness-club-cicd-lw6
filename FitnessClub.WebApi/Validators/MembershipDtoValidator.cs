using FluentValidation;
using LW4.FitnessClub.DTOs.Memberships;

namespace LW4.FitnessClub.Validators
{
    // Абонемент валідується через FluentValidation + Regex
    public abstract class MembershipDtoValidator<T> : AbstractValidator<T> where T : IMembershipDto
    {
        protected MembershipDtoValidator()
        {
            RuleFor(x => x.UserId)
                .NotEmpty().WithMessage("Вкажіть Id користувача-власника")
                .Matches(ValidationPatterns.ObjectId).WithMessage("Id користувача має бути ObjectId (24 hex-символи)");

            RuleFor(x => x.CardNumber)
                .NotEmpty().WithMessage("Номер картки є обов'язковим")
                .Matches(@"^FC-\d{6}$").WithMessage("Номер картки у форматі FC-123456");

            RuleFor(x => x.ClientName)
                .NotEmpty().WithMessage("ПІБ клієнта є обов'язковим")
                .Matches(ValidationPatterns.PersonName).WithMessage("ПІБ: 2–3 слова з великої літери, лише літери");

            RuleFor(x => x.ClientPhone)
                .NotEmpty().WithMessage("Телефон є обов'язковим")
                .Matches(ValidationPatterns.Phone).WithMessage("Телефон у форматі +380XXXXXXXXX");

            RuleFor(x => x.Category)
                .IsInEnum().WithMessage("Невідома категорія абонемента");

            RuleFor(x => x.EndDate)
                .GreaterThan(x => x.StartDate).WithMessage("Дата завершення має бути пізніше дати початку");

            RuleFor(x => x)
                .Must(x => (x.EndDate - x.StartDate).TotalDays <= 366)
                .WithMessage("Абонемент оформлюється не більше ніж на рік");

            RuleFor(x => x.TotalVisits)
                .InclusiveBetween(1, 200).WithMessage("Кількість відвідувань має бути від 1 до 200");
        }
    }

    public class CreateMembershipDtoValidator : MembershipDtoValidator<CreateMembershipDto>
    {
    }

    public class UpdateMembershipDtoValidator : MembershipDtoValidator<UpdateMembershipDto>
    {
        public UpdateMembershipDtoValidator()
        {
            RuleFor(x => x.Status).IsInEnum().WithMessage("Невідомий статус абонемента");

            RuleFor(x => x.RemainingVisits)
                .GreaterThanOrEqualTo(0).WithMessage("Залишок відвідувань не може бути від'ємним")
                .LessThanOrEqualTo(x => x.TotalVisits).WithMessage("Залишок не може перевищувати загальну кількість");
        }
    }
}

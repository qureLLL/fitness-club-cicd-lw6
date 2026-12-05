using FluentValidation;
using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.Services;

namespace LW4.FitnessClub.Validators
{
    public class BookSessionDtoValidator : AbstractValidator<BookSessionDto>
    {
        public BookSessionDtoValidator()
        {
            RuleFor(x => x.TrainerId)
                .NotEmpty().WithMessage("Вкажіть тренера")
                .Matches(ValidationPatterns.ObjectId).WithMessage("Id тренера має бути ObjectId");

            RuleFor(x => x.MembershipId)
                .NotEmpty().WithMessage("Вкажіть абонемент")
                .Matches(ValidationPatterns.ObjectId).WithMessage("Id абонемента має бути ObjectId");

            RuleFor(x => x.StartTime)
                .GreaterThan(_ => DateTime.Now).WithMessage("Записатися можна лише на майбутній час");

            RuleFor(x => x.StartTime)
                .Must(t => t.Hour >= 7 && t.Hour <= 21).WithMessage("Клуб працює з 07:00 до 22:00 — початок заняття з 07:00 до 21:00");

            RuleFor(x => x.DurationMinutes)
                .InclusiveBetween(ClubPolicy.MinDurationMinutes, ClubPolicy.MaxDurationMinutes)
                .WithMessage($"Тривалість заняття від {ClubPolicy.MinDurationMinutes} до {ClubPolicy.MaxDurationMinutes} хв")
                .Must(m => m % 15 == 0).WithMessage("Тривалість має бути кратною 15 хвилинам");

            RuleFor(x => x.Comment)
                .MaximumLength(300).WithMessage("Коментар не довший за 300 символів")
                .Matches(@"^[\p{L}0-9 .,!?:;'’""()\-—–]*$").WithMessage("Коментар містить недопустимі символи");
        }
    }

    public class UpdateSessionDtoValidator : AbstractValidator<UpdateSessionDto>
    {
        public UpdateSessionDtoValidator()
        {
            RuleFor(x => x.TrainerId)
                .NotEmpty().WithMessage("Вкажіть тренера")
                .Matches(ValidationPatterns.ObjectId).WithMessage("Id тренера має бути ObjectId");

            RuleFor(x => x.StartTime)
                .GreaterThan(_ => DateTime.Now).WithMessage("Перенести можна лише на майбутній час")
                .Must(t => t.Hour >= 7 && t.Hour <= 21).WithMessage("Початок заняття з 07:00 до 21:00");

            RuleFor(x => x.DurationMinutes)
                .InclusiveBetween(ClubPolicy.MinDurationMinutes, ClubPolicy.MaxDurationMinutes)
                .WithMessage($"Тривалість заняття від {ClubPolicy.MinDurationMinutes} до {ClubPolicy.MaxDurationMinutes} хв")
                .Must(m => m % 15 == 0).WithMessage("Тривалість має бути кратною 15 хвилинам");

            RuleFor(x => x.Comment).MaximumLength(300).WithMessage("Коментар не довший за 300 символів");
        }
    }
}

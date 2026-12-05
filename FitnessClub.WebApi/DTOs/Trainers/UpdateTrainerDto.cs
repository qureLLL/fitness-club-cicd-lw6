namespace LW4.FitnessClub.DTOs.Trainers
{
    public class UpdateTrainerDto : CreateTrainerDto
    {
        public bool IsActive { get; set; } = true;
    }
}

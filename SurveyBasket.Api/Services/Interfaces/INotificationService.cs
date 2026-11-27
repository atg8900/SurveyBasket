namespace SurveyBasket.Api.Services.Interfaces
{
    public interface INotificationService
    {
        Task SendNewPollsNotification(int? pollId = null);
    }
}

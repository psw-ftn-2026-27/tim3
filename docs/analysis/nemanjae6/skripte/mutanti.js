// Ubacuje 16 namernih gresaka u kopiju koda. Aktivna je samo ona ciji je broj u promenljivoj MUTANT.
const fs=require('fs');const E='Modules/Exploration/Exploration.';
fs.writeFileSync('Shared/Shared.Domain/Mutant.cs',`namespace Shared.Domain;

public static class Mutant
{
    private static readonly string? Active = Environment.GetEnvironmentVariable("MUTANT");
    public static bool Is(int number) => Active == number.ToString();
}
`);
const M=[
[1,'Domain/Tours/VisitSlot.cs','if (Departure <= now.ToOffset(offset).DateTime)','if (Shared.Domain.Mutant.Is(1) ? Departure < now.ToOffset(offset).DateTime : Departure <= now.ToOffset(offset).DateTime)'],
[2,'Domain/Tours/SlotAssessment.cs','BadHours * 3 > Hours.Count)','(Shared.Domain.Mutant.Is(2) ? BadHours * 3 >= Hours.Count : BadHours * 3 > Hours.Count))'],
[3,'Domain/Tours/SlotAssessment.cs','            .Order()\n','            .OrderBy(kind => Shared.Domain.Mutant.Is(3) ? 0 : (int)kind)\n'],
[4,'Domain/Tours/TransportTime.cs','Minutes >= LongTourMinutes','Shared.Domain.Mutant.Is(4) ? Minutes > LongTourMinutes : Minutes >= LongTourMinutes'],
[5,'Application/VisitPlanning/VisitPlanningQueries.cs','&& (tour.Status','&& (Shared.Domain.Mutant.Is(5) || tour.Status'],
[6,'Application/TourAuthoring/TourAuthoringService.cs',`        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.AddTransportTime`,`        var tour = Shared.Domain.Mutant.Is(6)
            ? (await _tourRepository.GetByIdAsync(tourId))!
            : await GetOwnedTourAsync(tourId, authorId);

        tour.AddTransportTime`],
[7,'Application/TrialOffering/TrialOfferingService.cs',`        var tour = await GetOwnedTourAsync(tourId, authorId);

        await _paymentApi.WithdrawTrialAsync`,`        var tour = Shared.Domain.Mutant.Is(7)
            ? (await _tourRepository.GetByIdAsync(tourId))!
            : await GetOwnedTourAsync(tourId, authorId);

        await _paymentApi.WithdrawTrialAsync`],
[8,'Domain/Reviews/ReviewPolicy.cs','executions.MaxBy(execution => execution.StartedAt)!','(Shared.Domain.Mutant.Is(8) ? executions.MinBy(execution => execution.StartedAt) : executions.MaxBy(execution => execution.StartedAt))!'],
[9,'Domain/Reviews/ReviewPolicy.cs','execution.CompletionPercentage(tour.KeyPoints.Count) <= MinimumCompletionPercentage)','Shared.Domain.Mutant.Is(9) ? execution.CompletionPercentage(tour.KeyPoints.Count) < MinimumCompletionPercentage : execution.CompletionPercentage(tour.KeyPoints.Count) <= MinimumCompletionPercentage)'],
[10,'Domain/TourExecutions/TourProgress.cs','<= ReachDistanceInMetres)','<= (Shared.Domain.Mutant.Is(10) ? 60 : ReachDistanceInMetres))'],
[11,'Application/TourBrowsing/TourBrowsingQueries.cs','tourStatus == TourStatus.Published ?','tourStatus == TourStatus.Published || Shared.Domain.Mutant.Is(11) ?'],
[12,'Application/TourBrowsing/TourBrowsingQueries.cs','Math.Clamp(pageSize, 1, 100)','Math.Clamp(pageSize, 1, Shared.Domain.Mutant.Is(12) ? int.MaxValue : 100)'],
[13,'Infrastructure/Persistence/Tours/TourReadRepository.cs','.Where(keyPoint => keyPoint.VisibleWithoutPurchase)','.Where(keyPoint => showAll || keyPoint.VisibleWithoutPurchase)'],
[13,'Infrastructure/Persistence/Tours/TourReadRepository.cs',`GetPreviewAsync(Guid tourId, Guid userId)
    {
`,`GetPreviewAsync(Guid tourId, Guid userId)
    {
        var showAll = Shared.Domain.Mutant.Is(13);
`],
[14,'Domain/Tours/NextTourPolicy.cs','&& !facts.DismissedTourIds.Contains(tourId)','&& (Shared.Domain.Mutant.Is(14) || !facts.DismissedTourIds.Contains(tourId))'],
[15,'Domain/Tours/Tour.cs','Description.Length < MinimumDescriptionLengthForPublishing)','Description.Length < (Shared.Domain.Mutant.Is(15) ? 50 : MinimumDescriptionLengthForPublishing))'],
[16,'Infrastructure/Persistence/Reviews/ReviewReadRepository.cs',`        var reviews = await tourReviews
            .OrderByDescending(review => review.CreatedAt)`,`        var ordered = Shared.Domain.Mutant.Is(16)
            ? tourReviews.OrderBy(review => review.CreatedAt)
            : tourReviews.OrderByDescending(review => review.CreatedAt);
        var reviews = await ordered`]];
for(const [n,f,a,b] of M){const p=E+f;let s=fs.readFileSync(p,'utf8');const crlf=s.includes('\r\n');s=s.replace(/\r\n/g,'\n');
 if(!s.includes(a)) throw new Error('nije nadjeno: '+n);s=s.split(a).join(b);fs.writeFileSync(p,crlf?s.replace(/\n/g,'\r\n'):s);}

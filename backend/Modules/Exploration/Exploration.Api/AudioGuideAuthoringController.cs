using Exploration.Application.AudioGuideAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/tours")]
[Authorize(Roles = "explorer")]
public sealed class AudioGuideAuthoringController : ControllerBase
{
    private readonly AudioGuideAuthoringService _audioGuideService;
    private readonly AudioGuideAuthoringQueries _audioGuideQueries;

    public AudioGuideAuthoringController(
        AudioGuideAuthoringService audioGuideService,
        AudioGuideAuthoringQueries audioGuideQueries)
    {
        _audioGuideService = audioGuideService;
        _audioGuideQueries = audioGuideQueries;
    }

    [HttpGet("{id:guid}/audio-guide")]
    public async Task<ActionResult<AudioGuideDto>> GetAudioGuide(Guid id)
    {
        return await _audioGuideQueries.GetAudioGuideAsync(id, User.GetUserId());
    }

    [HttpPut("{id:guid}/audio-guide/recordings/{keyPointId:guid}")]
    public async Task<ActionResult> RecordKeyPoint(Guid id, Guid keyPointId, RecordKeyPointDto dto)
    {
        await _audioGuideService.RecordKeyPointAsync(id, keyPointId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}/audio-guide/recordings/{keyPointId:guid}")]
    public async Task<ActionResult> RemoveRecording(Guid id, Guid keyPointId)
    {
        await _audioGuideService.RemoveRecordingAsync(id, keyPointId, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/audio-guide/publish")]
    public async Task<ActionResult> PublishAudioGuide(Guid id)
    {
        await _audioGuideService.PublishAsync(id, User.GetUserId());
        return NoContent();
    }
}

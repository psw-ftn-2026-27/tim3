using Shared.Domain.Exceptions;

namespace Exploration.Domain.AudioGuides;

// The recording of one key point. The key point is referred to by ID only, because it belongs to
// the tour; it also identifies the recording, so a recording is always replaced as a whole.
public sealed record AudioRecording
{
    public Guid KeyPointId { get; private init; }
    public string AudioAddress { get; private init; }
    public string Transcript { get; private init; }

    private AudioRecording()
    {
        AudioAddress = null!;
        Transcript = null!;
    }

    internal AudioRecording(Guid keyPointId, string audioAddress, string transcript)
    {
        if (string.IsNullOrWhiteSpace(audioAddress))
        {
            throw new DomainException("A recording requires the address of its audio file.");
        }
        if (string.IsNullOrWhiteSpace(transcript))
        {
            throw new DomainException("A recording requires the text of what is heard.");
        }

        KeyPointId = keyPointId;
        AudioAddress = audioAddress;
        Transcript = transcript;
    }
}

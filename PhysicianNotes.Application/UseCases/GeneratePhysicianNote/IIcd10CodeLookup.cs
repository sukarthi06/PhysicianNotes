using PhysicianNotes.Domain.Clinical;
using PhysicianNotes.Domain.Recording;

namespace PhysicianNotes.Application.UseCases.GeneratePhysicianNote;

public interface IIcd10CodeLookup
{
    Task<List<Icd10Code>?> GetIcd10CodeAsync(RecordingId recordingId, List<string> clinicalDescriptions, CancellationToken ct);
}

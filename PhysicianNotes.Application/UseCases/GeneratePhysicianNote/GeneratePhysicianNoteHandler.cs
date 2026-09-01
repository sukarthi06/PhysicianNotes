using PhysicianNotes.Domain.Notes;

namespace PhysicianNotes.Application.UseCases.GeneratePhysicianNote;

//public sealed class GeneratePhysicianNoteHandler(
//    IClinicalFactsExtractor clinicalFactsExtractor,
//    ISoapNoteGenerator soapNoteGenerator,
//    IIcd10CodeLookup icd10CodeLookup)
//    : IGeneratePhysicianNoteHandler
//{
//    public async Task<PhysicianNote> HandleAsync(
//        GeneratePhysicianNoteRequest request,
//        CancellationToken cancellationToken = default)
//    {
//        var clinicalFacts =
//            await clinicalFactsExtractor.ExtractAsync(
//                request.Transcript,
//                cancellationToken);

//        var icd10Descriptions = clinicalFacts.Diagnoses.Count > 0
//            ? clinicalFacts.Diagnoses
//            : [clinicalFacts.ChiefComplaint ?? string.Empty];

//        var soapNoteTask = soapNoteGenerator.GenerateAsync(clinicalFacts, cancellationToken);
//        var icd10CodesTask = icd10CodeLookup.GetIcd10CodeAsync(icd10Descriptions);

//        await Task.WhenAll(soapNoteTask, icd10CodesTask);

//        return new PhysicianNote
//        {
//            SoapNote = soapNoteTask.Result,
//            Icd10Codes = icd10CodesTask.Result ?? []
//        };
//    }
//}
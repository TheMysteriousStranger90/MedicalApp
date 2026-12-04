using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.Application.Features.MedicalRecords;
using Medical.Domain.Common;
using Medical.Domain.MedicalRecords;
using Medical.Domain.Patients;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Queries;

internal sealed class MedicalRecordQueries(MedicalDbContext db) : IMedicalRecordQueries
{
    public async Task<MedicalRecordDto?> GetAsync(MedicalRecordId id, AccessScope scope, CancellationToken cancellationToken)
    {
        var row = await Rows(db.VisibleMedicalRecords(scope).Where(record => record.Id == id)).SingleOrDefaultAsync(cancellationToken);
        return row?.ToDto();
    }

    public async Task<Result<Page<MedicalRecordDto>>> ListByPatientAsync(
        PatientId patientId, AccessScope scope, PageRequest page, CancellationToken cancellationToken)
    {
        var rows = await Rows(db.VisibleMedicalRecords(scope).Where(record => record.PatientId == patientId))
            .OrderByDescending(row => row.Record.CreatedAt)
            .ThenBy(row => row.Record.Id)
            .ToPageAsync(page, cancellationToken);
        return rows.Map(row => row.ToDto());
    }

    private IQueryable<RecordRow> Rows(IQueryable<MedicalRecord> records) =>
        from record in records
        join doctor in db.Doctors on record.DoctorId equals doctor.Id
        select new RecordRow
        {
            Record = record,
            DoctorName = doctor.FullName,
            LabResults = record.LabResults.OrderBy(lab => lab.TestDate).ToList()
        };

    // Member-init (not a constructor) so EF can still translate ordering and paging composed after the projection.
    private sealed class RecordRow
    {
        public required MedicalRecord Record { get; init; }

        public required string DoctorName { get; init; }

        public required List<LabResult> LabResults { get; init; }

        public MedicalRecordDto ToDto() => new(
            Record.Id.Value,
            Record.PatientId.Value,
            Record.DoctorId.Value,
            DoctorName,
            Record.AppointmentId?.Value,
            Record.Diagnosis,
            Record.Treatment,
            Record.Prescriptions,
            Record.Notes,
            Record.CreatedAt,
            [.. LabResults.Select(lab => new LabResultDto(
                lab.Id.Value, lab.TestName, lab.TestResult, lab.ReferenceRange, lab.TestDate, lab.LabName, lab.IsAbnormal, lab.Comments))]);
    }
}

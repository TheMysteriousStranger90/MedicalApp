using Medical.Domain.Common;

namespace Medical.Domain.MedicalRecords;

/// <summary>A laboratory test result attached to a <see cref="MedicalRecord"/>.</summary>
public sealed class LabResult : Entity<LabResultId>
{
    private LabResult(LabResultId id, string testName, string testResult, string referenceRange, DateOnly testDate, bool isAbnormal)
        : base(id)
    {
        TestName = testName;
        TestResult = testResult;
        ReferenceRange = referenceRange;
        TestDate = testDate;
        IsAbnormal = isAbnormal;
    }

    // For EF Core materialization.
    private LabResult()
        : base(default)
    {
        TestName = null!;
        TestResult = null!;
        ReferenceRange = null!;
    }

    public string TestName { get; private set; }

    public string TestResult { get; private set; }

    public string ReferenceRange { get; private set; }

    public DateOnly TestDate { get; private set; }

    public bool IsAbnormal { get; private set; }

    public string? LabName { get; private set; }

    public string? Comments { get; private set; }

    internal static LabResult Create(string testName, string testResult, string referenceRange, DateOnly testDate, bool isAbnormal, string? labName, string? comments) =>
        new(LabResultId.New(), testName, testResult, referenceRange, testDate, isAbnormal)
        {
            LabName = labName,
            Comments = comments
        };
}

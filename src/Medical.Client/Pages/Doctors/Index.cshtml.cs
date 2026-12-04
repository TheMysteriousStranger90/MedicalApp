using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.Doctors;

public sealed class IndexModel(DoctorService.DoctorServiceClient doctors) : PageModel
{
    private const int PageSize = 12;

    [BindProperty(SupportsGet = true)]
    public string? Specialization { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? PageToken { get; set; }

    public IReadOnlyList<Doctor> Doctors { get; private set; } = [];

    public string NextPageToken { get; private set; } = string.Empty;

    public IDictionary<string, string?> RouteValues => new Dictionary<string, string?>
    {
        ["specialization"] = Specialization,
        ["pageToken"] = PageToken
    }.Where(pair => !string.IsNullOrEmpty(pair.Value)).ToDictionary();

    public async Task OnGetAsync()
    {
        var response = await doctors.ListDoctorsAsync(new ListDoctorsRequest
        {
            Specialization = Specialization?.Trim() ?? string.Empty,
            PageSize = PageSize,
            PageToken = PageToken ?? string.Empty
        });
        Doctors = response.Doctors;
        NextPageToken = response.NextPageToken;
    }
}

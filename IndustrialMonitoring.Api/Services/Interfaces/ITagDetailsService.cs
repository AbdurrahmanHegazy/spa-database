using IndustrialMonitoring.Api.Models.Tags;

namespace IndustrialMonitoring.Api.Services.Interfaces;

public interface ITagDetailsService
{
    TagDetailsResponse GetTagDetails(string tagId);
}
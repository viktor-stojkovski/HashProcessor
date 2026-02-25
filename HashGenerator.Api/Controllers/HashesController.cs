using HashProcessor.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace HashGenerator.Api.Controllers;

[ApiController]
[Route("hashes")]
public class HashesController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IHashService _hashService;

    public HashesController(IConfiguration configuration, IHashService hashService)
    {
        _configuration = configuration;
        _hashService = hashService;
    }

    [HttpPost]
    public async Task<IActionResult> GenerateAndPublishHashes(CancellationToken cancellationToken)
    {
        var numberOfHashes = _configuration.GetValue<int>("HashPublishing:NumberOfHashes");

        var numGeneratedHashes = await _hashService.GenerateAndPublishHashes(numberOfHashes, cancellationToken);
        //TODO
        return Accepted(numGeneratedHashes);
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var hashes = await _hashService.GetCountsByDateAsync();
        return Ok(new { hashes });
    }
}

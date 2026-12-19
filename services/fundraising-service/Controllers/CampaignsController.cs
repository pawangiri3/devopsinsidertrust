using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FundraisingService.Data;
using FundraisingService.Models;
using Microsoft.AspNetCore.Authorization;

namespace FundraisingService.Controllers;

[ApiController]
[Route("api/v1/campaigns")]
public class CampaignsController : ControllerBase
{
    private readonly FundraisingDbContext _context;
    private readonly ILogger<CampaignsController> _logger;

    public CampaignsController(FundraisingDbContext context, ILogger<CampaignsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Campaign>>> GetCampaigns()
    {
        return await _context.Campaigns.ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Campaign>> GetCampaign(Guid id)
    {
        var campaign = await _context.Campaigns.FindAsync(id);
        if (campaign == null) return NotFound();
        return campaign;
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Campaign>> CreateCampaign(Campaign campaign)
    {
        _context.Campaigns.Add(campaign);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetCampaign), new { id = campaign.Id }, campaign);
    }
}

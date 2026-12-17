using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FundraisingService.Data;
using FundraisingService.Models;
using Microsoft.AspNetCore.Authorization;

namespace FundraisingService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DonationsController : ControllerBase
{
    private readonly FundraisingDbContext _context;

    public DonationsController(FundraisingDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Donation>> CreateDonation(Donation donation)
    {
        _context.Donations.Add(donation);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetDonation), new { id = donation.Id }, donation);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Donation>> GetDonation(Guid id)
    {
        var donation = await _context.Donations.FindAsync(id);
        if (donation == null) return NotFound();
        return donation;
    }
}

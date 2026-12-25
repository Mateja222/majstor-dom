using MajstorBooking.Api.Common;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Dtos;
using MajstorBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MajstorBooking.Api.Controllers;

[ApiController, Route("api/requests"), Tags("4. Zahtevi i razgovor"), Authorize]
public class RequestsController(BookingService bookings, RouteService routes, ReviewService reviews) : ControllerBase
{
    private const string Client = nameof(UserRole.Client);
    private const string Craftsman = nameof(UserRole.Craftsman);

    /// <summary>Klijent šalje zahtev za termin.</summary>
    [HttpPost, Authorize(Roles = Client)]
    public Task<BookingRequestDto> Create(CreateRequestDto dto) => bookings.CreateAsync(User.UserId(), dto);

    /// <summary>Klijent opisuje posao kog nema u ponudi, a majstor mu šalje ponudu kroz propose-time.</summary>
    [HttpPost("custom"), Authorize(Roles = Client)]
    public Task<BookingRequestDto> CreateCustom(CreateCustomRequestDto dto) => bookings.CreateCustomAsync(User.UserId(), dto);

    /// <summary>Najviše šest slika po zahtevu. Vide ih samo klijent i majstor.</summary>
    [HttpPost("{id:int}/photos"), Authorize(Roles = Client), RequestSizeLimit(PhotoStorage.MaxRequestBytes)]
    public Task<RequestPhotoDto> AddPhoto(int id, IFormFile file) => bookings.AddPhotoAsync(User.UserId(), id, file);

    [HttpGet("{id:int}/photos/{photoId:int}")]
    public async Task<IActionResult> Photo(int id, int photoId)
    {
        var (path, type) = await bookings.GetPhotoAsync(User.UserId(), id, photoId);
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(path, type);
    }

    [HttpDelete("{id:int}/photos/{photoId:int}"), Authorize(Roles = Client)]
    public async Task<IActionResult> DeletePhoto(int id, int photoId)
    {
        await bookings.DeletePhotoAsync(User.UserId(), id, photoId);
        return NoContent();
    }

    /// <summary>Klijent vidi poslate, a majstor primljene zahteve.</summary>
    [HttpGet]
    public Task<List<BookingRequestDto>> List(RequestStatus? status) => bookings.ListAsync(User.UserId(), status);

    [HttpGet("{id:int}")]
    public Task<BookingRequestDto> Get(int id) => bookings.GetAsync(User.UserId(), id);

    [HttpPost("{id:int}/approve"), Authorize(Roles = Craftsman)]
    public Task<BookingRequestDto> Approve(int id, bool ignoreTravel = false) =>
        bookings.ApproveAsync(User.UserId(), id, ignoreTravel);

    /// <summary>Put od kuće i od susednih poslova istog dana.</summary>
    [HttpGet("{id:int}/travel"), Authorize(Roles = Craftsman)]
    public Task<RequestTravelDto> Travel(int id) => routes.GetForRequestAsync(User.UserId(), id);

    [HttpPost("{id:int}/reject"), Authorize(Roles = Craftsman)]
    public Task<BookingRequestDto> Reject(int id, RejectDto dto) => bookings.RejectAsync(User.UserId(), id, dto.Reason);

    /// <summary>Majstor predlaže drugi termin ili duže trajanje.</summary>
    [HttpPost("{id:int}/propose-time"), Authorize(Roles = Craftsman)]
    public Task<BookingRequestDto> ProposeTime(int id, ProposeTimeDto dto) =>
        bookings.ProposeTimeAsync(User.UserId(), id, dto);

    /// <summary>Klijent prihvata predlog; termin je time odobren.</summary>
    [HttpPost("{id:int}/accept-proposal"), Authorize(Roles = Client)]
    public Task<BookingRequestDto> AcceptProposal(int id) => bookings.AcceptProposalAsync(User.UserId(), id);

    [HttpPost("{id:int}/decline-proposal"), Authorize(Roles = Client)]
    public Task<BookingRequestDto> DeclineProposal(int id) => bookings.DeclineProposalAsync(User.UserId(), id);

    [HttpPost("{id:int}/cancel")]
    public Task<BookingRequestDto> Cancel(int id, CancelDto dto) => bookings.CancelAsync(User.UserId(), id, dto.Reason);

    [HttpPost("{id:int}/complete"), Authorize(Roles = Craftsman)]
    public Task<BookingRequestDto> Complete(int id) => bookings.CompleteAsync(User.UserId(), id);

    /// <summary>Klijent ocenjuje urađen posao ili menja ocenu dok majstor ne odgovori.</summary>
    [HttpPut("{id:int}/review"), Authorize(Roles = Client)]
    public Task<ReviewDto> Review(int id, SaveReviewDto dto) => reviews.SaveAsync(User.UserId(), id, dto);

    [HttpDelete("{id:int}/review"), Authorize(Roles = Client)]
    public async Task<IActionResult> DeleteReview(int id)
    {
        await reviews.DeleteAsync(User.UserId(), id);
        return NoContent();
    }

    /// <summary>Jedan javni odgovor majstora na recenziju.</summary>
    [HttpPost("{id:int}/review/reply"), Authorize(Roles = Craftsman)]
    public Task<ReviewDto> Reply(int id, ReplyDto dto) => reviews.ReplyAsync(User.UserId(), id, dto.Text);

    /// <summary>Poruke posle zadatog ID-a. Primljene poruke se time označavaju kao pročitane.</summary>
    [HttpGet("{id:int}/messages")]
    public Task<List<MessageDto>> Messages(int id, int afterId = 0) => bookings.GetMessagesAsync(User.UserId(), id, afterId);

    [HttpPost("{id:int}/messages")]
    public Task<MessageDto> SendMessage(int id, SendMessageDto dto) =>
        bookings.SendMessageAsync(User.UserId(), id, dto.Text);
}

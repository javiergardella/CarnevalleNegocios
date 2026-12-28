using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Application.Common.Security;
using CarnevalleNegocios.Application.Common.Text;
using CarnevalleNegocios.Domain.Entities;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Inquiries;

public class InquiryDto
{
    public int Id { get; init; }

    public int? ListingId { get; init; }

    public string? ListingTitle { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Phone { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public DateTimeOffset CreatedAt { get; init; }

    public static InquiryDto From(Inquiry inquiry)
    {
        return new InquiryDto
        {
            Id = inquiry.Id,
            ListingId = inquiry.ListingId,
            ListingTitle = inquiry.ListingTitle,
            Name = inquiry.Name,
            Phone = inquiry.Phone,
            Email = inquiry.Email,
            Message = inquiry.Message,
            Status = inquiry.Status.ToLowerText(),
            CreatedAt = inquiry.Created
        };
    }
}

public record CreateInquiryCommand : IRequest<InquiryDto>
{
    public int? ListingId { get; init; }

    public string? Name { get; init; }

    public string? Phone { get; init; }

    public string? Email { get; init; }

    public string? Message { get; init; }
}

public class CreateInquiryCommandValidator : AbstractValidator<CreateInquiryCommand>
{
    public CreateInquiryCommandValidator()
    {
        RuleFor(v => v.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(v => v.Phone)
            .MaximumLength(50)
            .Must((command, phone) => !string.IsNullOrWhiteSpace(phone) || !string.IsNullOrWhiteSpace(command.Email))
            .WithMessage("Dejanos un teléfono o un email para responderte.");

        RuleFor(v => v.Email)
            .MaximumLength(200)
            .EmailAddress()
            .When(v => !string.IsNullOrWhiteSpace(v.Email));

        RuleFor(v => v.Message)
            .MaximumLength(2000);
    }
}

public class CreateInquiryCommandHandler : IRequestHandler<CreateInquiryCommand, InquiryDto>
{
    private readonly IApplicationDbContext _context;

    public CreateInquiryCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InquiryDto> Handle(CreateInquiryCommand request, CancellationToken cancellationToken)
    {
        var listing = request.ListingId is null
            ? null
            : await _context.Listings
                .Where(l => l.Id == request.ListingId && l.Status == ListingStatus.Published)
                .Select(l => new { l.Id, l.Title })
                .FirstOrDefaultAsync(cancellationToken);

        var inquiry = new Inquiry
        {
            ListingId = listing?.Id,
            ListingTitle = listing?.Title,
            Name = request.Name!.Trim(),
            Phone = request.Phone?.Trim() ?? string.Empty,
            Email = request.Email?.Trim() ?? string.Empty,
            Message = request.Message?.Trim() ?? string.Empty,
            Status = InquiryStatus.New
        };

        _context.Inquiries.Add(inquiry);

        await _context.SaveChangesAsync(cancellationToken);

        return InquiryDto.From(inquiry);
    }
}

[Authorize(Permissions = Permissions.ManageInquiries)]
public record GetInquiriesQuery : IRequest<IReadOnlyCollection<InquiryDto>>;

public class GetInquiriesQueryHandler : IRequestHandler<GetInquiriesQuery, IReadOnlyCollection<InquiryDto>>
{
    private readonly IApplicationDbContext _context;

    public GetInquiriesQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyCollection<InquiryDto>> Handle(GetInquiriesQuery request, CancellationToken cancellationToken)
    {
        var inquiries = await _context.Inquiries
            .AsNoTracking()
            .OrderByDescending(i => i.Created)
            .ThenByDescending(i => i.Id)
            .ToListAsync(cancellationToken);

        return inquiries.Select(InquiryDto.From).ToList();
    }
}

[Authorize(Permissions = Permissions.ManageInquiries)]
public record SetInquiryStatusCommand(int Id, string? Status) : IRequest<InquiryDto>;

public class SetInquiryStatusCommandValidator : AbstractValidator<SetInquiryStatusCommand>
{
    public SetInquiryStatusCommandValidator()
    {
        RuleFor(v => v.Status)
            .Must(status => EnumText.TryParse<InquiryStatus>(status, out _))
            .WithMessage("El estado no es válido.");
    }
}

public class SetInquiryStatusCommandHandler : IRequestHandler<SetInquiryStatusCommand, InquiryDto>
{
    private readonly IApplicationDbContext _context;

    public SetInquiryStatusCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InquiryDto> Handle(SetInquiryStatusCommand request, CancellationToken cancellationToken)
    {
        var inquiry = await _context.Inquiries
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken);

        Guard.Against.NotFound(request.Id, inquiry);

        inquiry.Status = EnumText.Parse<InquiryStatus>(request.Status);

        await _context.SaveChangesAsync(cancellationToken);

        return InquiryDto.From(inquiry);
    }
}

[Authorize(Permissions = Permissions.ManageInquiries)]
public record DeleteInquiryCommand(int Id) : IRequest;

public class DeleteInquiryCommandHandler : IRequestHandler<DeleteInquiryCommand>
{
    private readonly IApplicationDbContext _context;

    public DeleteInquiryCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task Handle(DeleteInquiryCommand request, CancellationToken cancellationToken)
    {
        var inquiry = await _context.Inquiries
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken);

        Guard.Against.NotFound(request.Id, inquiry);

        _context.Inquiries.Remove(inquiry);

        await _context.SaveChangesAsync(cancellationToken);
    }
}

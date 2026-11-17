using GestaoColaboradores.Api.Features.Auth.ChangePassword;
using GestaoColaboradores.Api.Features.Auth.GetCurrentUser;
using GestaoColaboradores.Api.Features.Auth.Login;
using GestaoColaboradores.Api.Features.Auth.Logout;
using GestaoColaboradores.Api.Features.Auth.RefreshSession;
using GestaoColaboradores.Api.Features.Auth.SwitchTenant;
using GestaoColaboradores.Api.Features.Platform.AddPlatformTenantMember;
using GestaoColaboradores.Api.Features.Platform.CreateTenant;
using GestaoColaboradores.Api.Features.Platform.ListPlatformUsers;
using GestaoColaboradores.Api.Features.Platform.ListTenants;
using GestaoColaboradores.Api.Features.Platform.ResetPlatformUserPassword;
using GestaoColaboradores.Api.Features.Platform.UpdatePlatformTenantMember;
using GestaoColaboradores.Api.Features.Platform.UpdatePlatformUser;
using GestaoColaboradores.Api.Features.Platform.UpdateTenant;
using GestaoColaboradores.Api.Features.TenantMembers.AddTenantMember;
using GestaoColaboradores.Api.Features.TenantMembers.ListTenantMembers;
using GestaoColaboradores.Api.Features.TenantMembers.ResetTenantMemberPassword;
using GestaoColaboradores.Api.Features.TenantMembers.UpdateTenantMember;
using GestaoColaboradores.Api.Features.Collaborators.GetSignUpTenant;
using GestaoColaboradores.Api.Features.Collaborators.ListCollaborators;
using GestaoColaboradores.Api.Features.Collaborators.ListSignUpRoles;
using GestaoColaboradores.Api.Features.Collaborators.SignUpCollaborator;
using GestaoColaboradores.Api.Features.Events.CreateEvent;
using GestaoColaboradores.Api.Features.Events.DeleteEvent;
using GestaoColaboradores.Api.Features.Events.GetEvent;
using GestaoColaboradores.Api.Features.Events.ListEvents;
using GestaoColaboradores.Api.Features.Events.UpdateEvent;
using GestaoColaboradores.Api.Features.EventStaff.AddEventStaffMember;
using GestaoColaboradores.Api.Features.EventStaff.AddStaffFromCollaborators;
using GestaoColaboradores.Api.Features.EventStaff.ExportEventStaff;
using GestaoColaboradores.Api.Features.EventStaff.ImportEventStaff;
using GestaoColaboradores.Api.Features.EventStaff.ListEventStaff;
using GestaoColaboradores.Api.Features.EventStaff.ListEventStaffRooms;
using GestaoColaboradores.Api.Features.EventStaff.RegisterStaffAllocation;
using GestaoColaboradores.Api.Features.EventStaff.RegisterStaffAttendance;
using GestaoColaboradores.Api.Features.EventStaff.RemoveEventStaffMember;
using GestaoColaboradores.Api.Features.EventStaff.UpdateEventStaffMember;
using GestaoColaboradores.Api.Features.Roles.CreateRole;
using GestaoColaboradores.Api.Features.Roles.DeleteRole;
using GestaoColaboradores.Api.Features.Roles.ListRoles;
using GestaoColaboradores.Api.Features.Roles.UpdateRole;
using GestaoColaboradores.Api.Features.Users.CreateUser;

namespace GestaoColaboradores.Api.Infrastructure.DependencyInjection;

/// <summary>Registro dos handlers dos slices (scoped, injetados diretamente nos endpoints).</summary>
internal static class ApplicationExtensions
{
    internal static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<LoginCommandHandler>();
        services.AddScoped<RefreshSessionCommandHandler>();
        services.AddScoped<LogoutCommandHandler>();
        services.AddScoped<GetCurrentUserQueryHandler>();
        services.AddScoped<ChangePasswordCommandHandler>();
        services.AddScoped<SwitchTenantCommandHandler>();
        services.AddScoped<CreateTenantCommandHandler>();
        services.AddScoped<ListTenantsQueryHandler>();
        services.AddScoped<AddPlatformTenantMemberCommandHandler>();
        services.AddScoped<UpdateTenantCommandHandler>();
        services.AddScoped<UpdatePlatformTenantMemberCommandHandler>();
        services.AddScoped<ListPlatformUsersQueryHandler>();
        services.AddScoped<UpdatePlatformUserCommandHandler>();
        services.AddScoped<ResetPlatformUserPasswordCommandHandler>();
        services.AddScoped<ListTenantMembersQueryHandler>();
        services.AddScoped<AddTenantMemberCommandHandler>();
        services.AddScoped<UpdateTenantMemberCommandHandler>();
        services.AddScoped<ResetTenantMemberPasswordCommandHandler>();
        services.AddScoped<CreateUserCommandHandler>();

        services.AddScoped<ListRolesQueryHandler>();
        services.AddScoped<CreateRoleCommandHandler>();
        services.AddScoped<UpdateRoleCommandHandler>();
        services.AddScoped<DeleteRoleCommandHandler>();

        services.AddScoped<GetSignUpTenantQueryHandler>();
        services.AddScoped<ListSignUpRolesQueryHandler>();
        services.AddScoped<SignUpCollaboratorCommandHandler>();
        services.AddScoped<ListCollaboratorsQueryHandler>();

        services.AddScoped<ListEventsQueryHandler>();
        services.AddScoped<CreateEventCommandHandler>();
        services.AddScoped<GetEventQueryHandler>();
        services.AddScoped<UpdateEventCommandHandler>();
        services.AddScoped<DeleteEventCommandHandler>();

        services.AddScoped<ListEventStaffQueryHandler>();
        services.AddScoped<ListEventStaffRoomsQueryHandler>();
        services.AddScoped<ImportEventStaffCommandHandler>();
        services.AddScoped<ExportEventStaffQueryHandler>();
        services.AddScoped<AddEventStaffMemberCommandHandler>();
        services.AddScoped<AddStaffFromCollaboratorsCommandHandler>();
        services.AddScoped<UpdateEventStaffMemberCommandHandler>();
        services.AddScoped<RegisterStaffAttendanceCommandHandler>();
        services.AddScoped<RegisterStaffAllocationCommandHandler>();
        services.AddScoped<RemoveEventStaffMemberCommandHandler>();
        return services;
    }
}

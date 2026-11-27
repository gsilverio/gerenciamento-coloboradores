namespace GestaoColaboradores.Api.Domain.Tutorials;

/// <summary>Tutorial guiado da interface; cada tela tem o seu.</summary>
public enum Tutorial
{
    /// <summary>Apresentação geral e lista de eventos.</summary>
    Events,

    /// <summary>Gestão de um evento.</summary>
    EventDetails,

    /// <summary>Base de colaboradores.</summary>
    Collaborators,

    /// <summary>Catálogo de funções.</summary>
    Roles,

    /// <summary>Usuários da empresa.</summary>
    TenantMembers,

    /// <summary>Administração da plataforma.</summary>
    Platform,

    /// <summary>Aba Salas da gestão de um evento.</summary>
    EventRooms,
}

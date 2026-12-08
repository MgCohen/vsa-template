namespace Umpire.Architecture;

public interface IPartChain {
    IPartChain Add<T>() where T : Concept, new();

    IPartChain AddGroup<T>(string? folder = null) where T : Concept, new();

    IPartChain AddGroup<T>(Boundary boundary, string? folder = null) where T : Concept, new();

    IPartChain And<T>() where T : Concept, new();

    IPartChain InParentFolder();

    IPartChain Takes<T>() where T : Concept;

    IPartChain TakenBy<T>();

    IPartChain InSame<T>() where T : Concept;

    IPartChain OfType<T>(bool? required = null);

    IPartChain OfType(Type type, bool? required = null);

    IPartChain NameStartsWith(string text);

    IPartChain NameEndsWith(string text);

    IPartChain NamedAfterGroup(string suffix = "");

    IPartChain NamedAfterGroup<T>(string suffix = "") where T : Concept;
}

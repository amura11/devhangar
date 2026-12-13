using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Design",
    "CA1054:URI parameters should not be strings",
    Justification = "Git remotes such as git@github.com:owner/repo.git are not valid System.Uri values.")]
[assembly: SuppressMessage(
    "Design",
    "CA1056:URI properties should not be strings",
    Justification = "Git remotes such as git@github.com:owner/repo.git are not valid System.Uri values.")]
[assembly: SuppressMessage(
    "Design",
    "CA1055:URI return values should not be strings",
    Justification = "Git remotes such as git@github.com:owner/repo.git are not valid System.Uri values.")]

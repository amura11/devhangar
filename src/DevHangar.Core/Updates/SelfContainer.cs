namespace DevHangar.Core.Updates;

/// <param name="Image">The image reference the container was started from, such as ghcr.io/owner/devhangar:latest. Null when it is not a plain registry reference.</param>
/// <param name="NewerImagePulled">True when the tag now points at a different image than the one running, for example after a manual <c>docker pull</c>.</param>
/// <param name="LocalDigests">The registry digests of the image that is running. Empty when the image was built locally.</param>
public record SelfContainer(string Id, string Name, ImageReference? Image, IReadOnlyList<string> LocalDigests, bool NewerImagePulled, string DockerSocketSource);
